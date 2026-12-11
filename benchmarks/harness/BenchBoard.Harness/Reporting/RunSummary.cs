using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Reporting;

/// <summary>
/// What a run's raw rounds say, asked one figure at a time. The first round of a run is the warm-up and a
/// round or a load that failed has no numbers, so neither is counted; both are counted as failures, which
/// the report states. The summary of no run at all is <see cref="Empty"/>, whose every figure is missing.
/// </summary>
public sealed class RunSummary
{
    public static RunSummary Empty { get; } = new(null);

    private readonly RunData? _data;

    public RunSummary(RunData? data) => _data = data;

    public bool IsEmpty => _data is null;

    public RunMetadata? Metadata => _data?.Metadata;

    public EnvironmentInfo? Environment => _data?.Environment;

    public ParityResult? Parity => _data?.Parity;

    private IEnumerable<RoundResult> Counted(string framework) =>
        _data?.Rounds.Where(round => round.Framework == framework && !round.WarmUp && round.Error is null) ?? [];

    private IEnumerable<LoadResult> Loads(string framework, string route, string cache) =>
        Counted(framework).SelectMany(round => round.Loads)
            .Where(load => load.Route == route && load.Cache == cache && load.Profile == NetworkProfile.Weak4G.Name && load.Error is null);

    /// <summary>How many of the counted rounds' loads of a route failed, and how many there were.</summary>
    public (int Failed, int Total) LoadCounts(string framework, string route, string cache)
    {
        var loads = Counted(framework).SelectMany(round => round.Loads)
            .Where(load => load.Route == route && load.Cache == cache && load.Profile == NetworkProfile.Weak4G.Name).ToArray();
        return (loads.Count(load => load.Error is not null), loads.Length);
    }

    public Distribution Bytes(string framework, string route, string cache) =>
        new(Loads(framework, route, cache).Select(load => (double)load.Bytes));

    public Distribution FirstClick(string framework, string route, string cache) =>
        new(Loads(framework, route, cache).Where(load => load.FirstClickMs is not null).Select(load => load.FirstClickMs!.Value));

    public Distribution Fcp(string framework, string route) =>
        new(Loads(framework, route, "cold").Where(load => load.FcpMs is not null).Select(load => load.FcpMs!.Value));

    public Distribution Lcp(string framework, string route) =>
        new(Loads(framework, route, "cold").Where(load => load.LcpMs is not null).Select(load => load.LcpMs!.Value));

    /// <summary>How the responses of a cold load were encoded, as the first counted load saw them: <c>br 9, gzip 2, none 14</c>.</summary>
    public string? EncodingMix(string framework, string route)
    {
        var load = Loads(framework, route, "cold").FirstOrDefault();
        if (load is null) return null;
        var groups = load.Requests.GroupBy(request => request.ContentEncoding ?? "none").OrderBy(group => group.Key);
        return string.Join(", ", groups.Select(group => $"{group.Key} {group.Count()}"));
    }

    /// <summary>The protocol every counted response came over, which a run requires to be HTTP/2.</summary>
    public string? Protocols(string framework)
    {
        var protocols = Counted(framework).SelectMany(round => round.Loads).SelectMany(load => load.Requests)
            .Select(request => request.Protocol ?? "unknown").Distinct().Order().ToArray();
        return protocols.Length == 0 ? null : string.Join(", ", protocols);
    }

    public Distribution Latency(string framework, string gesture, string profile) =>
        new(Counted(framework).SelectMany(round => round.Interactions)
            .Where(interaction => interaction.Gesture == gesture && interaction.Profile == profile)
            .SelectMany(interaction => interaction.SamplesMs));

    public Distribution Heap(string framework, string label) =>
        new(Counted(framework).SelectMany(round => round.Heaps).Where(heap => heap.Label == label && heap.Error is null).Select(heap => (double)heap.UsedBytes));

    public IReadOnlyList<string> HeapLabels(string framework) =>
        _data?.Rounds.Where(round => round.Framework == framework).SelectMany(round => round.Heaps).Select(heap => heap.Label).Distinct().ToArray() ?? [];

    /// <summary>The server's memory per session at a count of sessions: what it grew by, divided by the sessions.</summary>
    public Distribution SessionBytes(string framework, int sessions) =>
        new(Counted(framework).SelectMany(round => round.Sessions)
            .Where(session => session.Sessions == sessions && session.Error is null)
            .Select(session => (double)(session.Bytes - session.BaselineBytes) / session.Sessions));

    public IReadOnlyList<int> SessionCounts =>
        _data?.Rounds.SelectMany(round => round.Sessions).Select(session => session.Sessions).Distinct().Order().ToArray() ?? [];

    public bool? OfflineWorks(string framework)
    {
        var results = Counted(framework).Select(round => round.Offline).Where(offline => offline is { Error: null }).ToArray();
        return results.Length == 0 ? null : results.Count(offline => offline!.GestureWorks) * 2 > results.Length;
    }

    public AppFacts? Facts(string framework) => _data?.Facts.FirstOrDefault(facts => facts.Framework == framework);

    public int CountedRounds(string framework) => Counted(framework).Count();

    public int FailedRounds(string framework) =>
        _data?.Rounds.Count(round => round.Framework == framework && !round.WarmUp && round.Error is not null) ?? 0;

    public int FailedLoads(string framework) =>
        Counted(framework).SelectMany(round => round.Loads).Count(load => load.Error is not null);

    public string? Screenshot(string framework, string route)
    {
        var name = $"{framework}-{Route.All.Single(candidate => candidate.Path == route).Name}.png";
        return _data?.Screenshots.Contains(name) == true ? $"screenshots/{name}" : null;
    }
}
