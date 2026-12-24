using System.Text.RegularExpressions;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// What a workflow's jobs may do with the token GitHub hands them. A job that states no <c>permissions</c> takes the
/// repository's default, which is set outside the tree, where no review reads it and a change to it reaches every such
/// job at once. Eight jobs of <c>ci.yml</c> stated none (#2855), and nothing said so when a job was added without them.
/// <para>
/// A workflow states them for all of its jobs, at its top, or each job states its own, an empty <c>{}</c> included.
/// </para>
/// </summary>
public partial class WorkflowPermissionsTests
{
    [Fact]
    public void EveryJobOfEveryWorkflow_StatesItsPermissions()
    {
        var workflows = Directory.GetFiles(Path.Combine(Repository.Root(), ".github", "workflows"), "*.y*ml");
        workflows.Should().NotBeEmpty("a guard that reads no workflow checks nothing");

        var silent = workflows.SelectMany(workflow =>
        {
            var lines = File.ReadAllLines(workflow);
            Jobs(lines).Should().NotBeEmpty($"{Path.GetFileName(workflow)} has jobs, and a guard that finds none checks nothing");
            return Silent(lines).Select(job => $"{Path.GetFileName(workflow)}: {job}");
        });

        string.Join(", ", silent).Should().BeEmpty("a job says what its token may do, so a reader and a review see it: `permissions: contents: read` "
            + "for one that checks the tree out, `permissions: {}` for one that does not");
    }

    [Theory]
    [InlineData("jobs:\n  a:\n    steps: []\n  b:\n    permissions:\n      contents: read\n    steps: []", "a")]
    [InlineData("jobs:\n  a:\n    permissions: {}\n    steps: []\n  b:\n    steps: []", "b")]
    [InlineData("permissions:\n  contents: read\njobs:\n  a:\n    steps: []", "")]
    // One inside a step, or in a comment, is no permission of the job's.
    [InlineData("jobs:\n  a:\n    # permissions: {}\n    steps:\n      - with:\n          permissions: read", "a")]
    // A job's name may be followed by a comment, and what stands under `on:` is no job.
    [InlineData("on:\n  push:\njobs:\n  a: # the first\n    steps: []", "a")]
    public void AJobThatStatesNone_IsNamed(string workflow, string silent) =>
        string.Join(' ', Silent(workflow.Split('\n'))).Should().Be(silent);

    private static IEnumerable<string> Silent(string[] workflow) =>
        workflow.Any(line => line.StartsWith("permissions:", StringComparison.Ordinal)) ? []
            : Jobs(workflow).Where(job => !job.Lines.Any(line => line.StartsWith("    permissions:", StringComparison.Ordinal))).Select(job => job.Name);

    /// <summary>Each job of a workflow, by its name, with the lines under it.</summary>
    private static List<(string Name, List<string> Lines)> Jobs(string[] workflow)
    {
        var jobs = new List<(string Name, List<string> Lines)>();
        foreach (var line in workflow.SkipWhile(line => !line.StartsWith("jobs:", StringComparison.Ordinal)).Skip(1)
                     .TakeWhile(line => line.Length == 0 || line[0] is ' ' or '#'))
            if (JobName().Match(line) is { Success: true } job) jobs.Add((job.Groups[1].Value, []));
            else if (jobs.Count > 0) jobs[^1].Lines.Add(line);
        return jobs;
    }

    [GeneratedRegex(@"^  ([\w-]+):\s*(?:#.*)?$")]
    private static partial Regex JobName();
}
