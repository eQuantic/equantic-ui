using System.Text.Json;
using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Cli;

/// <summary>The context that is not a timing: the published artifact's size, the app's own lines of code and its clean build.</summary>
public sealed class AppFactsCollector(string repository, string artifacts, IReadOnlyDictionary<string, double> buildSeconds)
{
    private readonly ToolProbe _tools = new(repository);

    public AppFacts Collect(Framework framework)
    {
        var published = Path.Combine(artifacts, framework.Id);
        var size = Directory.Exists(published)
            ? new DirectoryInfo(published).EnumerateFiles("*", SearchOption.AllDirectories).Sum(file => file.Length)
            : 0;
        return new AppFacts(framework.Id, size, CodeLines(framework), buildSeconds.TryGetValue(framework.Id, out var seconds) ? seconds : null);
    }

    /// <summary>
    /// BenchBoard's own source, the same set for every framework (<see cref="Framework.Source"/>), counted by cloc: not
    /// what the build generates, not the template's scaffolding and not the data every app shares.
    /// </summary>
    private int? CodeLines(Framework framework)
    {
        var apps = Path.Combine(repository, "benchmarks", "apps");
        var json = _tools.Output("cloc", ["--json", "--quiet", .. framework.Source.Select(file => Path.Combine(apps, file))]);
        if (json is null) return null;
        using var document = JsonDocument.Parse(json);
        return document.RootElement.TryGetProperty("SUM", out var sum) ? sum.GetProperty("code").GetInt32() : 0;
    }
}
