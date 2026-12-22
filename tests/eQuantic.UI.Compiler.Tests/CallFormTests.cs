using eQuantic.UI.Compiler.CodeGen;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// What a call is written as where a run cannot tell it, or where no run reaches it: an extension over <c>this ref</c>, whose
/// class the conformance harness does not carry, and the calls and writes that need nothing more than they had. What each
/// form answers is held by <c>CallFormConformanceTests</c> and <c>ValueCopyConformanceTests</c>.
/// </summary>
public class CallFormTests
{
    private const string Types = """
        public struct Cell { public int Value; public void Add(int by) { Value += by; } }
        public class Put { public Cell At; public int Count; public int Keep(Cell c) { At = c; return 5; } }
        public static class Cells
        {
            public static void Bump(this ref Cell cell) { cell.Value++; }
            public static void Reset(this ref Cell cell, Cell to) { cell = to; cell.Value++; }
            public static Cell Taken(this ref Cell cell) { var was = cell; cell.Value = 0; return was; }
        }
        """;

    private static string Convert(string member, string name)
    {
        var tree = CSharpSyntaxTree.ParseText(Types + "\npublic class Wrapper { private Put put = new Put(); " + member + " }");
        var compilation = CSharpCompilation.Create("probe", [tree], [TestReferences.Of(typeof(object).Assembly.Location)],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        var converter = new CSharpToJsConverter();
        converter.SetSemanticModel(compilation.GetSemanticModel(tree));
        var method = tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().Single(declared => declared.Identifier.ValueText == name);
        return string.Join(' ', converter.Convert(method.Body!).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>
    /// The receiver of an extension over <c>this ref</c> is the caller's variable, and no call hands it back: a member and the
    /// whole of it are written in place on the value the caller gave the variable for itself, and what the method takes from it
    /// is a copy (#2686).
    /// </summary>
    [Theory]
    [InlineData("Reset", "Object.assign(cell, to);")]
    [InlineData("Taken", "let was = cell.$clone();")]
    public void TheReceiverOfARefExtension_IsWrittenInPlace(string method, string written) =>
        Convert("", method).Should().Contain(written);

    [Fact]
    public void ACallOfARefExtension_GivesTheVariableItsOwnCopyFirst() =>
        Convert("public int Run() { var a = new Cell(); var b = a; a.Bump(); return b.Value; }", "Run")
            .Should().MatchRegex(@"\(a = a\.\$clone\(\), \S*bump\(a\)\);");

    /// <summary>
    /// The value is evaluated ahead of the copy only where it can reach what is written into: a local no lambda names is out of
    /// reach of any method it is not handed to, and arithmetic, a constant and the platform's own functions over numbers run no
    /// code of the app.
    /// </summary>
    [Theory]
    [InlineData("var a = new Cell(); a.Value = 4;", "(a = a.$clone(), a.value = 4)")]
    [InlineData("var a = new Cell(); a.Value = put.Keep(default);", "(a = a.$clone(), a.value = this.put.keep(")]
    [InlineData("var a = new Cell(); a.Add(put.Count);", "(a = a.$clone(), a.add(this.put.count))")]
    [InlineData("put.At.Value = System.Math.Max(put.Count, 3);", "(this.put.at = this.put.at.$clone(), this.put.at.value = Math.max(")]
    [InlineData("var a = new Cell(); a.Value = put.Keep(a);", "(($v0) => (a = a.$clone(), a.value = $v0))(this.put.keep(a))")]
    public void TheValueIsEvaluatedAheadOfTheCopy_OnlyWhereItCanReachIt(string body, string written) =>
        Convert($"public void Run() {{ {body} }}", "Run").Should().Contain(written);
}
