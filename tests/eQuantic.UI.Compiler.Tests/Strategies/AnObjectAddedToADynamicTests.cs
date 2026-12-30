using eQuantic.UI.Compiler.CodeGen;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace eQuantic.UI.Compiler.Tests.Strategies;

/// <summary>
/// An <c>object</c> added to a <c>dynamic</c> is bound by .NET when it runs, a text where the <c>dynamic</c> holds one and a
/// <c>RuntimeBinderException</c> for anything else (#2883). The browser added the two as it could, <c>12</c> for a 1 and a 2,
/// so the build refuses the sum. One beside a <c>string</c> is C#'s concatenation, whatever the other holds.
/// </summary>
public class AnObjectAddedToADynamicTests
{
    [Theory]
    [InlineData("object total = 1; dynamic step = 2; total += step; return total;", "total += step")]
    [InlineData("object total = 1; dynamic step = 2; return total + step;", "total + step")]
    [InlineData("object total = 1; dynamic step = 2; return step + step + total;", "step + step + total")]
    [InlineData("object total = 1; dynamic step = 2; return step + total;", "step + total")]
    [InlineData("object total = 1; dynamic step = 2; step += total; return step;", "step += total")]
    [InlineData("System.IComparable total = 1; dynamic step = 2; total += step; return total;", "total += step")]
    [InlineData("System.IComparable total = 1; dynamic step = 2; return total + step;", "total + step")]
    [InlineData("System.ValueType total = 1; dynamic step = 2; return total + step;", "total + step")]
    [InlineData("System.Enum total = System.DayOfWeek.Friday; dynamic step = 2; return step + total;", "step + total")]
    public void IsRefused_NamingTheSum(string body, string sum) =>
        Refusals(body).Should().ContainSingle()
            .Which.Should().Match<ConversionDiagnostic>(refusal => refusal.Code == "EQ1004" && refusal.Message.StartsWith($"'{sum}' adds an object and a dynamic"));

    [Theory]
    [InlineData("object total = 1; dynamic step = 2; return (int)total + step;")]
    [InlineData("object total = 1; dynamic step = 2; return total + (string)step.ToString();")]
    [InlineData("dynamic a = 1; dynamic b = 2; a += b; return a + b;")]
    [InlineData("dynamic a = 1; a += \"x\"; return \"y\" + a;")]
    [InlineData("object a = 1; a += \"x\"; return \"y\" + a;")]
    [InlineData("System.IComparable a = 1; dynamic b = 2; a += \"x\"; return a + (\"y\" + b);")]
    [InlineData("object total = 1; dynamic step = 2; return step + \"x\" + total;")]
    [InlineData("object total = 1; dynamic step = 2; return total + (\"x\" + step);")]
    [InlineData("object total = 1; dynamic step = 2; return (step += \"x\") + total;")]
    public void ASumThatSaysWhatItAdds_IsWritten(string body) => Refusals(body).Should().BeEmpty();

    private static IReadOnlyList<ConversionDiagnostic> Refusals(string body)
    {
        var tree = CSharpSyntaxTree.ParseText($"public class Sample {{ public object Run() {{ {body} }} }}");
        var compilation = CSharpCompilation.Create("Sums", [tree], References.Value,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        var converter = new CSharpToJsConverter { SymbolsAreAuthoritative = true };
        converter.SetSemanticModel(compilation.GetSemanticModel(tree));
        converter.Convert(tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().Single().Body!);
        return converter.Diagnostics.Where(d => d.Severity == ConversionSeverity.Error).ToList();
    }

    /// <summary>The framework, through the one owner of the test process's references (#549).</summary>
    private static readonly Lazy<MetadataReference[]> References = new(() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(TestReferences.Of)
            .ToArray());
}
