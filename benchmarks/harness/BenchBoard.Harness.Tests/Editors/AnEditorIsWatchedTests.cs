using BenchBoard.Harness.Editors;
using BenchBoard.Harness.Editors.Scenarios;

namespace BenchBoard.Harness.Tests.Editors;

/// <summary>
/// The watching over editors with one thing wrong in each: a figure that is late is measured late, and what is never shown
/// is an error and not a figure.
/// </summary>
public sealed class AnEditorIsWatchedTests(TestEditors editors) : IClassFixture<TestEditors>
{
    private static readonly EditorFile Short = new("1000");
    private static readonly EditorFile Long = new("100000");

    /// <summary>What the page does to a key takes a frame or two, whatever this machine is doing beside it.</summary>
    private const double SoonMs = 60;

    [Fact]
    public async Task AKeyIsTimedToTheFrameThatShowsIt()
    {
        var right = await TypeAsync("right");
        var late = await TypeAsync("late-key");

        Assert.Equal(EditorFile.Typed.Length, right.ShownMs.Count);
        Assert.True(right.ShownMs.Order().ElementAt(right.ShownMs.Count / 2) < SoonMs, string.Join(", ", right.ShownMs));
        // The z is drawn at once in both, and each of the others a tenth of a second after it was pressed.
        Assert.All(late.ShownMs.Skip(1), ms => Assert.True(ms >= 100, string.Join(", ", late.ShownMs)));
    }

    [Fact]
    public async Task AKeyThatIsNeverShownIsAnErrorAndNoFigure()
    {
        var typed = await new TypingScenario(editors.Browser, texts: 1).RunAsync(TestEditors.Named("hidden-key"), Short);

        Assert.Empty(typed.ShownMs);
        Assert.Contains("'zq' was not shown", typed.Error);
    }

    [Fact]
    public async Task AnEditorThatDrawsItsLinesInANewElementIsStillWatched()
    {
        var typed = await TypeAsync("new-lines");

        Assert.Equal(EditorFile.Typed.Length, typed.ShownMs.Count);
    }

    [Fact]
    public async Task AScrollCountsTheFramesWhoseMiddleHasNoLine()
    {
        var scroll = new ScrollScenario(editors.Browser);

        var right = await scroll.RunAsync(TestEditors.Named("right"), Long);
        var late = await scroll.RunAsync(TestEditors.Named("late-lines"), Long);

        Assert.Null(right.Error);
        Assert.Null(late.Error);
        Assert.Equal(0, right.Holes);
        Assert.True(late.Holes > late.FrameMs.Count / 4, $"{late.Holes} of {late.FrameMs.Count}");
    }

    [Theory]
    [InlineData("fast-wheel")]
    [InlineData("rounded-wheel")]
    public async Task TheWheelTakesAnEditorThatGoesAnotherWayToTheSamePlace(string name)
    {
        var right = await ScrolledToAsync("right");
        var other = await ScrolledToAsync(name);

        // Half of what a run allows: the runs of one editor differ among themselves too.
        Assert.InRange(other, right - ScrollScenario.Tolerance / 2, right + ScrollScenario.Tolerance / 2);
    }

    [Fact]
    public async Task TheOpeningIsTimedToTheFirstKeyThatWritesAndLeavesTheFileAsItCame()
    {
        var state = await editors.Browser.WithAsync(TestEditors.Named("right"), Short, async page =>
        {
            Assert.True(page.FirstLineMs > 0);
            Assert.True(page.FirstKeyMs >= page.FirstLineMs, $"{page.FirstKeyMs} and {page.FirstLineMs}");
            Assert.NotEmpty(page.Requests);
            return await page.ReadAsync();
        });

        Assert.Equal(Short.Opened, state);
    }

    private async Task<TypedKeys> TypeAsync(string name) =>
        await editors.Browser.WithAsync(TestEditors.Named(name), Short, async page =>
        {
            await page.ToTheMiddleAsync();
            return await page.TypeAsync(EditorFile.Typed);
        });

    private async Task<double> ScrolledToAsync(string name) =>
        await editors.Browser.WithAsync(TestEditors.Named(name), Long, async page =>
        {
            await page.ScrollAsync(ScrollScenario.Distance, ScrollScenario.PixelsPerSecond);
            return await page.PositionAsync();
        });
}
