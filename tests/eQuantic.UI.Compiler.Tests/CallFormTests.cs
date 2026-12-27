using eQuantic.UI.Compiler;
using eQuantic.UI.Compiler.Services;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>Where the build says what it refuses inside a call it reads in another form. What each form answers is held by
/// <c>CallFormConformanceTests</c>.</summary>
public class CallFormTests
{
    /// <summary>
    /// A call read without the parentheses around its method is a tree of its own, and what is said about its nodes is said
    /// where they are written.
    /// </summary>
    [Theory]
    [InlineData("return ((Twice))(AppContext.BaseDirectory.Normalize());", "AppContext.BaseDirectory.Normalize")]
    [InlineData("return (((Twice)))(1 + ((Twice))(AppContext.BaseDirectory.Normalize()));", "AppContext.BaseDirectory.Normalize")]
    [InlineData("return ((Twice))(1..3);", "1..3")]
    [InlineData("return (((Twice)))(1 + ((Twice))(1..3));", "1..3")]
    public void AnErrorInsideAFreedCall_NamesItsOwnPlace(string body, string at)
    {
        var source = $"using System;\n\npublic class Freed\n{{\n    int Twice(object x) => 2;\n    public int Run()\n    {{\n        {body}\n    }}\n}}\n";
        var plain = source.Replace("(((Twice)))", "Twice").Replace("((Twice))", "Twice");
        var errors = Errors(source, "Freed");
        errors.Select(error => error.Code).Should().Equal(Errors(plain, "Freed").Select(error => error.Code)).And.NotBeEmpty();
        errors.Select(PositionOf).Should().AllBeEquivalentTo(PositionIn(source, body, at));
    }

    private static (int Line, int Column) PositionOf(CompilationError error) => (error.Line, error.Column);

    /// <summary>The 1-based line and column of <paramref name="part"/>, inside the first <paramref name="within"/>.</summary>
    private static (int Line, int Column) PositionIn(string source, string within, string part)
    {
        var around = source.IndexOf(within, StringComparison.Ordinal);
        var at = source.IndexOf(part, around, StringComparison.Ordinal);
        return (source[..at].Count(character => character == '\n') + 1, at - source.LastIndexOf('\n', at));
    }

    private static IReadOnlyList<CompilationError> Errors(string source, string name)
    {
        var tree = CSharpSyntaxTree.ParseText(source, ParseDefaults.Options, path: "Probe.cs");
        var compilation = CSharpCompilation.Create("Probe", [tree],
            ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
                .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)).Select(path => (MetadataReference)TestReferences.Of(path)),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(compilation);
        return compiler.CompileSource(source, "Probe.cs").Single(result => result.ComponentName == name).Errors;
    }
}
