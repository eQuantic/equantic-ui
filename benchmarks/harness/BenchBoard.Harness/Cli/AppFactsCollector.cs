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

    /// <summary>The app's own source, counted by cloc: not what the build generates and not the data every app shares.</summary>
    private int? CodeLines(Framework framework)
    {
        var folder = Path.Combine(repository, "benchmarks", "apps", framework.Project.Split('/')[0]);
        var json = _tools.Output("cloc", "--json", "--quiet", "--exclude-dir=bin,obj,_equantic,node_modules,.artifacts",
            "--exclude-ext=json,xml,resx", folder);
        if (json is null) return null;
        using var document = JsonDocument.Parse(json);
        return document.RootElement.TryGetProperty("SUM", out var sum) ? sum.GetProperty("code").GetInt32() : 0;
    }
}
