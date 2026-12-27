using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A flex whose <see cref="FlexNode.Gap"/> is below zero starts each child after the first that much before the end of
/// the one before it, and draws the later one over the earlier (#814): three outlines of 1 share their lines, as
/// Compose's <c>Arrangement.spacedBy(-space)</c> draws a segmented button. The browser's twin is
/// <c>AGapBelowZeroOverlapsInTheBrowserTests</c>.
/// </summary>
public class AGapBelowZeroOverlapsOnPhotonTests
{
    private static readonly Color[] Inks = [Color.FromRgb(200, 0, 0), Color.FromRgb(0, 200, 0), Color.FromRgb(0, 0, 200)];

    private static Box Bordered(int index, SizeValue width) => new(new BoxStyle
    {
        Width = width,
        Height = 40,
        Background = ColorToken.Constant(Inks[index]),
        Border = new Border(1, ColorToken.Constant(Color.FromRgb(0, 0, 0))),
    });

    private static Row Three(Func<int, VisualNode> child, SizeValue width, bool wrap = false, float? runGap = null)
    {
        var row = new Row(gap: -1) { Width = width, Wrap = wrap, RunGap = runGap };
        for (var i = 0; i < 3; i++) row.Add(child(i));
        return row;
    }

    private static (LayoutNode Root, DisplayList Frame) Drawn(VisualNode root, float width = 600)
    {
        var page = new Column(gap: 0) { Cross = CrossAlign.Start, Width = SizeValue.Fill };
        page.Add(root);
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, width, 300);
        try
        {
            var builder = new DisplayListBuilder();
            var frame = host.RenderFrame(builder);
            return (frame.Root, builder.Build());
        }
        finally
        {
            host.Unmount();
        }
    }

    private static IEnumerable<LayoutNode> All(LayoutNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var found in All(child))
                yield return found;
    }

    private static Rect[] Boxes(LayoutNode root) =>
        All(root).Where(node => node.Source is Box).Select(node => node.Bounds).ToArray();

    [Fact]
    public void ThreeBoxes_ShareTheirEdges()
    {
        var (root, _) = Drawn(Three(i => Bordered(i, 100), SizeValue.Hug));

        All(root).First(node => node.Source is Row).Bounds.Width.Should().Be(298);
        Boxes(root).Select(box => box.X).Should().Equal(0, 99, 198);
    }

    [Fact]
    public void ChildrenThatShareTheWidth_AreEachTheirShareOfItAndTheOverlaps()
    {
        var (root, _) = Drawn(Three(i => new Flexible(Bordered(i, SizeValue.Fill), 1), 298));

        Boxes(root).Select(box => (box.X, box.Width)).Should().Equal((0, 100), (99, 100), (198, 100));
    }

    [Fact]
    public void AWrappedLine_OverlapsWithinItself_AndStartsWhereTheFirstDid()
    {
        // 250 holds two boxes of 100 overlapping by 1 (199), not three (298).
        var (root, _) = Drawn(Three(i => Bordered(i, 100), 250, wrap: true, runGap: 0), 250);

        Boxes(root).Select(box => (box.X, box.Y)).Should().Equal((0, 0), (99, 0), (0, 40));
        All(root).First(node => node.Source is Row).Bounds.Height.Should().Be(80);
    }

    [Fact]
    public void ALaterChild_IsDrawnOverTheEarlierOne()
    {
        var (_, frame) = Drawn(Three(i => Bordered(i, 100), SizeValue.Hug));

        var fills = frame.Commands.ToArray()
            .Where(command => command.Kind == DrawCommandKind.FillRRect && command.Shape.Rect.Height == 40)
            .Select(command => command.Shape.Rect.X)
            .ToArray();
        fills.Should().Equal(0, 99, 198);
    }
}
