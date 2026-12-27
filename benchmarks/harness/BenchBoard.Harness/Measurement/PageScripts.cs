using System.Reflection;
using System.Text.Json;
using BenchBoard.Harness.Frameworks;

namespace BenchBoard.Harness.Measurement;

/// <summary>The two scripts that run inside the page, read from the harness's own resources.</summary>
public sealed class PageScripts
{
    private readonly string _probe = Read("probe.js");

    /// <summary>Reads the app's DOM by id, as lines.</summary>
    public string Snapshot { get; } = Read("snapshot.js");

    /// <summary>The gestures whose latency is measured, installed once a page exists.</summary>
    public string Gestures { get; } = Read("gestures.js");

    /// <summary>What a page of BenchBoard is opened with: its gestures, and the probe of the route's first working click.</summary>
    /// <param name="intervalMs">How often the probe clicks. The parity check slows it so that a slow answer never gets a second click, which would change the state it then compares.</param>
    public IReadOnlyList<string> For(Route route, int intervalMs = 25) => [Gestures, Probe(route, intervalMs)];

    /// <summary>The probe for a route: clicks its control until the click works, and reads FCP and LCP.</summary>
    private string Probe(Route route, int intervalMs)
    {
        var spec = JsonSerializer.Serialize(new { click = route.ClickSelector, read = route.ReadSelector, interval = intervalMs });
        return _probe.Replace("__SPEC__", spec);
    }

    /// <summary>A script of the harness, by its file's name.</summary>
    public static string Read(string name)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resource = assembly.GetManifestResourceNames().Single(candidate => candidate.EndsWith("." + name, StringComparison.Ordinal));
        using var reader = new StreamReader(assembly.GetManifestResourceStream(resource)!);
        return reader.ReadToEnd();
    }
}
