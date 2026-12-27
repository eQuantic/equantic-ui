using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A header that collapses, on the web (#1558): a sticky header that scrolls away by its collapse range first, so it
/// pins <c>CollapseExtent</c> above its <c>Offset</c>, and says how far it may collapse so the runtime can publish the
/// fraction. <c>header-collapses.spec.ts</c> asserts the same on the TypeScript twin, and the parity fixture compares
/// the two lowerings' class hashes.
/// </summary>
public class ACollapsingHeaderRealizerTests
{
    private static HtmlElement Header(float offset, float collapseExtent, bool floating = false) =>
        WebRealizer.Lower(
            new Pinned(new Primitives.Box(new BoxStyle { Height = 200 }), offset)
            {
                CollapseExtent = collapseExtent,
                Float = floating,
            },
            PhotonTheme.Instance);

    [Fact]
    public void ACollapsingHeader_PinsAboveItsOffset_ByWhatItCollapses()
    {
        var style = Header(offset: 56, collapseExtent: 144).Style!.ToCssString();

        style.Should().Contain("position: sticky").And.Contain("top: -88px");
    }

    [Fact]
    public void ACollapsingHeader_PinsAtTheViewportsStart_WhenItCollapsesByItsWholeOffset()
    {
        Header(offset: 0, collapseExtent: 144).Style!.ToCssString().Should().Contain("top: -144px");
        Header(offset: 144, collapseExtent: 144).Style!.ToCssString().Should().Contain("top: 0");
    }

    [Fact]
    public void ACollapsingHeader_SaysHowFarItCollapses_ForTheRuntimeToPublishTheFraction()
    {
        Header(offset: 0, collapseExtent: 144).DataAttributes.Should().Contain("eq-collapse", "144");
        Header(offset: 0, collapseExtent: 72.5f).DataAttributes.Should().Contain("eq-collapse", "72.5");
    }

    [Fact]
    public void AHeaderThatCollapsesNothing_PinsAtItsOffset_AndCarriesNoCollapse()
    {
        var header = Header(offset: 56, collapseExtent: 0);

        header.Style!.ToCssString().Should().Contain("top: 56px");
        header.DataAttributes.Should().NotContainKey("eq-collapse");
    }

    /// <summary>A floating header is fixed to the viewport and scrolls nowhere, so it has nothing to give up.</summary>
    [Fact]
    public void AFloatingHeader_StaysWhereItIsFixed_AndCollapsesNothing()
    {
        var header = Header(offset: 8, collapseExtent: 144, floating: true);

        header.Style!.ToCssString().Should().Contain("position: fixed").And.Contain("top: 8px");
        header.DataAttributes.Should().NotContainKey("eq-collapse");
    }
}
