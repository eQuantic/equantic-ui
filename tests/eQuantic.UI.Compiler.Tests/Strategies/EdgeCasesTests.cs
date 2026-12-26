using Xunit;

namespace eQuantic.UI.Compiler.Tests.Strategies;

public class EdgeCasesTests : StrategyTestBase
{
    [Fact]
    public void BaseExpression_ConvertsToSuper()
    {
        var code = "base.Method()";
        var js = Convert(code);
        Assert.StartsWith("super.method()", js);
    }

    [Fact]
    public void CheckedStatement_UnwrapsBlock()
    {
        var code = "checked { var x = 1; }";
        var js = Convert(code);
        Assert.DoesNotContain("checked", js);
        Assert.Contains("let x = 1;", js);
    }

    [Fact]
    public void TypeofExpression_ConvertsToStringName()
    {
        var code = "typeof(string)";
        var js = Convert(code);
        Assert.StartsWith("'string'", js);
    }

    [Fact]
    public void ElementAccess_OfMoreThanOneKey_AsksTheClassThatHoldsThem()
    {
        // With no model to ask, more than one key is a rectangular array's element or an indexer's, which one
        // name reads (#2651).
        var code = "arr[1, 2]";
        var js = Convert(code);
        Assert.StartsWith("arr.item(1, 2)", js);
    }
}
