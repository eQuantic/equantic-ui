using System.Globalization;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>Spec S4 on the web realizer — CSS Grid literals the TS lowering mirrors.</summary>
public class S4GridRealizerTests
{
    [Fact]
    public void Grid_LowersToCssGrid_WithTracksGapAndSpans()
    {
        var grid = new Grid([GridTrack.Flex(1), GridTrack.Flex(3), GridTrack.Fixed(240)], gap: 12, rowGap: 16)
        {
            Width = SizeValue.Fill,
        };
        grid.Add(new Primitives.Box(new BoxStyle { Height = 40 }) { GridSpan = 2 });
        grid.Add(new Primitives.Box(new BoxStyle { Height = 40 }));

        var element = WebRealizer.Lower(grid, PhotonTheme.Instance);
        var style = element.Style!.ToCssString();

        style.Should().Contain("display: grid")
            .And.Contain("grid-template-columns: minmax(0, 1fr) minmax(0, 3fr) 240px")
            .And.Contain("gap: 16px 12px", "row-gap then column-gap");
        ((HtmlElement)element.Children[0]).Style!.ToCssString().Should().Contain("grid-column: span 2");
        ((HtmlElement)element.Children[1]).Style!.ToCssString().Should().NotContain("grid-column");
    }

    /// <summary>A flexible track's minimum is the first half of its minmax, and 0 with none (#2722).</summary>
    [Fact]
    public void FlexTrack_LowersToAMinmaxOfItsMinimum()
    {
        var grid = new Grid([GridTrack.Flex(2, 64.5f), GridTrack.Flex(1, 0), GridTrack.Fixed(40)], gap: 10);

        var style = WebRealizer.Lower(grid, PhotonTheme.Instance).Style!.ToCssString();

        style.Should().Contain("grid-template-columns: minmax(64.5px, 2fr) minmax(0, 1fr) 40px");
    }

    /// <summary>Weights under 1 are written in proportion, the least of them as <c>1fr</c>: CSS leaves a part of the width to no
    /// column where the weights it shares by add up to less than 1, as they can once a track is held at its minimum (#2722).</summary>
    [Fact]
    public void FlexTracks_OfWeightsUnderOne_AreWrittenInProportion()
    {
        var grid = new Grid([GridTrack.Flex(0.5f, 64), GridTrack.Flex(0.3f, 64), GridTrack.Flex(0.2f, 64), GridTrack.Flex(0)], gap: 0);

        var style = WebRealizer.Lower(grid, PhotonTheme.Instance).Style!.ToCssString();

        style.Should().Contain("grid-template-columns: minmax(64px, 2.5fr) minmax(64px, 1.5fr) minmax(64px, 1fr) minmax(0, 0fr)");
    }

    /// <summary>An auto-fill track is the whole column list: as many as fit the minimum, sharing the rest.</summary>
    [Fact]
    public void AutoFill_LowersToARepeatOfAMinmax()
    {
        var grid = new Grid([GridTrack.AutoFill(210)], gap: 10) { Width = SizeValue.Fill };

        var style = WebRealizer.Lower(grid, PhotonTheme.Instance).Style!.ToCssString();

        style.Should().Contain("grid-template-columns: repeat(auto-fill, minmax(min(210px, 100%), 1fr))");
    }

    /// <summary>Beside another track an auto-fill track would need a solver: refused at construction.</summary>
    [Fact]
    public void AutoFill_BesideAnotherTrack_IsRefused()
    {
        var act = () => new Grid([GridTrack.AutoFill(210), GridTrack.Fixed(40)]);

        act.Should().Throw<ArgumentException>().WithMessage("*whole column list*");
    }

    [Fact]
    public void AutoTrack_LowersToAuto_AndSingleGapCollapses()
    {
        var grid = new Grid([GridTrack.Auto, GridTrack.Flex()], gap: 8);
        WebRealizer.Lower(grid, PhotonTheme.Instance).Style!.ToCssString()
            .Should().Contain("grid-template-columns: auto minmax(0, 1fr)").And.Contain("gap: 8px");
    }

    /// <summary>
    /// A grid's cell is as wide as what it holds in an `Auto` column alone, and only its place among the columns says so, which no
    /// selector reads: the lowering names it, and a picture in a column that shares the width takes its share (#2938).
    /// CROSS-PIN with the TS twin (s4-grid.spec.ts).
    /// </summary>
    [Theory]
    [InlineData("auto flex", "1 1 1", "yes no yes")]
    [InlineData("auto flex", "2 1 1", "no yes no")]
    [InlineData("auto flex auto", "1 1 2 1", "yes no no yes")]
    [InlineData("auto auto", "2 1", "yes yes")]
    [InlineData("flex flex", "1 1", "no no")]
    [InlineData("fill", "1 1", "no no")]
    [InlineData("", "1", "yes")]
    public void AGridsCell_SaysWhenItsColumnIsAsWideAsWhatItHolds(string columns, string spans, string own)
    {
        GridTrack[] tracks = [.. columns.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(column => column switch { "auto" => GridTrack.Auto, "fill" => GridTrack.AutoFill(80), _ => GridTrack.Flex() })];
        var grid = new Grid(tracks);
        foreach (var span in spans.Split(' ')) grid.Add(new Primitives.Text("x") { GridSpan = int.Parse(span, CultureInfo.InvariantCulture) });

        WebRealizer.Lower(grid, PhotonTheme.Instance).Render().Children.Select(cell => cell.Attributes.GetValueOrDefault("class", "")!.Split(' ').Contains("eq-own-width") ? "yes" : "no")
            .Should().Equal(own.Split(' '));
        ThemeStylesheet.Generate(PhotonTheme.Instance).Split('\n').Single(line => line.Contains("--eq-fills: initial"))
            .Should().Contain(".eq-own-width");
    }
}
