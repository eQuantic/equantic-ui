using eQuantic.UI.Compiler.CodeGen;
using FluentAssertions;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace eQuantic.UI.Compiler.Tests.Strategies;

public class MissingStrategiesTests
{
    /// <summary>
    /// A range used as a VALUE. It used to convert to `{ start: 1, end: 5 }` and this test blessed
    /// it — but nothing on the JavaScript side ever read that object, so the only thing the shape
    /// bought was silence. Slicing with a range is <see cref="Strategies.RangeIndexerTests"/>;
    /// storing one is reported.
    /// </summary>
    [Fact]
    public void RangeAsAValue_IsReportedRatherThanFaked()
    {
        TestHelper.DiagnosticsFor("var r = 1..5")
            .Should().Contain(d => d.Code == "EQ2004");
    }

    /// <summary>
    /// The exception goes to the runtime as an ARGUMENT, evaluated where C# evaluates it: it was an
    /// arrow invoked in place, and an `await` in the exception landed in an arrow that is not async
    /// (#539).
    /// </summary>
    [Fact]
    public void ThrowExpression_RaisesItsExceptionAsAnArgument()
    {
        var js = ConvertExpression("x ?? throw new Exception()");
        Assert.Contains("x ?? $eq.exceptions.raise($eq.exceptions.create(['System.Exception']))", js);
        Assert.DoesNotContain("=>", js);
    }

    [Fact]
    public void StackAlloc_Int_ConvertsToInt32Array()
    {
        var code = "stackalloc int[10]";
        var js = ConvertExpression(code);
        Assert.Equal("new Int32Array(10)", js);
    }
    
    // JavaScript has no typed array for these: each slot holds the type's zero, where it was undefined until written (#2961).
    [Theory]
    [InlineData("stackalloc bool[3]", "new Array(3).fill(false)")]
    [InlineData("stackalloc long[3]", "new Array(3).fill($eq.num.long(0))")]
    public void StackAlloc_OfAnyOtherType_HoldsItsZero(string code, string emitted) => Assert.Equal(emitted, ConvertExpression(code));

    [Fact]
    public void StackAlloc_Initializer_ConvertsToTypedArrayWithValues()
    {
        var code = "stackalloc int[] { 1, 2, 3 }";
        var js = ConvertExpression(code);
        Assert.Equal("new Int32Array([1, 2, 3])", js);
    }

    [Fact]
    public void LockStatement_UnwrapsBody()
    {
        var code = "lock(obj) { x = 1; }";
        var js = ConvertStatement(code);
        // Should preserve block structure (layout aside: the writer puts statements on lines)
        var expected = "{x=1;}";
        Assert.Contains(expected, System.Text.RegularExpressions.Regex.Replace(js, @"\s+", ""));
        // The gate is evaluated, once, and refused when null, as Monitor.Enter refuses it; nothing is
        // held, so no `lock` remains.
        Assert.Contains("$eq.lockGate(", js);
        Assert.DoesNotContain("lock(", js);
        Assert.DoesNotContain("lock (", js);
    }
    
    [Fact]
    public void AYieldInNoIteratorsBody_FailsTheBuild()
    {
        var converter = new CSharpToJsConverter();
        converter.ConvertStatement(SyntaxFactory.ParseStatement("yield return 1;"));
        Assert.Contains(converter.Diagnostics, diagnostic => diagnostic is { Code: "EQ1004", Severity: ConversionSeverity.Error });
    }

    private string ConvertExpression(string code)
    {
        var converter = new CSharpToJsConverter();
        var expr = SyntaxFactory.ParseExpression(code);
        return converter.ConvertExpression(expr);
    }

    private string ConvertStatement(string code)
    {
        var converter = new CSharpToJsConverter();
        // Parse as GlobalStatement for simple statements or Block for blocks
        // For 'lock', SyntaxFactory.ParseStatement works
        var stmt = SyntaxFactory.ParseStatement(code);
        return converter.ConvertStatement(stmt);
    }
}
