using BenchBoard.Harness.Cli;
using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Measurement;

/// <summary>
/// One framework's part of one round: its loads of the three routes, cold and warm, under the main profile and,
/// in the detail rounds, the click latencies under two profiles, the heap, the per-session memory and the
/// offline check. What a measurement could not do is kept in its result as an error, never left out.
/// </summary>
public sealed class RoundRunner(
    BenchBrowser browser,
    PageScripts scripts,
    RunPlan plan,
    int proxyPort,
    string artifacts,
    string logs)
{
    private readonly GestureCatalog _gestures = new();

    public async Task<RoundResult> RunAsync(int round, int position, Framework framework)
    {
        var loads = new List<LoadResult>();
        var interactions = new List<InteractionResult>();
        var heaps = new List<HeapResult>();
        var sessions = new List<SessionResult>();
        OfflineResult? offline = null;
        string? error = null;
        try
        {
            var load = new LoadScenario(browser, scripts, proxyPort, NetworkProfile.Weak4G);
            foreach (var route in Route.All) loads.AddRange(await load.RunAsync(framework, route));

            if (plan.HasDetail(round))
            {
                var interaction = new InteractionScenario(browser, scripts, proxyPort, _gestures, plan.Repetitions);
                interactions.AddRange(await interaction.RunAsync(framework, NetworkProfile.Weak4G));
                interactions.AddRange(await interaction.RunAsync(framework, NetworkProfile.Unthrottled));
                heaps.AddRange(await new HeapScenario(browser, scripts, proxyPort, plan.NavigationCycles).RunAsync(framework));
                offline = await new OfflineScenario(browser, scripts, proxyPort).RunAsync(framework);
                sessions.AddRange(await new SessionScenario(browser, scripts, artifacts, logs, plan.Sessions).RunAsync(framework));
            }
        }
        catch (Exception failure)
        {
            error = failure.Message;
        }

        return new RoundResult(round, framework.Id, position, round == 1, error, loads, interactions, heaps, sessions, offline);
    }
}
