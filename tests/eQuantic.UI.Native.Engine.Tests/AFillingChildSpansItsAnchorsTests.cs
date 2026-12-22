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

    /// <summary>The room is the stack's to decide, also where the stack sizes from its content: a component that fills
    /// spans what the flow gave it, less its anchors.</summary>
    [Fact]
    public void InAStackThatSizesFromItsContent_AComponentSpansWhatTheFlowGaveIt()
    {
        var stack = new Stack { Width = SizeValue.Fill };
        stack.Add(new Positioned(new Panel(), top: 4, start: 10, end: 20, bottom: 6));
        stack.Add(new Primitives.Box(new BoxStyle { Width = SizeValue.Fill, Height = 78 }));

        Layout(stack, 400, float.PositiveInfinity).Children[0].Bounds.Should().Be(new Rect(10, 4, 370, 68));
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
}
