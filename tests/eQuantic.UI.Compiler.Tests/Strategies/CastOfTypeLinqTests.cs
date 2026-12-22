using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests.Strategies;

public class CastOfTypeLinqTests
{
    // ============ Cast<T> ============

    [Fact]
    public void Cast_PassthroughArray()
    {
        var result = TestHelper.ConvertExpression("items.Cast<string>()");
        // Cast is a type assertion, so it just passes through in JS
        result.Should().Be("this.items");
    }

    [Fact]
    public void Cast_WithChaining_MapsCorrectly()
    {
        var result = TestHelper.ConvertExpression("items.Cast<int>().Where(x => x > 0)");
        result.Should().Contain("this.items");
        result.Should().Contain("$eq.query.where(");
    }

    // ============ OfType<T> ============

    /// <summary>OfType asks what <c>is string</c> asks, when its query is walked (#685, #2626).</summary>
    [Fact]
    public void OfType_WithPrimitiveString_WalksWithATypeofTest()
    {
        var result = TestHelper.ConvertExpression("items.OfType<string>()");
        result.Should().Be("$eq.query.where(this.items, ($x) => typeof $x === 'string')");
    }

    /// <summary>OfType asks what <c>is int</c> asks, a whole number, when its query is walked.</summary>
    [Fact]
    public void OfType_WithPrimitiveNumber_WalksWithTheTestOfAnInt()
    {
        var result = TestHelper.ConvertExpression("items.OfType<int>()");
        result.Should().Be("$eq.query.where(this.items, ($x) => Number.isInteger($x))");
    }

    /// <summary>OfType asks what <c>is bool</c> asks, when its query is walked.</summary>
    [Fact]
    public void OfType_WithPrimitiveBool_WalksWithATypeofTest()
    {
        var result = TestHelper.ConvertExpression("items.OfType<bool>()");
        result.Should().Be("$eq.query.where(this.items, ($x) => typeof $x === 'boolean')");
    }

    /// <summary>OfType asks what <c>is Order</c> asks, when its query is walked.</summary>
    [Fact]
    public void OfType_WithReferenceType_WalksWithAnInstanceofTest()
    {
        var result = TestHelper.ConvertExpression("list.OfType<Order>()");
        result.Should().Be("$eq.query.where(this.list, ($x) => $x instanceof Order)");
    }

    [Fact]
    public void OfType_WithChaining_MapsCorrectly()
    {
        var result = TestHelper.ConvertExpression("list.OfType<Order>().Select(x => x.Id)");
        result.Should().Contain("($x) => $x instanceof Order)");
        result.Should().Contain("$eq.query.select(");
    }

    // ============ Real-World Scenarios ============

    [Fact]
    public void Cast_ThenOfType_MapsCorrectly()
    {
        // Cast followed by OfType
        var result = TestHelper.ConvertExpression("items.Cast<object>().OfType<string>()");
        result.Should().Contain("this.items");
        result.Should().Contain("($x) => typeof $x === 'string')");
    }

    [Fact]
    public void OfType_WithCount_MapsCorrectly()
    {
        var result = TestHelper.ConvertExpression("items.OfType<string>().Count()");
        result.Should().Contain("($x) => typeof $x === 'string')");
        result.Should().Contain(".length");
    }
}
