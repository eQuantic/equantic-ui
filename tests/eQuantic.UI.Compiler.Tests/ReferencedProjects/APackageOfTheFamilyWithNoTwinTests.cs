using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// A package of the SDK's own family is asked for its twin as any other package is (#2552). An assembly named
/// <c>eQuantic.UI.*</c> was taken for one whose twins the runtime ships, whatever the runtime has, so a page that named
/// a type of a chart adapter, of Lottie or of a design language built with no diagnostic: its module wrote the class's
/// name and imported nothing, and the page the server had drawn stopped at a ReferenceError in the browser. The question
/// is what the runtime provides, by the assemblies it carries and by the types that say it does
/// (<c>[RuntimeProvided]</c>), and never how an assembly is named.
/// </summary>
public class APackageOfTheFamilyWithNoTwinTests
{
    /// <summary>A package of the family, named as one, with no sources and nothing of it in the runtime.</summary>
    private const string Family =
        """
        using eQuantic.UI.Primitives;
        using eQuantic.UI.Web;

        namespace eQuantic.UI.Something;

        public static class SeededTheme
        {
            public static IAppTheme FromSeed(Color seed) => PhotonTheme.Instance;
            public static string Label => "seeded";
            public const int Roles = 26;
            public static string Say(this Color seed) => "said";
            public static string Name(int at) => "n" + at;
        }

        public enum Tone { Calm, Loud }

        public sealed record Palette(string Name);

        public record Tint(string Name);

        public sealed record Stored(string Name, int At);

        public class Shade { public string Name { get; set; } = ""; }

        public class Player : HtmlElement
        {
            public string Source { get; set; } = "";
            public override HtmlNode Render() => new() { Tag = "player" };
        }
        """;

    private const string Package = "eQuantic.UI.Something";

    private static Solution With(string body, string beside = "") =>
        new Solution()
            .Package(Package, ("Family.cs", Family))
            .App("App", references: [Package], globalUsings: SharedLibrary.Factories, files: [("Screens/Home.cs",
                $$"""
                using eQuantic.UI.Primitives;
                using eQuantic.UI.Something;
                using eQuantic.UI.Web;
                namespace App.Screens;

                public sealed class Home : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context) => {{body}};
                    private static string Said(object value) => value?.ToString() ?? "";
                }

                {{beside}}
                """)]);

    /// <summary>The issue's component, a theme of the package's over a subtree, and each other way a page names a type
    /// of the package: a read, a call, an extension, a construction, a test, a method group, and its markup.</summary>
    [Theory]
    [InlineData("new Theme(SeededTheme.FromSeed(Color.FromRgb(0, 80, 160)), Text(\"seeded\", TypeRole.BodyM))",
        "'eQuantic.UI.Something.SeededTheme.FromSeed'")]
    [InlineData("Text(SeededTheme.Label, TypeRole.BodyM)", "'eQuantic.UI.Something.SeededTheme.Label'")]
    [InlineData("Text(Color.FromRgb(0, 80, 160).Say(), TypeRole.BodyM)", "'eQuantic.UI.Something.SeededTheme.Say'")]
    [InlineData("Text(new Palette(\"p\").Name, TypeRole.BodyM)", "'eQuantic.UI.Something.Palette'")]
    [InlineData("Text(Said(context) is { } said && (object)said is Palette ? \"p\" : \"n\", TypeRole.BodyM)",
        "'eQuantic.UI.Something.Palette'")]
    [InlineData("Text(string.Join(',', new[] { 1, 2 }.Select(SeededTheme.Name)), TypeRole.BodyM)",
        "'eQuantic.UI.Something.SeededTheme.Name'")]
    [InlineData("Text(Said(new Player { Source = \"a.lottie\" }), TypeRole.BodyM)", "'eQuantic.UI.Something.Player'")]
    public void ATypeOfTheFamilyTheRuntimeDoesNotHave_FailsTheBuildWhereAPageNamesIt(string body, string named)
    {
        using var solution = With(body);
        var built = solution.Build();

        built.Failed.Should().BeTrue("the runtime has no twin of a type this package declares");
        built.ErrorsIn("App").Should().ContainSingle()
            .Which.Should().Contain("error EQ2004").And.Contain(named).And.Contain($"'{Package}'");
        built.Module("Home").Should().BeNull("a refused page writes no module");
    }

    /// <summary>A class of the app's over one of the package's, a component and a plain one, and the ones it may derive from.</summary>
    [Theory]
    [InlineData("public sealed class Mine : Player { }", "new Mine()", "'eQuantic.UI.Something.Player'")]
    [InlineData("public sealed class Mine : Shade { public string Of() => \"m\"; }", "new Mine().Of()", "'eQuantic.UI.Something.Shade'")]
    [InlineData("public sealed record Mine(int At) : Tint(\"t\");", "new Mine(1)", "'eQuantic.UI.Something.Tint'")]
    public void AClassOfTheAppsOverOneOfThem_FailsTheBuildWhereItSaysSo(string declared, string used, string named)
    {
        using var solution = With($"Text(Said({used}), TypeRole.BodyM)", declared);
        var built = solution.Build();

        built.Failed.Should().BeTrue("the class would extend one nothing in the browser defines");
        built.ErrorsIn("App").Should().Contain(error => error.Contains("error EQ2004") && error.Contains(named)
            && error.Contains("`Mine` would extend a class nothing defines"));
    }

    /// <summary>One only the server uses says so and gets no module: the browser asks nothing of its base. Named by a page, it
    /// is refused there.</summary>
    [Theory]
    [InlineData("\"p\"", null)]
    [InlineData("Said(new Mine())", "'App.Screens.Mine' never reaches the browser")]
    public void AServerOnlyClassOverOneOfThem_StaysOnTheServer(string text, string? refused)
    {
        using var solution = With($"Text({text}, TypeRole.BodyM)", "[ServerOnly] public sealed class Mine : Player { }");
        var built = solution.Build();

        built.Failed.Should().Be(refused is not null, built.Errors);
        built.Module("Mine").Should().BeNull();
        if (refused is not null) built.ErrorsIn("App").Should().ContainSingle().Which.Should().Contain("error EQ2010").And.Contain(refused);
    }

    /// <summary>A base of the app's own over one of them stays on the server too, and so does what derives from it and
    /// says so. One that does not say so would extend a class no module declares, and is refused.</summary>
    [Theory]
    [InlineData("[ServerOnly] ", null)]
    [InlineData("", "'App.Screens.Branded' never reaches the browser")]
    public void AClassOverAServerOnlyOneOfTheApps_StaysOnTheServerOrIsRefused(string mark, string? refused)
    {
        using var solution = With("Text(\"p\", TypeRole.BodyM)",
            $"[ServerOnly] public abstract class Branded : Player {{ }} {mark}public sealed class Mine : Branded {{ }}");
        var built = solution.Build();

        built.Failed.Should().Be(refused is not null, built.Errors);
        built.Module("Branded").Should().BeNull();
        built.Module("Mine").Should().BeNull();
        if (refused is not null) built.ErrorsIn("App").Should().Contain(error => error.Contains("error EQ2010") && error.Contains(refused));
    }

    /// <summary>A positional record of the family's a page holds is read by its members, the compiler's own
    /// <c>Deconstruct</c> called by hand included.</summary>
    [Theory]
    [InlineData("var (name, at) = stored; return name + at;")]
    [InlineData("stored.Deconstruct(out var name, out var at); return name + at;")]
    public void ARecordOfTheFamilysAServerAnswers_IsReadByItsMembers(string body)
    {
        using var solution = With("Text(\"p\", TypeRole.BodyM)",
            $"public sealed class Shown(Stored stored) : StatelessComponent {{ private string Of() {{ {body} }} "
            + "public override VisualNode Build(ComponentContext context) => Text(Of(), TypeRole.BodyM); }");
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Shown").Should().Contain("name").And.Contain("at").And.NotContain("deconstruct(");
    }

    [Fact]
    public void AClassOfTheAppsOverTheRuntimesElement_Builds()
    {
        using var solution = With("Text(\"p\", TypeRole.BodyM)", "public sealed class Mine : HtmlElement { public override HtmlNode Render() => new() { Tag = \"m\" }; }");
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
    }

    /// <summary>What names no class builds as it did: a constant and an enum's member are their values, and a
    /// type's name is text.</summary>
    [Theory]
    [InlineData("SeededTheme.Roles.ToString()", "String(26)")]
    [InlineData("Tone.Loud.ToString()", "'Loud'")]
    [InlineData("nameof(Palette)", "'Palette'")]
    public void AValueOfTheFamily_Builds(string expression, string written)
    {
        using var solution = With($"Text({expression}, TypeRole.BodyM)");
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Home").Should().Contain(written).And.NotContain("SeededTheme.").And.NotContain("Tone.");
    }

    /// <summary>The web's own types the runtime has are provided by it: the markup an app writes by hand, its style, its
    /// nodes and the class names it joins.</summary>
    [Theory]
    [InlineData("Said(new DynamicElement { TagName = \"p\", Style = new HtmlStyle { ZIndex = \"2\" } })", "DynamicElement")]
    [InlineData("eQuantic.UI.Web.Styling.ClassBuilder.Create().Add(\"a\").Build()", "$eq.css.classBuilder.create()")]
    [InlineData("Said(new eQuantic.UI.Web.Styling.ClassBuilder().Add(\"a\"))", "new ClassBuilder()")]
    [InlineData("Said(new HtmlNode { Tag = \"p\" })", "tag: 'p'")]
    [InlineData("Said(HtmlNode.Text(\"p\"))", "textContent: 'p'")]
    [InlineData("eQuantic.UI.Web.Styling.ClassBuilderExtensions.JoinClasses(\"a\", \"b\")", "$eq.css.joinClasses('a', 'b')")]
    [InlineData("eQuantic.UI.Web.Styling.ClassBuilderExtensions.WhenClass(true, \"a\") ?? \"\"", "$eq.css.whenClass(true, 'a'")]
    [InlineData("eQuantic.UI.Web.Styling.ClassBuilderExtensions.JoinClasses(new string?[] { \"a\", null })", "$eq.css.joinClasses(...['a', null])")]
    [InlineData("eQuantic.UI.Web.Styling.ClassBuilderExtensions.WhenClass(fallback: \"b\", condition: false, className: \"a\") ?? \"\"", "$eq.css.whenClass(false, 'a', 'b')")]
    public void AWebTypeTheRuntimeHas_Builds(string expression, string written)
    {
        using var solution = With($"Text({expression}, TypeRole.BodyM)");
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Home").Should().Contain(written);
    }
}
