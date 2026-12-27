using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Cli;

/// <summary>
/// The rounds of a run: every app once in each, in an order shuffled for it, and what each gave written as soon as it ends.
/// The run's file says the orders so far, so a run that stopped halfway is still read.
/// </summary>
public sealed class RoundLoop(RunFolder folder, RunMetadata metadata)
{
    private readonly RoundOrder _order = new(metadata.Seed);

    /// <param name="measure">Measures one app in one round, by the round's number, the app's position in it and the app.</param>
    public async Task RunAsync<TApp, TResult>(IReadOnlyList<TApp> apps, Func<int, int, TApp, Task<TResult>> measure) where TApp : ServedApp
    {
        var orders = new Dictionary<string, IReadOnlyList<string>>();
        for (var round = 1; round <= metadata.Rounds; round++)
        {
            var shuffled = _order.For(round, apps);
            orders[$"{round}"] = shuffled.Select(app => app.Id).ToArray();
            folder.WriteRun(metadata with { Orders = orders });
            for (var position = 0; position < shuffled.Count; position++)
            {
                var app = shuffled[position];
                Console.WriteLine($"Round {round}/{metadata.Rounds}: {app.Id} ({position + 1} of {shuffled.Count})");
                folder.WriteRound(round, app.Id, await measure(round, position + 1, app));
            }
        }

        folder.WriteRun(metadata with { FinishedAt = DateTimeOffset.UtcNow, Orders = orders });
    }
}
