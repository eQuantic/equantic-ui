using BenchBoard.Harness.Editors;
using BenchBoard.Harness.Editors.Results;

namespace BenchBoard.Harness.Tests.Editors;

/// <summary>The check before a run, over editors that agree with the file and over one with something wrong in it.</summary>
public sealed class EditorParityTests(TestEditors editors) : IClassFixture<TestEditors>
{
    [Fact]
    public async Task EditorsThatDoWhatEachGestureMeansPass()
    {
        var parity = await CheckAsync("right", "fast-wheel");

        Assert.Empty(parity.Differences);
        // Nine states of each of the two documents, and the scroll's.
        Assert.All(parity.States.Values, states => Assert.Equal(19, states.Count));
    }

    [Fact]
    public async Task AReplaceThatMissesAMatchOutOfViewIsNamed()
    {
        var parity = await CheckAsync("missed-match");

        Assert.False(parity.Passed);
        Assert.Contains(parity.Differences, difference => difference.StartsWith("missed-match differs from the file at '1000: replaced'", StringComparison.Ordinal));
        Assert.DoesNotContain(parity.Differences, difference => difference.Contains("typed", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AnEditorThatShowsNoKeyEndsItsOwnStepsAlone()
    {
        var parity = await CheckAsync("hidden-key", "right");

        Assert.Contains(parity.Differences, difference => difference.StartsWith("hidden-key over 1000, a line typed", StringComparison.Ordinal));
        Assert.DoesNotContain(parity.Differences, difference => difference.StartsWith("right", StringComparison.Ordinal));
    }

    private Task<EditorParityResult> CheckAsync(params string[] names) =>
        new EditorParity(editors.Browser, [new EditorFile("1000"), new EditorFile(EditorRoundRunner.Scrolled)]).RunAsync(names.Select(TestEditors.Named).ToArray());
}
