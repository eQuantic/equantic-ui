using BenchBoard.Harness.Frameworks;

namespace BenchBoard.Harness.Cli;

/// <summary>
/// The order the frameworks run in during a round, shuffled every round so that no framework always runs first
/// or last on a machine that warms and cools. Drawn from the run's seed and the round, so a run's orders can be
/// replayed, and recorded in the run's file.
/// </summary>
public sealed class RoundOrder(ulong seed)
{
    public IReadOnlyList<Framework> For(int round, IReadOnlyList<Framework> frameworks)
    {
        var random = new Random(unchecked((int)(seed % int.MaxValue)) + round * 7919);
        var order = frameworks.ToArray();
        for (var i = order.Length - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (order[i], order[j]) = (order[j], order[i]);
        }

        return order;
    }
}
