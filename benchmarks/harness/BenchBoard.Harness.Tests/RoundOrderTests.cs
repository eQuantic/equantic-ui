using BenchBoard.Harness.Cli;
using BenchBoard.Harness.Frameworks;

namespace BenchBoard.Harness.Tests;

public sealed class RoundOrderTests
{
    private readonly IReadOnlyList<Framework> _frameworks = new FrameworkCatalog().All;

    [Fact]
    public void EveryRoundRunsEveryFrameworkOnce()
    {
        var order = new RoundOrder(20260101);

        for (var round = 1; round <= 20; round++)
        {
            Assert.Equal(_frameworks.Select(framework => framework.Id).Order(), order.For(round, _frameworks).Select(framework => framework.Id).Order());
        }
    }

    [Fact]
    public void TheOrderIsShuffledFromOneRoundToTheNext()
    {
        var order = new RoundOrder(20260101);

        var orders = Enumerable.Range(1, 20).Select(round => string.Join(",", order.For(round, _frameworks).Select(framework => framework.Id))).Distinct().ToArray();

        // Three frameworks have six orders; twenty rounds that all ran in one of them would be no shuffle at all.
        Assert.True(orders.Length >= 4, $"only {orders.Length} different orders in 20 rounds");
        Assert.All(_frameworks, framework => Assert.Contains(Enumerable.Range(1, 20), round => order.For(round, _frameworks)[0] == framework));
    }

    [Fact]
    public void ARunsOrdersCanBeReplayedFromItsSeed()
    {
        var first = new RoundOrder(7).For(5, _frameworks).Select(framework => framework.Id);
        var again = new RoundOrder(7).For(5, _frameworks).Select(framework => framework.Id);

        Assert.Equal(first, again);
    }
}
