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
        var result = TestHelper.ConvertExpression("items.Cast<object>().OfType<int>()");
        result.Should().Be("$eq.query.where(this.items, ($x) => Number.isInteger($x))");
    }

    /// <summary>OfType asks what <c>is bool</c> asks, when its query is walked.</summary>
    [Fact]
    public void OfType_WithPrimitiveBool_WalksWithATypeofTest()
    {
        var result = TestHelper.ConvertExpression("items.Cast<object>().OfType<bool>()");
        result.Should().Be("$eq.query.where(this.items, ($x) => typeof $x === 'boolean')");
    }

    /// <summary>OfType asks what <c>is Order</c> asks, when its query is walked.</summary>
    [Fact]
    public void OfType_WithReferenceType_WalksWithAnInstanceofTest()
    {
        var result = TestHelper.ConvertExpression("list.Cast<object>().OfType<Order>()");
        result.Should().Be("$eq.query.where(this.list, ($x) => $x instanceof Order)");
    }

    [Fact]
    public void OfType_WithChaining_MapsCorrectly()
    {
        var result = TestHelper.ConvertExpression("list.Cast<object>().OfType<Order>().Select(x => x.Id)");
        result.Should().Contain("($x) => $x instanceof Order)");
        result.Should().Contain("$eq.query.select(");
    }

    /// <summary>A sequence that says nothing of its elements may hold members as they are, as a list does, or in their
    /// boxes, as an <c>object[]</c> does, and only the box says its type (#2626).</summary>
    [Theory]
    [InlineData("((System.Collections.IEnumerable)items).OfType<Size>()")]
    [InlineData("((Array)null).OfType<float>()")]
    [InlineData("((Array)null).OfType<Guid>()")]
    public void OfType_OfAMemberOrAFloat_OverASequenceWithNoElementType_IsABuildError(string call) =>
        TestHelper.DiagnosticsFor(call).Should().Contain(d => d.Code == "EQ1004" && d.Message.Contains("no element type"));

    /// <summary>A type the browser has nothing to tell from another, asked of elements that may be anything, kept every
    /// one of them (#2626).</summary>
    [Theory]
    [InlineData("new object[] { 1, new Uri(\"/a\", UriKind.Relative) }.OfType<Uri>()", "System.Uri")]
    [InlineData("new object[] { 1, 2 }.OfType<Enum>()", "System.Enum")]
    [InlineData("((System.Collections.IEnumerable)items).OfType<Action>()", "System.Action")]
    public void OfType_OfATypeNothingCanAskFor_IsABuildError(string call, string type) =>
        TestHelper.DiagnosticsFor(call).Should().Contain(d => d.Code == "EQ2004" && d.Message.Contains($"A type test of '{type}'"));

    /// <summary>An <c>IEnumerable&lt;int&gt;</c> may be an array, whose elements .NET reads as uints and as members of an
    /// enum over int, or a list, whose elements it does not, and a list of int arrays holds arrays of uints (#2626).</summary>
    [Theory]
    [InlineData("((IEnumerable<int>)numbers).OfType<uint>()", "may be an array")]
    [InlineData("((IReadOnlyList<int>)numbers).OfType<DayOfWeek>()", "may be an array")]
    [InlineData("((IEnumerable<DayOfWeek>)null).OfType<int>()", "may be an array")]
    [InlineData("new List<int[]>().OfType<uint[]>()", "OfType<uint[]>")]
    [InlineData("new List<int[]>().OfType<IEnumerable<uint>>()", "held as int[]")]
    [InlineData("new List<int[]>().OfType<IReadOnlyList<DayOfWeek>>()", "held as int[]")]
    [InlineData("new List<IEnumerable<int>>().OfType<uint[]>()", "held as System.Collections.Generic.IEnumerable<int>")]
    [InlineData("new List<IList<int>>().OfType<ICollection<uint>>()", "held as System.Collections.Generic.IList<int>")]
    [InlineData("new List<int[][]>().OfType<uint[][]>()", "held as int[][]")]
    [InlineData("new List<int[][]>().OfType<IEnumerable<IEnumerable<uint>>>()", "held as int[][]")]
    public void OfType_WhereOnlyAnArrayHoldsThem_IsABuildError(string call, string said) =>
        TestHelper.DiagnosticsFor(call).Should().Contain(d => d.Code == "EQ1004" && d.Message.Contains(said));

    /// <summary>The element's own type answers where C# has no conversion to the type asked for.</summary>
    [Theory]
    [InlineData("items.OfType<int>()")]
    [InlineData("items.OfType<char>()")]
    [InlineData("numbers.OfType<double>()")]
    [InlineData("new List<int[]>().OfType<long[]>()")]
    [InlineData("new List<int[]>().OfType<List<uint>>()")]
    [InlineData("new List<char[]>().OfType<IEnumerable<ushort>>()")]
    public void OfType_OfAnUnrelatedType_KeepsNothing(string call) =>
        TestHelper.ConvertExpression(call).Should().EndWith("($x) => false)");

    /// <summary>A sequence of two types says neither, whichever it names first: a match's groups are one of groups and of
    /// pairs of a name and a group, and a reference assembly, which a build reads, names the pairs first (#1131).</summary>
    [Theory]
    [InlineData("IEnumerable<KeyValuePair<string, Uri>>, IEnumerable<Uri>")]
    [InlineData("IEnumerable<Uri>, IEnumerable<KeyValuePair<string, Uri>>")]
    public void OfType_OverASequenceOfTwoTypes_AsksTheElement(string sequences)
    {
        var module = TestHelper.ConvertClass($$"""
            public interface IBoth : {{sequences}};
            public static int Kept(IBoth both) => both.OfType<string>().Count();
            """);
        module.Should().Contain("typeof $x === 'string'").And.NotContain("($x: any) => false").And.NotContain("($x) => false");
    }

    /// <summary>...and any other type is asked of the element itself, and <c>Enum.GetValues(typeof(Size))</c> holds boxes,
    /// which say their type.</summary>
    [Theory]
    [InlineData("((System.Collections.IEnumerable)items).OfType<string>()")]
    [InlineData("Enum.GetValues(typeof(Size)).OfType<Size>()")]
    [InlineData("Enum.GetValues(typeof(Size)).Cast<int>()")]
    [InlineData("new List<Guid>().OfType<Guid>()")]
    [InlineData("new object[] { 1, Guid.NewGuid() }.OfType<Guid>()")]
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
        var result = TestHelper.ConvertExpression("items.Cast<object>().OfType<bool>().Count()");
        result.Should().Contain("($x) => typeof $x === 'boolean')");
        result.Should().StartWith("$eq.query.count(");
    }
}
