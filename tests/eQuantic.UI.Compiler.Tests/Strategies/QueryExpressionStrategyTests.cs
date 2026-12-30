using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests.Strategies;

/// <summary>
/// Query syntax in the HEURISTIC world (no semantic model): no clause binds, so the lowering
/// derives every operator from the clause SHAPE — and the operator strategies then claim by name,
/// as the two-regime rule allows them to here. The authoritative twin of these lives in
/// <c>CodeGen.QuerySyntaxTests</c>.
/// </summary>
public class QueryExpressionStrategyTests : StrategyTestBase
{
    [Fact]
    public void WhereSelect_LowersByShape()
    {
        var js = Convert("from n in numbers where n > 1 select n * 2");

        js.Should().Contain("$eq.query.where(");
        js.Should().Contain("$eq.query.select(");
        js.Should().NotContainAny(new[] { "Where", "Select" });
    }

    [Fact]
    public void IdentitySelect_AfterAClause_IsElided()
    {
        var js = Convert("from n in numbers where n > 1 select n");

        js.Should().Contain("$eq.query.where(");
        js.Should().NotContain("$eq.query.select(");
    }

    [Fact]
    public void DegenerateQuery_StillProjectsAFreshSequence()
    {
        Convert("from n in numbers select n").Should().Contain("$eq.query.select(numbers, (n) => n)");
    }

    [Fact]
    public void OrderBy_Directions_ComeFromTheKeywords()
    {
        var js = Convert("from s in words orderby s.Length descending, s select s");

        js.Should().Contain("$eq.query.thenBy($eq.query.orderBy(words, (s) => s.length, $eq.collections.order('value', 'comparable'), true), "
            + "(s) => s, $eq.collections.order('value', 'comparable'))", "the second key refines the first, each in its own direction");
        js.Should().NotContainAny(new[] { "OrderBy", "ThenBy" });
    }
}
