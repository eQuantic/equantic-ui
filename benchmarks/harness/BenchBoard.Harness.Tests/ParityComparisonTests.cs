using BenchBoard.Harness.Parity;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Tests;

public sealed class ParityComparisonTests
{
    private static ParityStepResult Step(string name, params string[] lines) =>
        new(name, string.Join("|", lines), lines.Length, lines);

    [Fact]
    public void FrameworksThatLeaveTheSameDomHaveNoDifference()
    {
        var steps = new Dictionary<string, IReadOnlyList<ParityStepResult>>
        {
            ["a"] = [Step("loaded", "count=100 of 100 items")],
            ["b"] = [Step("loaded", "count=100 of 100 items")],
        };
        var lines = new Dictionary<string, IReadOnlyList<IReadOnlyList<string>>>
        {
            ["a"] = [["count=100 of 100 items"]],
            ["b"] = [["count=100 of 100 items"]],
        };

        Assert.Empty(new ParityComparison(steps, lines).Differences());
    }

    [Fact]
    public void ADifferenceNamesTheStepAndTheFirstLineThatDiffers()
    {
        var steps = new Dictionary<string, IReadOnlyList<ParityStepResult>>
        {
            ["a"] = [Step("toggle", "item-1-status=Doing", "count=1")],
            ["b"] = [Step("toggle", "item-1-status=Done", "count=1")],
        };
        var lines = new Dictionary<string, IReadOnlyList<IReadOnlyList<string>>>
        {
            ["a"] = [["item-1-status=Doing", "count=1"]],
            ["b"] = [["item-1-status=Done", "count=1"]],
        };

        var difference = Assert.Single(new ParityComparison(steps, lines).Differences());

        Assert.Contains("'toggle'", difference);
        Assert.Contains("line 1: a has 'item-1-status=Doing', b has 'item-1-status=Done'", difference);
    }

    [Fact]
    public void AFrameworkThatRanFewerStepsDiffers()
    {
        var steps = new Dictionary<string, IReadOnlyList<ParityStepResult>>
        {
            ["a"] = [Step("one", "x"), Step("two", "y")],
            ["b"] = [Step("one", "x")],
        };
        var lines = new Dictionary<string, IReadOnlyList<IReadOnlyList<string>>> { ["a"] = [["x"], ["y"]], ["b"] = [["x"]] };

        Assert.Single(new ParityComparison(steps, lines).Differences());
    }

    /// <summary>A framework whose step could not be read has nothing after it: what it lacks is that failure and no difference.</summary>
    [Fact]
    public void AFrameworkThatStopped_IsComparedByTheStepsItHas()
    {
        var steps = new Dictionary<string, IReadOnlyList<ParityStepResult>>
        {
            ["a"] = [Step("form: loaded", "x"), Step("form: submit", "y"), Step("navigation: loaded", "z")],
            ["b"] = [Step("form: loaded", "x"), Step("navigation: loaded", "other")],
        };
        var lines = new Dictionary<string, IReadOnlyList<IReadOnlyList<string>>> { ["a"] = [["x"], ["y"], ["z"]], ["b"] = [["x"], ["other"]] };

        var difference = Assert.Single(new ParityComparison(steps, lines, new HashSet<string> { "b" }).Differences());

        Assert.Equal("b differs from a at 'navigation: loaded': line 1: a has 'z', b has 'other'", difference);
    }
}
