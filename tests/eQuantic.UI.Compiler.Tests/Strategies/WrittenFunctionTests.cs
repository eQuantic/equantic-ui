using eQuantic.UI.Compiler.CodeGen;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace eQuantic.UI.Compiler.Tests.Strategies;

/// <summary>
/// A function written inside a member is one delegate for its object and its place where a later run's may be compared to
/// it, and is written as it stands where nothing can tell (#3361).
/// </summary>
public class WrittenFunctionTests
{
    private const string Types = """
        public class Bell { public event Action Rang; public void Hook(Action a) => Rang += a; public void Unhook(Action a) => Rang -= a; }
        public class Kept { public Action Go { get; set; } }
        """;

    [Fact]
    public void ALocalFunctionHandedOn_IsOneForItsObjectAndItsPlace() =>
        Convert("public class Sample { int n; public object Run() { void Hear() => n++; new Bell().Hook(Hear); return n; } }")
            .Should().Contain("hook($eq.delegates.of(this, 'Sample.Run()#0', () => hear))");

    [Fact]
    public void AStaticOne_IsOneForItsPlace() =>
        Convert("public class Sample { public object Run() { static int One(int n) => n; Func<int, int> f = One; return f; } }")
            .Should().Contain("let f = $eq.delegates.ofStatic('Sample.Run()#0', one);");

    [Fact]
    public void ALocalFunctionThatIsOnlyCalled_IsWrittenAsItIs() =>
        Convert("public class Sample { int n; public object Run() { void Hear() => n++; Hear(); return n; } }")
            .Should().NotContain("$eq.delegates");

    [Fact]
    public void AFunctionOverAVariable_IsWrittenAsItIs() =>
        Convert("public class Sample { public object Run() { var n = 0; void Hear() => n++; Action b = () => n++; new Bell().Hook(Hear); new Bell().Hook(b); return n; } }")
            .Should().NotContain("$eq.delegates");

    [Theory]
    [InlineData("return new[] { 1 }.Select(n => n + 1).Count();")]
    [InlineData("Func<int, int> next = n => n + 1; return next(1);")]
    [InlineData("Action go = null; go = () => n++; go?.Invoke(); return n;")]
    [InlineData("new Bell().Hook(() => n++); return n;")]
    [InlineData("var bell = new Bell(); bell.Rang += () => n++; return n;")]
    public void ALambdaNothingTellsApart_IsWrittenAsItIs(string body) =>
        Convert($"public class Sample {{ int n; public object Run() {{ {body} }} }}").Should().NotContain("$eq.delegates.of");

    [Theory]
    [InlineData("Action go = () => n++; new Bell().Hook(go); return n;", "let go = $eq.delegates.of(this, 'Sample.Run()#0', () => () => ")]
    [InlineData("Action a = () => n++, b = () => n--; return a == b;", "b = $eq.delegates.of(this, 'Sample.Run()#1', () => () => ")]
    [InlineData("new Bell().Unhook(() => n++); return n;", "unhook($eq.delegates.of(this, 'Sample.Run()#0', () => () => ")]
    [InlineData("var kept = new Kept(); kept.Go = static () => { }; return kept;", "kept.go = $eq.delegates.ofStatic('Sample.Run()#0', () => ")]
    public void ALambdaAnotherRunsMayBeComparedTo_IsOneForItsPlace(string body, string written) =>
        Convert($"public class Sample {{ int n; public object Run() {{ {body} }} }}").Should().Contain(written);

    private static string Convert(string source)
    {
        var tree = CSharpSyntaxTree.ParseText("using System;\nusing System.Linq;\n" + source + "\n" + Types);
        var compilation = CSharpCompilation.Create("WrittenFunction", [tree], References.Value,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        var converter = new CSharpToJsConverter { SymbolsAreAuthoritative = true };
        converter.SetSemanticModel(compilation.GetSemanticModel(tree));
        var run = tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().Single(m => m.Identifier.Text == "Run");
        var written = converter.Convert(run.Body!);
        converter.Diagnostics.Should().BeEmpty();
        return written;
    }

    /// <summary>The framework, through the one owner of the test process's references (#549).</summary>
    private static readonly Lazy<MetadataReference[]> References = new(() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(TestReferences.Of)
            .ToArray());
}
