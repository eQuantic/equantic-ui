using System.Text.RegularExpressions;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// What a workflow's jobs may do with the token GitHub hands them. A job that states no <c>permissions</c> takes the
/// repository's default, which is set outside the tree, where no review reads it and a change to it reaches every such
/// job at once. Eight jobs of <c>ci.yml</c> stated none (#2855), and nothing said so when a job was added without them.
/// <para>
/// A workflow states them for all of its jobs, at its top, or each job states its own, an empty <c>{}</c> included. The
/// shorthands <c>write-all</c> and <c>read-all</c> name no scope, so they state nothing.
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

        string.Join(", ", silent).Should().BeEmpty("a job says what its token may do, so a reader and a review see it: under `permissions:`, the scopes "
            + "its steps use, `contents: read` where they check the tree out, or `permissions: {}` where they use the token for nothing");
    }

    [Theory]
    [InlineData("jobs:\n  a:\n    steps: []\n  b:\n    permissions:\n      contents: read\n    steps: []", "a")]
    [InlineData("jobs:\n  a:\n    permissions: {}\n    steps: []\n  b:\n    steps: []", "b")]
    [InlineData("permissions:\n  contents: read\njobs:\n  a:\n    steps: []", "")]
    // One inside a step, or in a comment, is no permission of the job's.
    [InlineData("jobs:\n  a:\n    # permissions: {}\n    steps:\n      - with:\n          permissions: read", "a")]
    // A job's name may be followed by a comment, and what stands under `on:` is no job.
    [InlineData("on:\n  push:\njobs:\n  a: # the first\n    steps: []", "a")]
    // YAML writes a job's key in other shapes, and none hides the job, nor lends its permissions to the one above it.
    [InlineData("jobs:\n  a:\n    permissions: {}\n  \"b\":\n    steps: []", "b")]
    [InlineData("jobs:\n  a:\n    permissions: {}\n  'b':\n    steps: []", "b")]
    [InlineData("jobs:\n  a:\n    permissions: {}\n  b :\n    steps: []", "b")]
    [InlineData("jobs:\n  a:\n    permissions: {}\n  b: { steps: [] }", "b")]
    [InlineData("jobs:\n  a:\n    steps: []\n  b: &shape\n    permissions: {}", "a")]
    // An alias is the anchored job again, which is named where it is written.
    [InlineData("jobs:\n  a:\n    permissions: {}\n  b: &shape\n    steps: []\n  c: *shape", "b")]
    // Every scope at once is what the repository's default gives.
    [InlineData("jobs:\n  a:\n    permissions: write-all\n    steps: []", "a")]
    [InlineData("jobs:\n  a:\n    permissions: 'write-all'\n    steps: []", "a")]
    [InlineData("jobs:\n  a:\n    permissions: {} # once permissions: write-all\n    steps: []", "")]
    [InlineData("permissions:\n  contents: read\njobs:\n  a:\n    permissions: write-all\n    steps: []\n  b:\n    steps: []", "a")]
    [InlineData("permissions: read-all # for now\njobs:\n  a:\n    permissions:\n      contents: read\n  b:\n    steps: []", "b")]
    public void AJobThatStatesNone_IsNamed(string workflow, string silent) =>
        string.Join(' ', Silent(workflow.Split('\n'))).Should().Be(silent);

    private static IEnumerable<string> Silent(string[] workflow) =>
        // A job's own replace the workflow's, so what the top states is asked of a job that says nothing.
        Jobs(workflow).Where(job => !States(Permissions(job.Lines, "    ") ?? Permissions(workflow, ""))).Select(job => job.Name);

    /// <summary>The line that gives permissions at <paramref name="indent"/>, or null.</summary>
    private static string? Permissions(IEnumerable<string> lines, string indent) =>
        lines.FirstOrDefault(line => line.StartsWith(indent + "permissions:", StringComparison.Ordinal));

    /// <summary>Whether <paramref name="permissions"/> names scopes, or none, and is no shorthand.</summary>
    private static bool States(string? permissions) => permissions is not null && !Shorthand().IsMatch(permissions);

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

    /// <summary>A job's key, whatever stands after it but an alias.</summary>
    [GeneratedRegex(@"^  [""']?([\w-]+)[""']?\s*:(?!\s*\*)(?:\s|$)")]
    private static partial Regex JobName();

    [GeneratedRegex(@"^ *permissions:\s*[""']?(?:read|write)-all\b")]
    private static partial Regex Shorthand();
}
