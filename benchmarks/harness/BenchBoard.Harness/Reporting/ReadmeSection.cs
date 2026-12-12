namespace BenchBoard.Harness.Reporting;

/// <summary>Replaces what lies between the benchmark markers of a README, and nothing outside them.</summary>
public sealed class ReadmeSection
{
    public string Apply(string readme, string content)
    {
        var open = readme.IndexOf(ReadmeSummary.Open, StringComparison.Ordinal);
        var close = readme.IndexOf(ReadmeSummary.Close, StringComparison.Ordinal);
        if (open < 0 || close < open)
        {
            throw new InvalidOperationException($"The README has no {ReadmeSummary.Open} ... {ReadmeSummary.Close} pair to fill.");
        }

        var start = open + ReadmeSummary.Open.Length;
        return readme[..start] + "\n" + content.TrimEnd() + "\n" + readme[close..];
    }
}
