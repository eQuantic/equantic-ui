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

    /// <summary>Where an item shorter than its row stands is the grid's own <c>align-items</c>, and a stretch, what a grid
    /// does where nothing is said, writes none (#3172).</summary>
    [Theory]
    [InlineData(CrossAlign.Start, AlignItem.FlexStart)]
    [InlineData(CrossAlign.Center, AlignItem.Center)]
    [InlineData(CrossAlign.End, AlignItem.FlexEnd)]
    [InlineData(CrossAlign.Stretch, null)]
    public void Cross_LowersToAlignItems(CrossAlign cross, AlignItem? expected) =>
        WebRealizer.Lower(new Grid([GridTrack.Flex()], cross: cross), PhotonTheme.Instance).Style!.AlignItems.Should().Be(expected);

    /// <summary>In a grid that asks for another place, an item is stretched over its row where what it holds fills its height,
    /// the one case where its row's height has to reach inside it (#3172). A stack's layers cover it whatever they hold.</summary>
    [Fact]
    public void AnItemWhoseContentFillsIsStretched_WhateverTheGridsCross()
    {
        static Primitives.Box Held(SizeValue height, SizeValue own = default) =>
            new(new BoxStyle { Height = own }, new Primitives.Box(new BoxStyle { Height = height }));
        static string? Self(VisualNode item, CrossAlign cross)
        {
            var grid = new Grid([GridTrack.Flex()], cross: cross);
            grid.Add(item);
            return ((HtmlElement)WebRealizer.Lower(grid, PhotonTheme.Instance).Children[0]).Style?.AlignSelf;
        }
        static Primitives.Stack Layered(SizeValue height)
        {
            var stack = new Primitives.Stack();
            stack.Add(new Primitives.Box(new BoxStyle { Height = height }));
            return stack;
        }

        Self(Held(SizeValue.Fill), CrossAlign.Center).Should().Be("stretch");
        Self(Held(SizeValue.Fill), CrossAlign.Start).Should().Be("stretch");
        Self(Held(SizeValue.Fill), CrossAlign.Stretch).Should().BeNull("a grid stretches its items already");
        Self(Held(24), CrossAlign.Center).Should().BeNull("its content is as tall as it says");
        Self(Held(SizeValue.Fill, own: 60), CrossAlign.Center).Should().BeNull("it states its own height");
        Self(Layered(24), CrossAlign.Center).Should().BeNull("a layer covers its stack without being asked");
        Self(Layered(SizeValue.Fill), CrossAlign.Center).Should().Be("stretch");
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
}
