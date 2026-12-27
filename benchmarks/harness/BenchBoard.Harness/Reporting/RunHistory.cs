using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Reporting;

/// <summary>The published runs of a folder of results, which a report lists. A quick run is never one of them.</summary>
public sealed class RunHistory(string resultsFolder)
{
    public IReadOnlyList<RunIndexEntry> Read()
    {
        if (!Directory.Exists(resultsFolder)) return [];
        var json = new Json();
        return Directory.GetDirectories(resultsFolder)
            .Where(folder => File.Exists(new RunFolder(folder).RunFile))
            .Select(folder => (Folder: folder, Run: json.Read<RunMetadata>(new RunFolder(folder).RunFile)))
            .Where(entry => !entry.Run.Quick)
            .Select(entry => new RunIndexEntry(entry.Run.RunId, entry.Run.StartedAt, entry.Run.Commit, entry.Run.ReleaseTag,
                $"results/{Path.GetFileName(entry.Folder)}"))
            .ToArray();
    }

    /// <summary>The table of a report's history, the latest first, or a row of placeholders before any run.</summary>
    public static string Table(IReadOnlyList<RunIndexEntry> entries)
    {
        var table = new MarkdownTable("Run", "Date", "Commit", "Release", "Raw data");
        if (entries.Count == 0)
        {
            table.Row(Placeholder.Token, Placeholder.Token, Placeholder.Token, Placeholder.Token, Placeholder.Token);
        }

        foreach (var entry in entries.OrderByDescending(entry => entry.StartedAt))
        {
            table.Row(entry.RunId, entry.StartedAt.ToString("yyyy-MM-dd"), entry.Commit, entry.ReleaseTag ?? "not a release tag", $"[`{entry.Folder}`]({entry.Folder}/)");
        }

        return table.ToString();
    }
}
