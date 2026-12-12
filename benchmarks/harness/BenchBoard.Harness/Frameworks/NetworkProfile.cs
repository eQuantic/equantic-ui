namespace BenchBoard.Harness.Frameworks;

/// <summary>A network and a CPU to emulate through the Chrome DevTools Protocol.</summary>
/// <param name="Name">The name the results carry.</param>
/// <param name="LatencyMs">The round trip added to every request.</param>
/// <param name="DownKbps">The download bandwidth in kilobits per second, 0 for no limit.</param>
/// <param name="UpKbps">The upload bandwidth in kilobits per second, 0 for no limit.</param>
/// <param name="CpuSlowdown">How many times slower the CPU runs, 1 for no throttle.</param>
public sealed record NetworkProfile(string Name, int LatencyMs, int DownKbps, int UpKbps, int CpuSlowdown)
{
    /// <summary>The profile in words, from its own fields: <c>1.6 Mbps down, 750 Kbps up, 150 ms RTT and a 4x slower CPU</c>.</summary>
    public string Description =>
        string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"{DownKbps / 1000.0:0.#} Mbps down, {UpKbps} Kbps up, {LatencyMs} ms RTT and a {CpuSlowdown}x slower CPU");

    /// <summary>The main profile of the report: a weak 4G, 1.6 Mbps down, 750 Kbps up, 150 ms RTT, a 4x slower CPU.</summary>
    public static NetworkProfile Weak4G { get; } = new("weak-4g", 150, 1600, 750, 4);

    /// <summary>No emulation at all: the machine's own network and CPU.</summary>
    public static NetworkProfile Unthrottled { get; } = new("unthrottled", 0, 0, 0, 1);
}
