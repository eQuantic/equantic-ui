using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The number a collapsing header publishes to the boxes in it (#1558): <c>clamp((Offset - drawnTop) / CollapseExtent, 0, 1)</c>,
/// written by <c>PinSticky</c> from where it draws the header, on the header's layout node
/// (<see cref="LayoutNode.CollapseFraction"/>). A header that collapses nothing, a floating one included, carries none, so
/// the boxes in it read the fraction of the header around it. The web reads the same number from the header's rectangle in
/// the runtime (<c>header-collapse-fraction.spec.ts</c>).
/// </summary>
public class ACollapsingHeaderPublishesItsFractionTests
{
    private const float Viewport = 600f;

    private static Box Block(float height) => new(new BoxStyle { Width = SizeValue.Fill, Height = height });

    private static Column Content(float? height, params VisualNode[] children)
    {
        var column = new Column(gap: 0)
        {
            Width = SizeValue.Fill,
            Height = height is { } fixedHeight ? SizeValue.Fixed(fixedHeight) : default,
        };
        foreach (var child in children) column.Add(child);
        return column;
    }

    /// <summary>The fractions of every header in the frame of <paramref name="content"/> scrolled to <paramref name="offset"/>, in tree order.</summary>
    private static List<float?> FractionsAt(VisualNode content, float offset)
    {
        var host = new PhotonHost(
            new ScrollView(content) { Width = SizeValue.Fill, Height = Viewport, Offset = offset },
            PhotonTheme.Instance, TestSettings.Light, 300, Viewport)
        {
            SmoothScroll = false,
        };
        var frame = host.RenderFrame(new DisplayListBuilder());
        var fractions = new List<float?>();
        void Walk(LayoutNode node)
        {
            if (node.Source is Pinned) fractions.Add(node.CollapseFraction);
            foreach (var child in node.Children) Walk(child);
        }
        Walk(frame.Root);
        return fractions;
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(36f, 0.25f)]
    [InlineData(72f, 0.5f)]
    [InlineData(144f, 1f)]
    [InlineData(1000f, 1f)]
    public void ACollapsingHeader_PublishesHowFarItIsFromItsOffset_OverItsCollapseExtent(float offset, float fraction)
    {
        var content = Content(null, new Pinned(Block(200)) { CollapseExtent = 144 }, Block(1800));

        FractionsAt(content, offset).Should().Equal(fraction);
    }

    [Fact]
    public void AHeaderBelowItsOffset_IsNotCollapsed()
    {
        // 300 down in flow with a line at 56 less its 144: nothing has begun to collapse it.
        var content = Content(null, Block(300), new Pinned(Block(200), offset: 56) { CollapseExtent = 144 }, Block(1800));

        FractionsAt(content, 0).Should().Equal(0f);
        // Scrolled by 100 its top is at 200, still below the 56 it pins at.
        FractionsAt(content, 100).Should().Equal(0f);
    }

    [Fact]
    public void AHeaderWithAnOffset_IsReadFromWhereItIsDrawn_AgainstThatOffset()
    {
        // 56 down in flow, with a line at its Offset of 56: at rest it is where it pins (fraction 0), and it goes up to
        // -88, 144 higher, as it collapses.
        var content = Content(null, Block(56), new Pinned(Block(200), offset: 56) { CollapseExtent = 144 }, Block(1800));

        FractionsAt(content, 0).Should().Equal(0f);
        FractionsAt(content, 72).Should().Equal(0.5f);
        FractionsAt(content, 144).Should().Equal(1f);
    }

    [Fact]
    public void AHeaderReleasedByItsSection_StaysFullyCollapsed()
    {
        // Its section ends 260 down and the header is 200 tall: scrolled by 250 the section's end holds it at -190,
        // past the -144 it pins at. Let go, it is collapsed all the same.
        var content = Content(null,
            Content(260, new Pinned(Block(200)) { CollapseExtent = 144 }, Block(60)),
            Block(1800));

        FractionsAt(content, 250).Should().Equal(1f);
        FractionsAt(content, 400).Should().Equal(1f);
    }

    [Fact]
    public void AHeaderThatCollapsesNothing_PublishesNone()
    {
        var content = Content(null, new Pinned(Block(40)), Block(1800));

        FractionsAt(content, 72).Should().Equal((float?)null);
    }

    /// <summary>A floating header collapses nothing: fixed chrome is drawn at its Offset and no further, as the web's is.</summary>
    [Fact]
    public void AFloatingHeader_PublishesNone_AndDoesNotGoUpByItsCollapseExtent()
    {
        var content = Content(null, new Pinned(Block(200)) { CollapseExtent = 144, Float = true }, Block(1800));

        FractionsAt(content, 72).Should().Equal((float?)null);

        var host = new PhotonHost(new ScrollView(content) { Width = SizeValue.Fill, Height = Viewport, Offset = 72 },
            PhotonTheme.Instance, TestSettings.Light, 300, Viewport) { SmoothScroll = false };
        var tops = new List<float>();
        void Walk(LayoutNode node)
        {
            if (node.Source is Pinned) tops.Add(node.Bounds.Y);
            foreach (var child in node.Children) Walk(child);
        }
        Walk(host.RenderFrame(new DisplayListBuilder()).Root);
        tops.Should().Equal(0f);
    }

    [Fact]
    public void ANestedHeader_PublishesItsOwn_AndTheOuterKeepsItsOwn()
    {
        // The outer, scrolled by 72, is half collapsed. The inner is 150 tall in the outer's 200 and collapses by 100: drawn
        // at -72, it is 72 of 100.
        var content = Content(null,
            new Pinned(Content(200, new Pinned(Block(150)) { CollapseExtent = 100 })) { CollapseExtent = 144 },
            Block(1800));

        FractionsAt(content, 72).Should().Equal(0.5f, 0.72f);
    }
}
