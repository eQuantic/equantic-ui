using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// An object initializer on a class of the runtime that eqc transpiles from C# sets each member on the object its
/// constructor built (#1993), as it does on a class of the app's own source. Built as an app is built, with the
/// framework read from metadata, it crossed as a configuration object, `new MarkdownRun({ text: 'x', bold: true })`,
/// which the transpiled twin's constructor takes no parameter for: every value was dropped in the browser without a
/// word. A hand-written vocabulary twin takes such a configuration, and a transpiled class does not.
/// </summary>
public sealed class AnInitializerOnATranspiledRuntimeClassTests
{
    [Theory]
    [InlineData("an explicit new", "var run = new MarkdownRun { Text = \"x\", Bold = true };")]
    [InlineData("a target-typed new", "MarkdownRun run = new() { Text = \"x\", Bold = true };")]
    [InlineData("a field's target-typed new", "return Kept.Text + Kept.Bold; } private static readonly MarkdownRun Kept = new() { Text = \"x\", Bold = true }; private static string Unused() { var run = Kept;")]
    public void AnObjectInitializerOnATranspiledRuntimeClass_SetsItsMembersOnTheBuiltObject(string what, string build)
    {
        using var solution = new Solution()
            .App("App", globalUsings: SharedLibrary.Factories, files:
            [
                ("Screens/Home.cs",
                    $$"""
                    using eQuantic.UI.Components;
                    using eQuantic.UI.Primitives;

                    namespace App.Screens;

                    public sealed class Home : StatelessComponent
                    {
                        private static string Probe()
                        {
                            {{build}}
                            return run.Text + run.Bold;
                        }

                        public override VisualNode Build(ComponentContext context) =>
                            Text(Probe(), TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
                    }
                    """),
            ]);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        var home = built.Module("Home")!;
        home.Should().NotMatchRegex(@"new MarkdownRun\(\{", $"{what}: the transpiled twin's constructor takes no configuration, so the values would be dropped");
        home.Should().Contain("new MarkdownRun()", "the object is built by its own constructor");
        home.Should().MatchRegex(@"\.text = 'x'", "and the initializer sets each member on it");
        home.Should().MatchRegex(@"\.bold = true");
    }

    /// <summary>
    /// A class of the vocabulary's own assembly whose twin the runtime transpiles, as it transpiles Forms, Elements,
    /// Sorting and Gestures out of Primitives (#1993). An app reaches it as metadata, in the vocabulary's namespace,
    /// where only its <c>[TwinIsTranspiled]</c> mark tells it apart from a hand-written twin: unmarked, the initializer
    /// crossed as a trailing configuration the transpiled constructor drops, as `FocusScopeNode`'s did.
    /// </summary>
    [Fact]
    public void AnObjectInitializerOnATranspiledVocabularyClass_SetsItsMembersOnTheBuiltObject()
    {
        using var solution = new Solution()
            .App("App", globalUsings: SharedLibrary.Factories, files:
            [
                ("Screens/Home.cs",
                    """
                    using eQuantic.UI.Primitives;

                    namespace App.Screens;

                    public sealed class Home : StatelessComponent
                    {
                        private static string Probe()
                        {
                            var owner = new BuildOwner((component, context, depth) => null!) { HoldsEveryArm = true };
                            return owner.HoldsEveryArm.ToString();
                        }

                        public override VisualNode Build(ComponentContext context) =>
                            Text(Probe(), TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
                    }
                    """),
            ]);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        var home = built.Module("Home")!;
        home.Should().NotMatchRegex(@"new BuildOwner\([^;]*\{\s*holdsEveryArm", "the transpiled twin's constructor takes no configuration, so the value would be dropped");
        home.Should().MatchRegex(@"\.holdsEveryArm = true", $"the initializer sets the member on the built object:\n{home}");
    }

    /// <summary>
    /// An app's own recognizer over the vocabulary's <c>GestureRecognizer</c>, whose twin the runtime transpiles: its
    /// module imports the base from the runtime, as before the mark. The mark says how the twin is written, and the
    /// runtime's own modules are the only ones that hold it as a sibling: taken for a sibling here, <c>extends</c> named
    /// a module the app never writes, and the page could not load.
    /// </summary>
    [Fact]
    public void AnAppsRecognizerOverATranspiledVocabularyClass_ImportsItsBaseFromTheRuntime()
    {
        using var solution = new Solution()
            .App("App", globalUsings: SharedLibrary.Factories, files:
            [
                ("Gestures/Tap.cs",
                    """
                    using eQuantic.UI.Primitives;

                    namespace App.Gestures;

                    public sealed class Tap : GestureRecognizer
                    {
                        public override bool IsPointerAllowed(PointerEvent down) => true;

                        protected override void AddAllowedPointer(PointerEvent down) { }

                        protected override void HandleEvent(PointerEvent ev) => Resolve(GestureDisposition.Accepted);

                        public override void AcceptGesture(int pointer) { }

                        public override void RejectGesture(int pointer) { }
                    }
                    """),
                ("Screens/Home.cs",
                    """
                    using eQuantic.UI.Primitives;
                    using App.Gestures;

                    namespace App.Screens;

                    public sealed class Home : StatelessComponent
                    {
                        private static string Probe() => new Tap().ToString()!;

                        public override VisualNode Build(ComponentContext context) =>
                            Text(Probe(), TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
                    }
                    """),
            ]);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        var tap = built.Module("Tap")!;
        tap.Should().Contain("extends GestureRecognizer");
        tap.Should().MatchRegex(@"import \{[^}]*\bGestureRecognizer\b[^}]*\} from ""@equantic/runtime""", $"the base is the runtime's:\n{tap}");
        tap.Should().NotContain("from \"./GestureRecognizer\"");
    }

    /// <summary>
    /// An app's own language over the code editor's <c>CurlyBraceLanguage</c>, of a namespace the runtime transpiles whole:
    /// its module imports the base from the runtime too. The runtime's own languages (<c>CSharpLanguage</c>) hold it as a
    /// sibling; an app's named <c>./CurlyBraceLanguage</c>, a module it never writes (found by the secondary review).
    /// </summary>
    [Fact]
    public void AnAppsLanguageOverTheEnginesBase_ImportsItsBaseFromTheRuntime()
    {
        using var solution = new Solution()
            .App("App", globalUsings: SharedLibrary.Factories, files:
            [
                ("Languages/Toy.cs",
                    """
                    using System.Collections.Generic;
                    using eQuantic.UI.Code;

                    namespace App.Languages;

                    public sealed class Toy : CurlyBraceLanguage
                    {
                        public override string Name => "Toy";
                        protected override IReadOnlySet<string> ReservedWords { get; } = new HashSet<string> { "let" };
                        protected override IReadOnlySet<string> TypeWords { get; } = new HashSet<string> { "int" };
                        protected override IReadOnlySet<string> ConstantWords { get; } = new HashSet<string> { "nil" };
                    }
                    """),
                ("Screens/Home.cs",
                    """
                    using eQuantic.UI.Primitives;
                    using App.Languages;

                    namespace App.Screens;

                    public sealed class Home : StatelessComponent
                    {
                        public override VisualNode Build(ComponentContext context) =>
                            Text(new Toy().Name, TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
                    }
                    """),
            ]);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        var toy = built.Module("Toy")!;
        toy.Should().Contain("extends CurlyBraceLanguage");
        toy.Should().MatchRegex(@"import \{[^}]*\bCurlyBraceLanguage\b[^}]*\} from ""@equantic/runtime""", $"the base is the runtime's:\n{toy}");
        toy.Should().NotContain("from \"./CurlyBraceLanguage\"");
    }
}
