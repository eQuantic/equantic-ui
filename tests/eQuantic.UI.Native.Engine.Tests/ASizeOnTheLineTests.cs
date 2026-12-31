using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What an item of a line gives back is said by its size ALONG the line, and by nothing it states across it, on both
/// targets. The web wrote <c>flex-shrink: 0</c> for a size of either side, and Photon asked a column's item for its width:
/// a box that filled a line and stated its other size kept the whole of it (#3006). A size taken from the window is a
/// number like another: five of the nodes that take one hugged what they held here (#3007). The web's half is
/// <c>tests/eQuantic.UI.Web.Tests/ASizeOnTheLineTests.cs</c>.
/// </summary>
public class ASizeOnTheLineTests
{
    private static readonly LayoutContext Ctx = new(PhotonTheme.Instance, ApproximateTextMeasurer.Instance);

    private const float Window = 342;

    private static readonly Dictionary<string, Func<SizeValue, SizeValue, VisualNode, VisualNode>> Nodes = new()
    {
        ["box"] = (width, height, held) => new Box(new BoxStyle { Width = width, Height = height }, held),
        ["row"] = (width, height, held) => Holding(new Row { Width = width, Height = height }, held),
        ["column"] = (width, height, held) => Holding(new Column(cross: CrossAlign.Start) { Width = width, Height = height }, held),
        ["stack"] = (width, height, held) =>
        {
            var stack = new Stack { Width = width, Height = height };
            stack.Add(held);
            return stack;
        },
        ["grid"] = (width, height, held) => GridOf([GridTrack.Flex(1)], width, height, held),
        ["scroller"] = (width, height, held) => new ScrollView(held) { Width = width, Height = height },
        ["table"] = (width, height, _) =>
            new TableViewport(new UniformTableSpans(1, 20), new UniformTableSpans(1, 20), new TableScroll()) { Width = width, Height = height },
        ["component"] = (width, height, held) => new Holds(new Box(new BoxStyle { Width = width, Height = height }, held)),
    };

    public static TheoryData<string, bool> KindsAndLines()
    {
        var data = new TheoryData<string, bool>();
        foreach (var kind in Nodes.Keys)
        {
            data.Add(kind, true);
            data.Add(kind, false);
        }
        return data;
    }

    public static TheoryData<string> Kinds() => [.. Nodes.Keys];

    private sealed class Holds(VisualNode held) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => held;
    }

    private static FlexNode Holding(FlexNode line, params VisualNode[] children)
    {
        foreach (var child in children) line.Add(child);
        return line;
    }

    private static Grid GridOf(GridTrack[] columns, SizeValue width, SizeValue height, params VisualNode[] children)
    {
        var grid = new Grid(columns) { Width = width, Height = height };
        foreach (var child in children) grid.Add(child);
        return grid;
    }

    private static Box Sized(float width, float height) => new(new BoxStyle { Width = width, Height = height });

    /// <summary>A line as long as the window holding the item and a tail of the given length, and what each took of it.</summary>
    private static (float Item, float TailStart, float Tail) InALine(bool row, VisualNode item, float tail)
    {
        FlexNode line = row
            ? new Row(gap: 0, cross: CrossAlign.Start) { Width = SizeValue.Fill, Height = SizeValue.Fill }
            : new Column(gap: 0, cross: CrossAlign.Start) { Width = SizeValue.Fill, Height = SizeValue.Fill };
        Holding(line, item, row ? Sized(tail, 20) : Sized(20, tail));
        var laid = LayoutEngine.Layout(line, Window, Window, Ctx);
        var (first, last) = (laid.Children[0].Bounds, laid.Children[1].Bounds);
        return row ? (first.Width, last.X, last.Width) : (first.Height, last.Y, last.Height);
    }

    [Theory]
    [MemberData(nameof(KindsAndLines))]
    public void ASizeOnTheLine_IsNotSqueezed(string kind, bool row)
    {
        foreach (var along in (SizeValue[])[242, SizeValue.WindowMinus(100)])
            foreach (var across in (SizeValue[])[30, SizeValue.Fill])
            {
                var item = row ? Nodes[kind](along, across, Sized(10, 10)) : Nodes[kind](across, along, Sized(10, 10));

                InALine(row, item, tail: 200).Should().Be((242, 242, 200), $"{along} on the line, {across} across it");
            }
    }

    [Theory]
    [MemberData(nameof(KindsAndLines))]
    public void WhatFillsTheLine_GivesBackWhatItLacks_WhateverItStatesAcross(string kind, bool row)
    {
        foreach (var across in (SizeValue[])[30, SizeValue.WindowMinus(300)])
        {
            var item = row ? Nodes[kind](SizeValue.Fill, across, Sized(300, 10)) : Nodes[kind](across, SizeValue.Fill, Sized(10, 300));

            InALine(row, item, tail: 200).Should().Be((142, 142, 200), $"it states {across} across the line and holds 300 along it");
        }
    }

    /// <summary>What it says of its own floor still stands: a least size, and the padding it never gives back.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhatFillsTheLine_StopsAtItsLeastSizeAndItsPadding(bool row)
    {
        var least = new Box(new BoxStyle
        {
            Width = row ? SizeValue.Fill : 30, Height = row ? 30 : SizeValue.Fill,
            MinWidth = row ? 60 : 0, MinHeight = row ? 0 : 60,
        });
        InALine(row, least, tail: 300).Item.Should().Be(60);

        var padded = new Box(new BoxStyle
        {
            Width = row ? SizeValue.Fill : 30, Height = row ? 30 : SizeValue.Fill,
            Padding = row ? EdgeInsets.Symmetric(Space.S6, 0) : EdgeInsets.Symmetric(0, Space.S6),
        });
        InALine(row, padded, tail: 330).Item.Should().Be(48);
    }

    /// <summary>The window less an inset is the node's size, on each axis, and the room of what fills it.</summary>
    [Theory]
    [MemberData(nameof(Kinds))]
    public void AWindowsSize_IsTheNodesOwn(string kind)
    {
        var filling = new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill });
        var root = Holding(new Column(gap: 0, cross: CrossAlign.Start) { Width = SizeValue.Fill, Height = SizeValue.Fill },
            Nodes[kind](SizeValue.WindowMinus(42), SizeValue.WindowMinus(142), filling));

        var node = LayoutEngine.Layout(root, Window, Window, Ctx).Children[0];

        (node.Bounds.Width, node.Bounds.Height).Should().Be((300, 200));
        if (node.Children.Count > 0) node.Children[0].Bounds.Width.Should().Be(300, "it is the room of what fills it");
    }

    /// <summary>What a view holds is laid out in the size the view states across the way it scrolls, and not in the room
    /// around the view: a text ran past the edge of a view narrower than its place, where no scroll reaches.</summary>
    [Fact]
    public void WhatAScrollerHolds_HasTheScrollersOwnSizeAcross()
    {
        foreach (var across in (SizeValue[])[200, SizeValue.WindowMinus(142)])
        {
            static LayoutNode Held(VisualNode scroller) => LayoutEngine.Layout(
                Holding(new Column(cross: CrossAlign.Start) { Width = SizeValue.Fill }, scroller), Window, Window, Ctx).Children[0].Children[0];

            Held(new ScrollView(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 20 })) { Width = across, Height = 100 })
                .Bounds.Width.Should().Be(200);
            Held(new ScrollView(new Text("Orders overview today and tomorrow, and the day after it")) { Width = across, Height = 100 })
                .Bounds.Width.Should().BeLessThanOrEqualTo(200, "it wraps in the view");
            Held(new ScrollView(new Box(new BoxStyle { Width = 400, Height = SizeValue.Fill }), ScrollAxis.Horizontal) { Width = 100, Height = across })
                .Bounds.Height.Should().Be(200);
        }
    }

    /// <summary>What hugs a row gives its room back down to the widest word it holds, a stack and a grid as a column does.
    /// They gave all of it, so what shared the row with them kept more than its part.</summary>
    [Fact]
    public void AStackAndAGrid_GiveBackDownToTheWidestWordTheyHold()
    {
        static VisualNode Words() => new Text("Orders overview today");
        static float Beside(VisualNode item) => LayoutEngine.Layout(
            Holding(new Row(gap: 0) { Width = SizeValue.Fill }, item, new Box(new BoxStyle { Width = SizeValue.Fill, Height = 20 })),
            Window, Window, Ctx).Children[1].Bounds.Width;

        var stack = new Stack();
        stack.Add(Sized(20, 20));
        stack.Add(Words());
        var column = Beside(Holding(new Column(cross: CrossAlign.Start), Words()));
        Beside(stack).Should().Be(column);
        Beside(GridOf([GridTrack.Auto], default, default, Sized(20, 20), Words())).Should().Be(column);

        Beside(GridOf([GridTrack.Fixed(40), GridTrack.Auto], default, default, Sized(20, 20), Words())).Should()
            .BeApproximately(Beside(Holding(new Row(gap: 0), Sized(40, 20), Words())), 0.01f);
        InALine(row: true, GridOf([GridTrack.Fixed(40), GridTrack.Flex(1, min: 60)], default, default, Sized(20, 20), Sized(20, 20)), tail: Window)
            .Item.Should().Be(100, "its columns say how narrow it may be");
    }
}
