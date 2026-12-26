using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>What a step keeps of the ranges it reads (#2212): the numbers <c>RANK.EQ</c>, <c>LARGE</c> and <c>SMALL</c>
/// rank, sorted only when a sort pays, and the ranges themselves.</summary>
public class FormulaRankingTests
{
    private static FormulaRanking Ranking(params double[] numbers) =>
        FormulaRanking.Of(numbers.Select(SheetValue.FromNumber));

    /// <summary>A running rank (<c>RANK.EQ(A9,A$1:A9)</c>) has a range of its own in each formula and asks it once, so a
    /// sort there is paid by every formula: 2 000 of them took ten times as long.</summary>
    [Fact]
    public void TheNumbers_AreSorted_OnlyAfterAsManyRanksAsASortIsWorth()
    {
        var ranking = Ranking(3, 9, 9, -1, 0, 7, 2, 5);

        for (var asked = 0; asked < 3; asked++)
        {
            ranking.RankOf(7, ascending: false).Should().Be(3);
            ranking.IsSorted.Should().BeFalse("eight numbers are halved three times, which is what a sort reads of each");
        }
        ranking.RankOf(7, ascending: false).Should().Be(3);
        ranking.IsSorted.Should().BeTrue();
        ranking.RankOf(7, ascending: false).Should().Be(3);
        ranking.Numbers.Should().Equal(-1, 0, 2, 3, 5, 7, 9, 9);
    }

    [Theory]
    [InlineData(9, 1, 7)]
    [InlineData(7, 3, 6)]
    [InlineData(-0.0, 7, 2)]
    [InlineData(-1, 8, 1)]
    [InlineData(4, 0, 0)]
    [InlineData(10, 0, 0)]
    [InlineData(-2, 0, 0)]
    public void ARank_IsTheSame_WalkedAndSorted(double number, int fromTheLargest, int fromTheSmallest)
    {
        var walked = Ranking(3, 9, 9, -1, 0, 7, 2, 5);
        var sorted = Ranking(3, 9, 9, -1, 0, 7, 2, 5);
        sorted.Numbers.Should().BeInAscendingOrder();

        foreach (var ranking in new[] { walked, sorted })
        {
            ranking.RankOf(number, ascending: false).Should().Be(fromTheLargest);
            ranking.RankOf(number, ascending: true).Should().Be(fromTheSmallest);
        }
        walked.IsSorted.Should().BeFalse();
    }

    [Fact]
    public void ARankAmongNoNumber_OrOne_IsAnswered()
    {
        Ranking().RankOf(1, ascending: false).Should().Be(0);
        Ranking(1).RankOf(1, ascending: false).Should().Be(1);
        Ranking(1).RankOf(2, ascending: true).Should().Be(0);
    }

    /// <summary>One formula asks one range for each of its places, so the range it reads is kept while it asks, however much
    /// the step holds already: without it, twenty ranks among a million cells gathered them twenty times.</summary>
    [Fact]
    public void PastAMillionCells_TheLastRangeRead_IsStillKept()
    {
        var cache = new FormulaRangeCache();
        var first = Cells(0);
        var second = Cells(1);
        var third = Cells(2);

        cache.Keep(first);
        cache.Keep(second);
        cache.Find(Column(0)).Should().BeSameAs(first);
        cache.Find(Column(1)).Should().BeSameAs(second);

        cache.Keep(third);
        cache.Find(Column(0)).Should().BeSameAs(first);
        cache.Find(Column(1)).Should().BeNull("one range is kept past the limit, not every one");
        cache.Find(Column(2)).Should().BeSameAs(third);
    }

    private static SheetRange Column(int col) => new(new CellRef(0, col), new CellRef(599_999, col));

    private static FormulaCells Cells(int col) =>
        new(Column(col), Enumerable.Repeat(new FormulaHeld(0, 0, SheetValue.FromNumber(1)), 600_000).ToList());
}
