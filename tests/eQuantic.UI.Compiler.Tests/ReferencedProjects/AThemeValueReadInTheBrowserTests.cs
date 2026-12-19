using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// A read of a theme's own value reaches the runtime with the record's .NET full name and its twin (#2464):
/// <c>AppThemeExtensions.value(theme, "Shop.Inks", Inks)</c>. The server writes each record under
/// <c>Type.FullName</c>, which the name finds, and the twin revives the payload and finds a record a subtree laid
/// over by its class; a type argument does not reach JavaScript, so without both the browser read nothing. Built as
/// an app is built, so the model binds each read and no strategy claims one by its name, and a read the browser could
/// not answer is refused (EQ2020) where it crosses, a referenced project's record included, which the app's analyzer
/// never sees.
/// </summary>
public class AThemeValueReadInTheBrowserTests
{
    private const string Records =
        """
        using eQuantic.UI.Primitives;

        namespace Shop;

        public sealed record Inks
        {
            public ColorToken Forest { get; init; }
            public float Gap { get; init; } = 12;
        }

        public static class Palette
        {
            public sealed record Shade(string Name, float Alpha);
        }
        """;

    private const string Reader =
        """
        using eQuantic.UI.Primitives;

        namespace Shop;

        public sealed class Reader : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context)
            {
                var inks = context.Theme.Value<Inks>();
                var shade = AppThemeExtensions.Value<Palette.Shade>(context.Theme);
                var asked = context.Theme.Values.Get<Inks>();
                var maybe = context.Theme?.Value<Inks>();
                return Text($"{inks.Gap} {shade.Name} {asked?.Gap} {maybe?.Gap}", TypeRole.BodyM);
            }
        }
        """;

    [Fact]
    public void AReadOfARecord_ReachesTheRuntimeWithItsFullNameAndItsTwin()
    {
        using var solution = new Solution()
            .App("Shop", globalUsings: SharedLibrary.Factories, files: [("Inks.cs", Records), ("Components/Reader.cs", Reader)]);

        var built = solution.Build();

        Errors(built).Should().BeEmpty("a component reads its theme's records on every target");
        var reader = built.Module("Reader");
        reader.Should().Contain("AppThemeExtensions.value(context.theme, 'Shop.Inks', Inks)")
            .And.Contain("AppThemeExtensions.value(context.theme, 'Shop.Palette+Shade', Palette$Shade)",
                "a nested type's full name joins its owner with +, as Type.FullName does, and its twin is the owner's $ name")
            .And.Contain("context.theme.values.get('Shop.Inks', Inks)", "the set's own read stays on the set");
        reader.Should().Contain("== null ? null : AppThemeExtensions.value($n0, 'Shop.Inks', Inks)",
            "the conditional read keeps its guard and reads the receiver once");
        reader.Should().MatchRegex(@"import \{[^}]*\bInks\b[^}]*\} from", "the twin it names is imported");
        reader.Should().MatchRegex(@"import \{[^}]*\bAppThemeExtensions\b[^}]*\} from ""@equantic/runtime""",
            "the read goes to the runtime's static home");
    }

    [Fact]
    public void AReadTheBrowserCouldNotAnswer_IsRefused_NamingWhy()
    {
        const string library =
            """
            using System;
            using eQuantic.UI.Primitives;

            namespace Brand;

            public sealed record Signals
            {
                public Func<int, ColorToken> Pick { get; init; } = _ => default;
            }

            public sealed record Box<T>(T Value);
            """;
        const string reader =
            """
            using eQuantic.UI.Primitives;
            using Brand;

            namespace Shop;

            public sealed class Reader : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context)
                {
                    var signals = context.Theme.Value<Signals>();
                    var box = context.Theme.Value<Box<int>>();
                    return Text($"{Read<Signals>(context.Theme)} {signals} {box}", TypeRole.BodyM);
                }

                private static T Read<T>(IAppTheme theme) where T : class => theme.Value<T>();
            }
            """;
        using var solution = new Solution()
            .Library("Brand", files: [("Signals.cs", library)])
            .App("Shop", references: ["Brand"], globalUsings: SharedLibrary.Factories, files: [("Components/Reader.cs", reader)]);

        var refusals = Errors(solution.Build());

        refusals.Should().HaveCount(3).And.OnlyContain(line => line.Contains("error EQ2020"));
        refusals.Should().ContainSingle(line => line.Contains("'Brand.Signals' cannot be read from the theme")
            && line.Contains("its member 'Pick' is 'System.Func<int, eQuantic.UI.Primitives.ColorToken>', a delegate"),
            "a referenced project's record is refused for the member the analyzer would have named");
        refusals.Should().ContainSingle(line => line.Contains("'Brand.Box<int>'") && line.Contains("it is generic"));
        refusals.Should().ContainSingle(line => line.Contains("'T' cannot be read") && line.Contains("a type parameter"));
    }

    [Fact]
    public void ARecordOfAPackage_IsRefused_ForTheBrowserHasNoTwinOfIt()
    {
        const string vendor =
            """
            namespace Vendor;

            public sealed record Tints(float Alpha);
            """;
        const string reader =
            """
            using eQuantic.UI.Primitives;

            namespace Shop;

            public sealed class Reader : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) =>
                    Text($"{context.Theme.Value<Vendor.Tints>().Alpha}", TypeRole.BodyM);
            }
            """;
        using var solution = new Solution()
            .Package("Vendor", ("Tints.cs", vendor))
            .App("Shop", references: ["Vendor"], globalUsings: SharedLibrary.Factories, files: [("Components/Reader.cs", reader)]);

        Errors(solution.Build()).Should().ContainSingle(line => line.Contains("error EQ2020")
            && line.Contains("'Vendor.Tints' cannot be read from the theme")
            && line.Contains("'Vendor.Tints' comes from 'Vendor', an assembly the build has no source for")
            && line.Contains("a package that carries its sources") && line.Contains("a project it references"),
            "the reason names the assembly and what makes the record readable, in the words of every refusal of a package's type");
    }

    /// <summary>
    /// A record of a package that carries its sources is read as the app's own is (decision 10): the read names its full
    /// name and the twin the app's build writes from the package's sources, which revives it, copies it with
    /// <c>with</c>, compares it and answers its computed member, and the page lays one of its own over the theme.
    /// </summary>
    [Fact]
    public void ARecordOfAPackageThatCarriesItsSources_IsReadAsTheAppsOwn()
    {
        const string vendor =
            """
            using eQuantic.UI.Primitives;

            namespace Vendor.Design;

            public sealed record VendorRoles
            {
                public required ColorToken Brand { get; init; }
                public float Gap { get; init; } = 12;
                public float Wide => Gap * 2;
            }
            """;
        const string page =
            """
            using eQuantic.UI.Primitives;
            using Vendor.Design;

            namespace Shop;

            public sealed class Reader : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context)
                {
                    var roles = context.Theme.Value<VendorRoles>();
                    var laid = context.Theme.With(values: [roles with { Gap = 2 }]);
                    var section = laid.Value<VendorRoles>();
                    return Text($"{section.Wide} {roles.Wide} {section == roles}", TypeRole.BodyM, roles.Brand);
                }
            }
            """;
        using var solution = new Solution()
            .SourcePackage("Vendor.Design", files: [("VendorRoles.cs", vendor)])
            .App("Shop", references: ["Vendor.Design"], globalUsings: SharedLibrary.Factories, files: [("Components/Reader.cs", page)]);

        var built = solution.Build();

        Errors(built).Should().BeEmpty("a package that carries its sources is compiled as a project the app references");
        var reader = built.Module("Reader");
        reader.Should().Contain("AppThemeExtensions.value(context.theme, 'Vendor.Design.VendorRoles', VendorRoles)")
            .And.Contain("roles.with({ gap: 2 })", "the page lays a copy of the record over the theme");
        reader.Should().MatchRegex(@"import \{[^}]*\bVendorRoles\b[^}]*\} from ""\./VendorRoles""",
            "the twin is the module the app's build writes for the package's record");
        var twin = built.Module("VendorRoles");
        twin.Should().NotBeNull("the record the page reads is a module of the bundle");
        twin.Should().Contain("static get $hydration()", "the twin revives what the server wrote")
            .And.Contain("with(patch", "a section copies it with with")
            .And.Contain("get wide()", "its computed member answers in the browser")
            .And.Contain("equals(o", "two records compare by value");
    }

    /// <summary>
    /// A group of a read is the delegate its call is (decision 5): an arrow over the call the strategies translate, the
    /// receiver read once where the delegate is made, so the browser's call carries what the type argument named. The
    /// group of the method bound to its receiver dropped it, and built with no diagnostic.
    /// </summary>
    [Fact]
    public void AGroupOfAReadOrALookup_IsTheDelegateItsCallIs()
    {
        const string groups =
            """
            using System;
            using eQuantic.UI.Primitives;

            namespace Shop;

            public sealed class Groups : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context)
                {
                    Func<Inks> read = context.Theme.Value<Inks>;
                    Func<Inks?> asked = context.Theme.Values.Get<Inks>;
                    Func<Theme?> scope = context.Find<Theme>;
                    Func<Theme?> depends = context.DependOn<Theme>;
                    return Text($"{read().Gap} {asked()?.Gap} {scope() is null} {depends() is null}", TypeRole.BodyM);
                }
            }
            """;
        using var solution = new Solution()
            .App("Shop", globalUsings: SharedLibrary.Factories, files: [("Inks.cs", Records), ("Components/Groups.cs", groups)]);

        var built = solution.Build();

        Errors(built).Should().BeEmpty();
        var module = built.Module("Groups");
        module.Should().Contain("AppThemeExtensions.value(__target, 'Shop.Inks', Inks)",
            "the group of the extension is the arrow over its read, the record's name and twin passed")
            .And.Contain(".get('Shop.Inks', Inks)", "the group of the set's read passes them too")
            .And.Contain(".find(Theme)", "the group of a lookup passes the twin it looks for")
            .And.Contain(".dependOn(Theme)", "and so does the group of a dependency");
        module.Should().NotContain("value.bind(", "the extension is not bound to its receiver with its type argument gone")
            .And.NotContain("context.find)", "the lookup is not bound to the context with its type argument gone")
            .And.NotContain("$0.get)", "the set's read is not bound to the set with its type argument gone");
    }

    /// <summary>A group whose call is refused is refused where the group is written, with the call's diagnostic: a record
    /// with no twin, and an open type argument.</summary>
    [Fact]
    public void AGroupOfARecordWithNoTwin_IsRefusedAtTheGroup()
    {
        const string vendor =
            """
            namespace Vendor;

            public sealed record Tints(float Alpha);
            """;
        const string reader =
            """
            using System;
            using eQuantic.UI.Primitives;

            namespace Shop;

            public sealed class Reader : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context)
                {
                    Func<Vendor.Tints> read = context.Theme.Value<Vendor.Tints>;
                    return Text($"{read().Alpha} {Later<Vendor.Tints>(context.Theme)()}", TypeRole.BodyM);
                }

                private static Func<T> Later<T>(IAppTheme theme) where T : class => theme.Value<T>;
            }
            """;
        using var solution = new Solution()
            .Package("Vendor", ("Tints.cs", vendor))
            .App("Shop", references: ["Vendor"], globalUsings: SharedLibrary.Factories, files: [("Components/Reader.cs", reader)]);

        var refusals = Errors(solution.Build());

        refusals.Should().ContainSingle(line => line.Contains("error EQ2020")
            && line.Contains("Reader.cs(10,") && line.Contains("'Vendor.Tints' cannot be read from the theme"),
            "the call's refusal is the group's, reported at the group");
        refusals.Should().ContainSingle(line => line.Contains("error EQ2020")
            && line.Contains("Reader.cs(14,") && line.Contains("'T' cannot be read") && line.Contains("a type parameter"),
            "a group of a read whose type argument JavaScript erases is refused at the group too");
    }

    private static List<string> Errors(Built built) =>
        built.Errors.Split('\n').Where(line => line.Contains(": error ", StringComparison.Ordinal)).ToList();
}
