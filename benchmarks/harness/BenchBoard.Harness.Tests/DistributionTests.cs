using BenchBoard.Harness.Reporting;

namespace BenchBoard.Harness.Tests;

public sealed class DistributionTests
{
    [Fact]
    public void TheMedianOfAnOddCountIsTheMiddleValue()
    {
        Assert.Equal(3, new Distribution([5, 1, 3, 2, 4]).Median);
    }

    [Fact]
    public void TheMedianOfAnEvenCountIsTheMeanOfTheTwoInTheMiddle()
    {
        Assert.Equal(2.5, new Distribution([4, 1, 3, 2]).Median);
    }

    [Fact]
    public void TheP95IsTheNearestRank()
    {
        var values = Enumerable.Range(1, 100).Select(value => (double)value);

        Assert.Equal(95, new Distribution(values).P95);
        Assert.Equal(7, new Distribution([7]).P95);
    }

    [Fact]
    public void NothingHasNoMedianAndNoP95()
    {
        Assert.Null(new Distribution([]).Median);
        Assert.Null(new Distribution([]).P95);
    }
}
