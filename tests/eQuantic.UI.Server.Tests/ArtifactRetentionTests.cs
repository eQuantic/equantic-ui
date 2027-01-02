namespace eQuantic.UI.Server.Tests;

/// <summary>
/// An artifact a workflow uploads says how long it is kept. One that says nothing is kept for GitHub's 90 days: the
/// packages one job hands to the next in the same run, 230 MB a run, were most of the 739 GB the repository held in
/// January 2027.
/// </summary>
public class ArtifactRetentionTests
{
    [Fact]
    public void EveryUploadOfAWorkflow_SaysHowLongItsArtifactIsKept()
    {
        var github = Path.Combine(Repository.Root(), ".github");
        var uploads = new[] { "workflows", "actions" }
            .SelectMany(folder => Directory.EnumerateFiles(Path.Combine(github, folder), "*.y*ml", SearchOption.AllDirectories))
            .SelectMany(file => Uploads(File.ReadAllLines(file))
                .Select(upload => (Where: $"{Path.GetRelativePath(github, file)}:{upload.Line}", upload.Step)))
            .ToList();

        uploads.Should().HaveCountGreaterThan(5, "the workflows upload packages, pictures and logs, and a guard that "
            + "finds none checks nothing");
        uploads.Where(upload => !upload.Step.Any(line => line.TrimStart().StartsWith("retention-days:", StringComparison.Ordinal)))
            .Select(upload => upload.Where)
            .Should().BeEmpty("an upload with no `retention-days` is kept for 90 days. Give it the days something reads "
                + "it: 3 for what one job hands to another");
    }

    /// <summary>Each step that uploads, from its <c>uses</c> to where the next step or job begins, and its line.</summary>
    private static IEnumerable<(int Line, string[] Step)> Uploads(string[] workflow)
    {
        for (var i = 0; i < workflow.Length; i++)
        {
            var text = workflow[i].TrimStart();
            if (!text.TrimStart('-', ' ').StartsWith("uses: actions/upload-artifact@", StringComparison.Ordinal)) continue;
            // The column the step's keys stand at: what stands left of it belongs to another step.
            var column = workflow[i].IndexOf("uses:", StringComparison.Ordinal);
            yield return (i + 1, workflow.Skip(i + 1)
                .TakeWhile(line => line.Trim().Length == 0 || line.Length - line.TrimStart().Length >= column)
                .ToArray());
        }
    }
}
