using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A grid's columns are counted once, in C#, and the browser runs the same count (#2066): the maximum-extent delegate's
/// <c>max(1, ceil((W + s) / (M + s)))</c> and the tile <c>(W − (n − 1)s) / n</c> are single precision on both sides, as
/// RyuJIT rounds each operation and the twin rounds them through <c>SinglePrecision</c>. A count of one more or one fewer
/// column is a window of other tiles, so the cases are the ones <c>design.md</c> measured: the width the spacing decides
/// (630), a quotient a double would carry a hair above 3 (300.3 over 100.1), a tile that is not a whole number (1000) and
/// no width at all.
/// <para>
/// Each answer is the count, the tile's two extents and the strides, widened to a double so both sides print one value
/// one way.
/// </para>
/// </summary>
public class SliverGridDelegateConformanceTests
{
    private const string Prelude = ConformanceRunner.VocabularyPrelude + " using eQuantic.UI.Components;";

    private const string Photon = "new SliverContext(PhotonTheme.Instance)";

    private static string Layout(string width, string maximum, string spacing, string context = Photon) =>
        $"var layout = new SliverGridDelegateWithMaxCrossAxisExtent({maximum}, mainAxisSpacing: {spacing}, crossAxisSpacing: {spacing})"
        + $".GetLayout(new SliverConstraints(0, 0, 400, 650, 400, 250, {width}), {context}); "
        + "return layout.CrossAxisCount + \"|\" + (double)layout.ChildCrossAxisExtent + \"|\" + (double)layout.ChildMainAxisExtent"
        + " + \"|\" + (double)layout.CrossAxisStride + \"|\" + (double)layout.MainAxisStride;";

    [SkippableTheory]
    [InlineData("630f", "200f", "10f")]
    [InlineData("300.3f", "100.1f", "0f")]
    [InlineData("1000f", "180f", "16f")]
    [InlineData("0f", "200f", "0f")]
    public void TheMaximumExtentCount_IsTheSameInTheBrowser(string width, string maximum, string spacing)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(Layout(width, maximum, spacing), prelude: Prelude);
    }

    /// <summary>A spacing that is a step is the dp of the theme the view builds in (#2469), so on a grid of six the same
    /// 630 points hold fewer columns than under the SDK's scale.</summary>
    [SkippableTheory]
    [InlineData(Photon)]
    [InlineData("new SliverContext(PhotonTheme.Instance.With(spacing: SpaceScale.OnGrid(6)))")]
    public void ASpacingThatIsAStep_IsTheThemesInTheBrowserToo(string context)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(
            Layout("630f", "198f", "new Space(SpaceStep.S3, 1)", context), prelude: Prelude);
    }

    /// <summary>The grid's window over the same layouts: the tiles a scroll offset reaches and the scroll extent, which
    /// the integer division of the row count and the floor of the row both decide.</summary>
    [SkippableTheory]
    [InlineData("630f", "200f", "10f", "1600f")]
    [InlineData("300.3f", "100.1f", "0f", "1000f")]
    [InlineData("1000f", "180f", "16f", "2222.5f")]
    [InlineData("0f", "200f", "0f", "0f")]
    public void TheGridsWindow_IsTheSameInTheBrowser(string width, string maximum, string spacing, string offset)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(
            $"var grid = new SliverGrid(203, new SliverGridDelegateWithMaxCrossAxisExtent({maximum}, mainAxisSpacing: {spacing}, "
            + $"crossAxisSpacing: {spacing}), i => new Spacer()); "
            + $"var geometry = grid.Layout(new SliverConstraints({offset}, 0, 400, 650, 400, 250, {width}), {Photon}); "
            + "return (double)geometry.ScrollExtent + \"|\" + (double)geometry.PaintExtent + \"|\" + geometry.FirstBuilt"
            + " + \"|\" + geometry.LastBuilt;",
            prelude: Prelude);
    }
}
