using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests.Strategies;

/// <summary>
/// A Guid goes in its box where its type is asked, held as an object or written in a format of its own (#3339, #3382), and nowhere
/// else: a page that does neither is written as it was.
/// </summary>
public class GuidBoxTests
{
    private const string Box = "$eq.box(";

    [Theory]
    [InlineData("Guid.Empty.ToString(\"N\")")]
    [InlineData("Guid.Empty.ToString(\"B\", null)")]
    [InlineData("$\"{Guid.Empty:N}\"")]
    [InlineData("$\"{Guid.Empty,40:X}\"")]
    [InlineData("string.Format(\"{0:N}\", Guid.Empty)")]
    [InlineData("(object)Guid.Empty")]
    [InlineData("(IComparable)Guid.Empty")]
    [InlineData("Guid.Empty.Equals((object)Guid.NewGuid())")]
    public void WhereItsTypeIsAsked_ItIsInItsBox(string expression) =>
        TestHelper.ConvertExpression(expression).Should().Contain(Box).And.Contain("'System.Guid'");

    [Theory]
    [InlineData("Guid.Empty.ToString()")]
    [InlineData("$\"{Guid.Empty}\"")]
    [InlineData("$\"{Guid.Empty,40}\"")]
    [InlineData("\"a\" + Guid.Empty")]
    [InlineData("string.Format(\"{0}\", Guid.Empty)")]
    [InlineData("string.Concat(Guid.Empty, 1)")]
    [InlineData("string.Join(\",\", Guid.Empty, 1)")]
    [InlineData("Guid.Empty == Guid.NewGuid()")]
    [InlineData("Guid.Empty.Equals(Guid.NewGuid())")]
    [InlineData("Guid.Empty.CompareTo(Guid.NewGuid())")]
    [InlineData("new List<Guid> { Guid.Empty }.Contains(Guid.Empty)")]
    public void AnywhereElse_ItIsItsText(string expression) =>
        TestHelper.ConvertExpression(expression).Should().NotContain(Box);

    /// <summary>A Guid compared with an object was refused, since nothing said the object was one.</summary>
    [Fact]
    public void ComparedWithAnObject_ItBuilds() =>
        TestHelper.DiagnosticsFor("Guid.Empty.CompareTo((object)Guid.NewGuid())").Should().BeEmpty();
}
