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

        Errors(solution.Build()).Should().Contain(line => line.Contains("error EQ2020")
            && line.Contains("'Vendor.Tints' cannot be read from the theme") && line.Contains("has no twin"));
    }

    private static List<string> Errors(Built built) =>
        built.Errors.Split('\n').Where(line => line.Contains(": error ", StringComparison.Ordinal)).ToList();
}
