using eQuantic.UI.Compiler.CodeGen;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace eQuantic.UI.Compiler.Tests.Strategies;

/// <summary>
/// .NET's shared random source crosses to the browser's own (#989): <c>Random.Shared</c>'s <c>NextDouble</c> and its
/// three <c>Next</c>, called or taken as a method group, draw from <c>Math.random()</c>. A source built by a
/// constructor, one held as a value and a member the browser has no draw for stay refused (EQ2004): a seeded
/// sequence is .NET's, and no value of the browser is the source.
/// </summary>
public class RandomStrategyTests
{
    [Theory]
    [InlineData("return Random.Shared.NextDouble();", "Math.random()")]
    [InlineData("return Random.Shared.Next();", "Math.floor(Math.random() * 2147483647)")]
    [InlineData("return Random.Shared.Next(6);", "$eq.guard.throwIfNegativeCount(6, 'maxValue')")]
    [InlineData("return Random.Shared.Next(1, 7);", "cannot be greater than maxValue.")]
    [InlineData("return System.Random.Shared.NextDouble();", "Math.random()")]
    [InlineData("return Shared.NextDouble();", "Math.random()")]
    // A group is the delegate its call is, and the source is not held: there is no value to hold.
    [InlineData("Func<double> dice = Random.Shared.NextDouble; return dice();", "() => Math.random()")]
    [InlineData("Func<int, int> die = Random.Shared.Next; return die(6);", "throwIfNegativeCount(maxValue, 'maxValue')")]
    // The key of an ordering, of the least and of the greatest, which the runtime reads once an element (#2767),
    // whichever way it is written.
    [InlineData("return new[] { 1, 2, 3 }.OrderBy(_ => Random.Shared.Next()).ToList();", "Math.random()")]
    [InlineData("return new[] { 1, 2, 3 }.OrderBy(n => n).ThenByDescending(n => n + Random.Shared.NextDouble()).ToList();", "Math.random()")]
    [InlineData("return new[] { 1, 2, 3 }.OrderByDescending(Random.Shared.Next).ToList();", "Math.random()")]
    [InlineData("return (from n in new[] { 1, 2, 3 } orderby Random.Shared.Next(9) select n).ToList();", "Math.random()")]
    [InlineData("return new[] { 1, 2, 3 }.OrderBy(Shared.Next).ToList();", "Math.random()")]
    [InlineData("return new[] { 1, 2, 3 }.MinBy(_ => Random.Shared.Next());", "Math.random()")]
    [InlineData("return new[] { 1, 2, 3 }.MaxBy(keySelector: _ => Shared.NextDouble());", "Math.random()")]
    [InlineData("return new[] { 1, 2, 3 }.MaxBy(Random.Shared.Next);", "Math.random()")]
    public void TheSharedSource_DrawsFromTheBrowsersOwn(string body, string written)
    {
        var (js, diagnostics) = Convert(body);

        diagnostics.Where(d => d.Severity == ConversionSeverity.Error).Should().BeEmpty();
        js.Should().Contain(written);
        js.Should().NotContain("Random.shared", "the browser has no such object");
    }

    [Theory]
    // A source held as a value is no value of the browser's.
    [InlineData("var dice = Random.Shared; return dice.Next();")]
    [InlineData("return Random.Shared;")]
    // A draw the browser has no number for.
    [InlineData("return Random.Shared.NextInt64();")]
    [InlineData("var buffer = new byte[4]; Random.Shared.NextBytes(buffer); return buffer;")]
    // A seeded sequence is .NET's.
    [InlineData("return new Random(42).Next();")]
    public void AnyOtherUseOfRandom_IsRefused(string body)
    {
        var (_, diagnostics) = Convert(body);

        diagnostics.Where(d => d.Severity == ConversionSeverity.Error).Should().NotBeEmpty()
            .And.OnlyContain(d => d.Code == "EQ2004");
    }

    private static (string Js, IReadOnlyList<ConversionDiagnostic> Diagnostics) Convert(string body)
    {
        var source = "using System;\nusing System.Linq;\nusing static System.Random;\npublic class Sample { public object Run() {\n        " + body + "\n    } }\n";
        var tree = CSharpSyntaxTree.ParseText(source);
        var compilation = CSharpCompilation.Create("SharedRandom", [tree], References.Value,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        var converter = new CSharpToJsConverter { SymbolsAreAuthoritative = true };
        converter.SetSemanticModel(compilation.GetSemanticModel(tree));
        var run = tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().Single(m => m.Identifier.Text == "Run");
        return (converter.Convert(run.Body!), converter.Diagnostics.ToList());
    }

    /// <summary>The framework, through the one owner of the test process's references (#549).</summary>
    private static readonly Lazy<MetadataReference[]> References = new(() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(TestReferences.Of)
            .ToArray());
}
