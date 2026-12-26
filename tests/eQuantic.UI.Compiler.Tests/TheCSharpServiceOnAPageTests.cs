using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// The C# service of the code editor (<c>eQuantic.UI.Code.CSharp</c>) runs where .NET does, and a browser has none. Its types
/// are named the way every provider is, so a page can write the very line a desktop screen writes, and without the refusal it
/// would build and stop at hydration for want of a module nobody wrote (#2933).
/// </summary>
public sealed class TheCSharpServiceOnAPageTests
{
    private static Built Page(string completions)
    {
        var solution = new Solution();
        solution.App("App", globalUsings: SharedLibrary.Factories, files:
        [
            ("Screens/Script.cs", $$"""
                using eQuantic.UI.Code;
                using eQuantic.UI.Code.CSharp;
                using eQuantic.UI.Components;
                using eQuantic.UI.Primitives;

                namespace App.Screens;

                public sealed class Script : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context) =>
                        new CodeEditor("var total = 1;", "csharp") { Completions = [{{completions}}] };
                }
                """),
        ]);
        using (solution) return solution.Build();
    }

    [Theory]
    [InlineData("new CSharpProject().File(\"Script.cs\")")]
    [InlineData("new CSharpProject(new CSharpProjectSettings { Nullable = false }).File(\"Script.cs\")")]
    public void APageThatNamesIt_FailsTheBuild(string completions)
    {
        var built = Page(completions);

        built.Failed.Should().BeTrue("a browser has no .NET to run it on");
        built.ErrorsIn("App").Should().NotBeEmpty().And.OnlyContain(error => error.Contains("error EQ2010"));
        built.Errors.Should().Contain("CSharpProject");
    }

    [Fact]
    public void ThePageBesideIt_WithoutTheService_Builds()
    {
        var built = Page("");

        built.Failed.Should().BeFalse("only the service is refused:\n{0}", built.Errors);
    }
}
