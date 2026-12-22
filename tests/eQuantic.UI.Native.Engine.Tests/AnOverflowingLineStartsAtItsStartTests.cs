using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A line whose children overflow it starts at its start and runs past its end, wherever <see cref="MainAlign"/> places
/// what fits (#2596), so a scroller around it reaches all of it. Photon always laid it out so; the web centred what
/// overflowed and lost its start, and this holds the side the web now agrees with.
/// </summary>
public class AnOverflowingLineStartsAtItsStartTests
{
    private const float Room = 400;
    private const float Pad = 16;

    private static LayoutNode Layout(VisualNode root) =>
        LayoutEngine.Layout(root, Room, Room, new LayoutContext(PhotonTheme.Instance, new ApproximateTextMeasurer()));

    /// <summary>Where the one child of a line of 400, padded by 16, starts along the line.</summary>
    private static float StartOf(bool row, bool wrap, MainAlign main, float extent)
    {
        FlexNode line = row
            ? new Row { Main = main, Wrap = wrap, Width = Room, Height = Room, Padding = EdgeInsets.All(Pad) }
            : new Column { Main = main, Wrap = wrap, Width = Room, Height = Room, Padding = EdgeInsets.All(Pad) };
        line.Add(new Primitives.Box(row
            ? new BoxStyle { Width = extent, Height = 20 }
            : new BoxStyle { Width = 20, Height = extent }));

        var child = Layout(line).Children[0].Bounds;
        return row ? child.X : child.Y;
    }

    [Theory]
    [InlineData(MainAlign.Start, 16)]
    [InlineData(MainAlign.Center, 150)]
    [InlineData(MainAlign.End, 284)]
    [InlineData(MainAlign.SpaceBetween, 16)]
    public void AChildThatFits_StandsWhereTheLinePlacesIt_AndOneThatOverflowsStartsAtTheStart(MainAlign main, float fits)
    {
        foreach (var row in new[] { true, false })
            foreach (var wrap in new[] { true, false })
            {
                StartOf(row, wrap, main, 100).Should().Be(fits, "row {0}, wrap {1}", row, wrap);
                StartOf(row, wrap, main, 1280).Should().Be(Pad, "row {0}, wrap {1}", row, wrap);
            }
    }

    /// <summary>The issue's own screen: a centred row that fills a scroller of both axes, holding a box wider than it.</summary>
    [Fact]
    public void InAScroller_TheStartOfACentredRowIsReached()
    {
        var row = new Row { Main = MainAlign.Center, Width = SizeValue.Fill, Padding = EdgeInsets.All(Pad) };
        row.Add(new Primitives.Box(new BoxStyle { Width = 1280, Height = 200 }));

        var laid = Layout(new ScrollView(row, ScrollAxis.Both) { Width = SizeValue.Fill, Height = SizeValue.Fill });

        laid.Children[0].Bounds.X.Should().Be(0);
        laid.Children[0].Children[0].Bounds.X.Should().Be(Pad);
    }
}
