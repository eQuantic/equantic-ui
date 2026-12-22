using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A child anchored at two opposite edges of a <see cref="Stack"/> is offered the room between them, whatever the child is
/// (#2595). The web's anchor is an absolute box pinned at both insets, so what fills it stops at the far one. Photon read
/// whether the child fills off the node as written, and a component, a scroller or a theme around a box read as one that
/// does not: it was as tall as the whole stack, started at the top anchor and ran past the bottom.
/// </summary>
public class AFillingChildSpansItsAnchorsTests
{
    private static LayoutNode Layout(VisualNode root, float w = 400, float h = 721) =>
        LayoutEngine.Layout(root, w, h, new LayoutContext(PhotonTheme.Instance, new ApproximateTextMeasurer()));

    private static Primitives.Box Filling() => new(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill });

    private sealed class Panel : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => Filling();
    }

    private static VisualNode Child(string kind) => kind switch
    {
        "box" => Filling(),
        "component" => new Panel(),
        "a component in a pressable" => new Pressable(new Panel(), () => { }),
        "theme" => new Theme(PhotonTheme.Instance, Filling()),
        "animated" => new AnimatedBuilder(1, _ => Filling()),
        "adaptive" => new AdaptiveNode(Filling()),
        "scroller" => new ScrollView(new Primitives.Box(new BoxStyle { Width = SizeValue.Fill, Height = 2000 }))
        {
            Width = SizeValue.Fill, Height = SizeValue.Fill,
        },
        "canvas" => new Canvas(_ => { }, SizeValue.Fill, SizeValue.Fill),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "no such child"),
    };

    [Theory]
    [InlineData("box")]
    [InlineData("component")]
    [InlineData("a component in a pressable")]
    [InlineData("theme")]
    [InlineData("animated")]
    [InlineData("adaptive")]
    [InlineData("scroller")]
    [InlineData("canvas")]
    public void AnchoredOnEverySide_ItTakesTheRoomBetweenTheAnchors(string kind)
    {
        var stack = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
        stack.Add(new Positioned(Child(kind), top: 12, start: 12, end: 30, bottom: 72));

        Layout(stack).Children[0].Bounds.Should().Be(new Rect(12, 12, 358, 637));
    }

    /// <summary>The issue's own shape: a top and a bottom, and the start alone. The width is another rule's, a child
    /// anchored at one edge, so it is only the box's that is measured here.</summary>
    [Theory]
    [InlineData("box")]
    [InlineData("component")]
    [InlineData("scroller")]
    public void AnchoredAtTheStartTheTopAndTheBottom_ItsHeightStopsAtTheBottomAnchor(string kind)
    {
        var stack = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
        stack.Add(new Positioned(Child(kind), top: 12, start: 12, bottom: 72));

        var laid = Layout(stack).Children[0].Bounds;
        (laid.X, laid.Y, laid.Height).Should().Be((12, 12, 637));
        if (kind == "box") laid.Width.Should().Be(388, "a box that fills runs from its one anchor to the stack's far edge");
    }

    /// <summary>A hugging scroller is as tall as its content, up to the room it has: here the room is between the
    /// anchors.</summary>
    [Fact]
    public void AHuggingScroller_IsCappedAtTheRoomBetweenTheAnchors()
    {
        var stack = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
        stack.Add(new Positioned(new ScrollView(new Primitives.Box(new BoxStyle { Width = 40, Height = 2000 })),
            top: 12, start: 12, bottom: 72));

        Layout(stack).Children[0].Bounds.Height.Should().Be(637);
    }

    /// <summary>The room is the stack's to decide, also where the stack sizes from its content: what fills spans what the
    /// flow gave it, less its anchors.</summary>
    [Theory]
    [InlineData("box")]
    [InlineData("component")]
    [InlineData("a component in a pressable")]
    [InlineData("scroller")]
    [InlineData("canvas")]
    public void InAStackThatSizesFromItsContent_ItSpansWhatTheFlowGaveIt(string kind)
    {
        InAStackOf78(new Positioned(Child(kind), top: 4, start: 10, end: 20, bottom: 6), unbounded: true)
            .Should().Be(new Rect(10, 4, 370, 68));
        InAStackOf78(new Positioned(Child(kind), top: 4, start: 10, end: 20, bottom: 6), unbounded: false)
            .Should().Be(new Rect(10, 4, 370, 68));
    }

    /// <summary>What hugs is as tall as its content there: a column with a <see cref="Flexible"/> in it has no height to
    /// share, as in CSS, where the anchor's height is no height of the column's.</summary>
    [Theory]
    [InlineData(false, true)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(true, false)]
    public void InAStackThatSizesFromItsContent_AHuggingColumnIsItsContentsHeight(bool component, bool unbounded)
    {
        VisualNode child = component ? new Card() : Hugging(new Column());

        InAStackOf78(new Positioned(child, top: 4, start: 10, bottom: 6), unbounded)
            .Should().Be(new Rect(10, 4, 30, 32));
    }

    /// <summary>And in a stack with a height of its own, where a room too small for it takes nothing from its
    /// <see cref="Flexible"/>.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void InAStackWithAHeightOfItsOwn_AHuggingColumnIsWhole_InAWideRoomAndInATightOne(bool component)
    {
        foreach (var (top, bottom) in new[] { (4f, 6f), (40f, 40f) })
        {
            var stack = new Stack { Width = SizeValue.Fixed(400), Height = SizeValue.Fixed(100) };
            stack.Add(new Positioned(component ? new Card() : Hugging(new Column()), top: top, start: 10, bottom: bottom));

            var column = LayoutNodeOf<Column>(Layout(stack).Children[0]);
            column.Bounds.Height.Should().Be(32);
            column.Children[1].Bounds.Height.Should().Be(12, "the Flexible keeps its content's height");
        }
    }

    private static LayoutNode LayoutNodeOf<T>(LayoutNode node) =>
        node.Source is T ? node : LayoutNodeOf<T>(node.Children[0]);

    /// <summary>Taller than the room, it runs past the far anchor with its <see cref="Flexible"/> whole, and a scroller
    /// stops there.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void InAStackThatSizesFromItsContent_ATallColumnIsWhole_AndAScrollerStopsAtTheAnchor(bool unbounded)
    {
        var column = new Column();
        column.Add(new Primitives.Box(new BoxStyle { Width = 30, Height = 60 }));
        column.Add(new Flexible(new Primitives.Box(new BoxStyle { Width = 30, Height = 60 })));

        InAStackOf78(new Positioned(column, top: 4, start: 10, bottom: 6), unbounded).Height.Should().Be(120);
        InAStackOf78(new Positioned(new ScrollView(new Primitives.Box(new BoxStyle { Width = 40, Height = 2000 })),
            top: 4, start: 10, bottom: 6), unbounded).Height.Should().Be(68);
    }

    /// <summary>And as wide under a shift, where the web wraps the child in a box that fits its content.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void UnderAShift_AHuggingRowIsItsContentsWidth(bool aWidthOfItsOwn)
    {
        var stack = new Stack { Width = aWidthOfItsOwn ? SizeValue.Fixed(300) : default };
        stack.Add(new Positioned(Hugging(new Row()), top: 0, start: 10, end: 20) { ShiftY = -0.5f });
        stack.Add(new Primitives.Box(new BoxStyle { Width = 300, Height = 78 }));
        var around = new Row();
        around.Add(stack);

        Layout(around).Children[0].Children[0].Bounds.Width.Should().Be(90);
    }

    private sealed class Card : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => Hugging(new Column());
    }

    /// <summary>Three boxes 30 wide, 10, 12 and 10 tall, the middle one a <see cref="Flexible"/>'s.</summary>
    private static FlexNode Hugging(FlexNode line)
    {
        line.Add(new Primitives.Box(new BoxStyle { Width = 30, Height = 10 }));
        line.Add(new Flexible(new Primitives.Box(new BoxStyle { Width = 30, Height = 12 })));
        line.Add(new Primitives.Box(new BoxStyle { Width = 30, Height = 10 }));
        return line;
    }

    /// <summary>Where a child stands in a stack 400 wide and as tall as its flow, 78: under a scroller's unbounded height,
    /// or in a column that hugs, whose height is its content's.</summary>
    private static Rect InAStackOf78(Positioned anchored, bool unbounded)
    {
        var stack = new Stack { Width = SizeValue.Fill };
        stack.Add(anchored);
        stack.Add(new Primitives.Box(new BoxStyle { Width = SizeValue.Fill, Height = 78 }));
        if (unbounded) return Layout(stack, 400, float.PositiveInfinity).Children[0].Bounds;

        var column = new Column { Width = SizeValue.Fill };
        column.Add(stack);
        return Layout(column).Children[0].Children[0].Bounds;
    }

    /// <summary>A shift moves the child by fractions of its own size, and its room is the same.</summary>
    [Fact]
    public void UnderAShift_TheRoomIsTheSame()
    {
        var stack = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
        stack.Add(new Positioned(Filling(), top: 100, start: 10, end: 20, bottom: 121) { ShiftY = -0.1f });

        Layout(stack).Children[0].Bounds.Should().Be(new Rect(10, 50, 370, 500));
    }

    /// <summary>What does not fill keeps its content's height between a top and a bottom, and its own size when it has
    /// one, a component's included.</summary>
    [Fact]
    public void WhatDoesNotFill_KeepsItsOwnHeight()
    {
        var stack = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
        stack.Add(new Positioned(new Badge(3), top: 12, start: 12, bottom: 72));
        stack.Add(new Positioned(new Primitives.Box(new BoxStyle { Width = 20, Height = 900 }), top: 12, start: 12, bottom: 72));

        var laid = Layout(stack);

        laid.Children[0].Bounds.Height.Should().BeInRange(1, 40, "a badge is as tall as its number");
        laid.Children[1].Bounds.Height.Should().Be(900, "a height of its own is kept past the anchor, as CSS keeps it");
    }

    /// <summary>A theme or a direction around a child is no box of its own, on the web an attribute of the child's
    /// element, so the size the child declares is the size of both: a stretch leaves it.</summary>
    [Fact]
    public void AValueForASubtree_TakesTheSizeItsChildDeclares()
    {
        var row = new Row { Cross = CrossAlign.Stretch, Width = SizeValue.Fill, Height = 100 };
        row.Add(new Theme(PhotonTheme.Instance, new Primitives.Box(new BoxStyle { Width = 30, Height = 20 })));
        row.Add(new Directionality(TextDirection.LeftToRight, new Primitives.Box(new BoxStyle { Width = 30, Height = 20 })));

        Layout(row).Children.Select(child => child.Bounds.Height).Should().Equal(20f, 20f);
    }
}
