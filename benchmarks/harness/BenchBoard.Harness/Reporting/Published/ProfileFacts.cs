using BenchBoard.Harness.Frameworks;

namespace BenchBoard.Harness.Reporting.Published;

/// <summary>A network and CPU profile, by its name and in words, with the numbers the words come from.</summary>
public sealed record ProfileFacts(string Name, string Description, int LatencyMs, int DownKbps, int UpKbps, int CpuSlowdown)
{
    public static ProfileFacts Of(NetworkProfile profile) =>
        new(profile.Name, profile.Description, profile.LatencyMs, profile.DownKbps, profile.UpKbps, profile.CpuSlowdown);
}
