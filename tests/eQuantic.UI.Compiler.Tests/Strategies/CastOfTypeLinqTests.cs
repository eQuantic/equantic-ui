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

    /// <summary>A list of strings says its elements are strings, so what is left to ask is whether one is there.</summary>
    [Fact]
    public void OfType_WithTheListsOwnType_AsksWhetherTheElementIsThere()
    {
        var result = TestHelper.ConvertExpression("items.OfType<string>()");
        result.Should().Be("$eq.query.where(this.items, ($x) => $x != null)");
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

    /// <summary>A sequence that says nothing of its elements may hold members as they are, as a list does, or in their
    /// boxes, as an <c>object[]</c> does, and only the box says its type (#2626).</summary>
    [Theory]
    [InlineData("((System.Collections.IEnumerable)items).OfType<Size>()")]
    [InlineData("((Array)null).OfType<float>()")]
    public void OfType_OfAMemberOrAFloat_OverASequenceWithNoElementType_IsABuildError(string call) =>
        TestHelper.DiagnosticsFor(call).Should().Contain(d => d.Code == "EQ1004" && d.Message.Contains("no element type"));

    /// <summary>A type the browser has nothing to tell from another, asked of elements that may be anything, kept every
    /// one of them (#2626).</summary>
    [Theory]
    [InlineData("new object[] { 1, Guid.NewGuid() }.OfType<Guid>()", "Guid")]
    [InlineData("new object[] { 1, 2 }.OfType<Enum>()", "Enum")]
    [InlineData("((System.Collections.IEnumerable)items).OfType<Action>()", "Action")]
    public void OfType_OfATypeNothingCanAskFor_IsABuildError(string call, string type) =>
        TestHelper.DiagnosticsFor(call).Should().Contain(d => d.Code == "EQ1004" && d.Message.Contains($"OfType<{type}>"));

    /// <summary>...and any other type is asked of the element itself, and <c>Enum.GetValues(typeof(Size))</c> holds boxes,
    /// which say their type.</summary>
    [Theory]
    [InlineData("((System.Collections.IEnumerable)items).OfType<string>()")]
    [InlineData("Enum.GetValues(typeof(Size)).OfType<Size>()")]
    [InlineData("Enum.GetValues(typeof(Size)).Cast<int>()")]
    [InlineData("new List<Guid>().OfType<Guid>()")]
    [InlineData("((System.Collections.IEnumerable)items).OfType<object>()")]
    public void OfType_WhereTheElementCanBeAsked_Builds(string call) =>
        TestHelper.DiagnosticsFor(call).Should().BeEmpty();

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
        var result = TestHelper.ConvertExpression("items.OfType<bool>().Count()");
        result.Should().Contain("($x) => typeof $x === 'boolean')");
        result.Should().Contain(".length");
    }
}
