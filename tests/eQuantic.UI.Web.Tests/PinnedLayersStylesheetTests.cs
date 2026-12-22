using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// What the theme's sheet makes of how many headers a pinned one stands under, which the runtime counts
/// (<c>pinned-layers.ts</c>, #2337). Which element is on top is read in a browser, by
/// <c>tests/e2e/tests/field-guide-collapse.spec.ts</c>.
/// </summary>
public class PinnedLayersStylesheetTests
{
    private static readonly string Css = ThemeStylesheet.Generate(PhotonTheme.Instance);

    [Fact]
    public void AHeaderUnderOthers_IsThatMuchLower_AndNeverAsLowAsWhatElevationLifts() =>
        Css.Should().Contain("[data-eq-pinned][data-eq-under] { z-index: max(10, calc(100 - var(--eq-under))); }");

    /// <summary>The class a closed layer hides itself by is the lowering's own, read off a menu that stays mounted: spelled
    /// another way, a closed menu would hold its header over the bar for good.</summary>
    [Fact]
    public void AHeaderWithAnOpenLayer_IsOverTheOthers_AndAClosedOneIsNotOpen()
    {
        var sink = new StyleSink();
        WebRealizer.Lower(new Anchored(new Text("Sort", TypeRole.Label), new Text("By name", TypeRole.Label),
            motion: new TransitionSpec(StyleChannels.Opacity, 200)), PhotonTheme.Instance, styles: sink);
        var hidden = StyleAtomizer.AtomicClass("visibility:hidden");
        sink.Css.Should().Contain($".{hidden}{{visibility:hidden}}");

        Css.Should().Contain($"[data-eq-pinned][data-eq-under]:has(.eq-overlay:not(.{hidden}), .eq-anchor-panel:not(.{hidden}), "
            + ".eq-hoverreveal:not(.eq-reveal-suppressed):hover, "
            + ".eq-hoverreveal:not(.eq-reveal-suppressed) :focus-visible) { z-index: 109; }");
    }
}
