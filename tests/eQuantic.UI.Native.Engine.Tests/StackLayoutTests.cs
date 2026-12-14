using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Engine.Tests.Golden;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>Spec A3 geometry + the badge-overlay golden (Stack + Positioned(top −4, end −4)).</summary>
public class StackLayoutTests
{
    private static LayoutNode Layout(VisualNode root, float w = 200, float h = 200) =>
        LayoutEngine.Layout(root, w, h, new LayoutContext(PhotonTheme.Instance, new ApproximateTextMeasurer()));

    /// <summary>
    /// The cell IS the stack's available space — the contract the web's grid keeps. A stack with a
    /// height of its own hands it to a Fill child whatever the parent said: under an unbounded axis
    /// (a scroll view's) and under an indeterminate one (a hugging column's) alike. Before this, a
    /// Fill canvas inside a 240dp stack measured ZERO there, and a chart drew nothing on Photon.
    /// </summary>
    [Fact]
    public void AFillChild_TakesTheStacksOwnBox_WhateverTheParentOffers()
    {
        var unbounded = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fixed(240) };
        unbounded.Add(new Canvas(_ => { }, SizeValue.Fill, SizeValue.Fill));
        var under = Layout(unbounded, 300, float.PositiveInfinity);
        under.Children[0].Bounds.Height.Should().Be(240, "the stack's own height, not the unbounded axis");
        under.Children[0].Bounds.Width.Should().Be(300);

        var hugging = new Column();
        var inside = new Stack { Width = SizeValue.Fixed(120), Height = SizeValue.Fixed(80) };
        inside.Add(new Primitives.Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill }));
        hugging.Add(inside);
        var box = Layout(hugging, 200, 200).Children[0].Children[0];
        box.Bounds.Width.Should().Be(120, "an explicit axis is determinate for the children");
        box.Bounds.Height.Should().Be(80);
    }

    [Fact]
    public void SizesToTheLargestNonPositionedChild()
    {
        var stack = new Stack();
        stack.Add(new Primitives.Box(new BoxStyle { Width = 40, Height = 40 }));
        stack.Add(new Primitives.Box(new BoxStyle { Width = 24, Height = 24 }));
        stack.Add(new Positioned(new Primitives.Box(new BoxStyle { Width = 100, Height = 8 }), top: 0));

        var node = Layout(stack);
        node.Bounds.Width.Should().Be(40, "positioned children never size the stack");
        node.Bounds.Height.Should().Be(40);
    }

    [Fact]
    public void PositionedAnchors_WithSignedOffsets()
    {
        var stack = new Stack();
        stack.Add(new Primitives.Box(new BoxStyle { Width = 40, Height = 40 }));
        stack.Add(new Positioned(new Primitives.Box(new BoxStyle { Width = 16, Height = 16 }), top: -4, end: -4));

        var node = Layout(stack);
        var badge = node.Children[1];
        badge.Bounds.X.Should().Be(40 - 16 + 4, "end −4 overhangs the frame");
        badge.Bounds.Y.Should().Be(-4);
    }

    /// <summary>
    /// An edge is a point plus a fraction of the stack, and the shift a fraction of the child: a
    /// 100 × 30 tooltip at 50% / 25% − 16 of a 400 × 800 stack, centred above its anchor, lands at
    /// (150, 154) — what the web's `left: 50%; top: calc(25% - 16px); translate(-50%, -100%)` draws.
    /// </summary>
    [Fact]
    public void FractionsOfTheStackAndAShiftOfTheChild_PlaceAsTheWebDoes()
    {
        var stack = new Stack { Width = SizeValue.Fixed(400), Height = SizeValue.Fixed(800) };
        stack.Add(new Positioned(new Primitives.Box(new BoxStyle { Width = 100, Height = 30 }), top: -16)
        {
            StartFraction = 0.5f,
            TopFraction = 0.25f,
            ShiftX = -0.5f,
            ShiftY = -1f,
        });

        var tip = Layout(stack).Children[0];

        tip.Bounds.X.Should().Be(150);
        tip.Bounds.Y.Should().Be(154);
    }

    /// <summary>An end fraction measures from the stack's end edge: 10% of 400 leaves a 40 × 20
    /// child's right edge 40 from the stack's, at x = 320.</summary>
    [Fact]
    public void AnEndFraction_MeasuresFromTheEndEdge()
    {
        var stack = new Stack { Width = SizeValue.Fixed(400), Height = SizeValue.Fixed(800) };
        stack.Add(new Positioned(new Primitives.Box(new BoxStyle { Width = 40, Height = 20 })) { EndFraction = 0.1f });

        Layout(stack).Children[0].Bounds.X.Should().Be(320);
    }

    /// <summary>
    /// A child that fills, anchored on one side, fills to the opposite edge: in a 400dp stack it is
    /// 200 wide at 50% and 300 wide at 100dp, as the web's `left; right: 0` draws it (#648 review).
    /// </summary>
    [Theory]
    [InlineData(null, 0.5f, 200f, 200f)]
    [InlineData(100f, null, 100f, 300f)]
    public void AFillingChildAnchoredOnOneSide_FillsToTheOppositeEdge(float? start, float? fraction, float x, float width)
    {
        var stack = new Stack { Width = SizeValue.Fixed(400), Height = SizeValue.Fixed(100) };
        stack.Add(new Positioned(new Primitives.Box(new BoxStyle { Width = SizeValue.Fill, Height = 20 }), start: start)
        {
            StartFraction = fraction,
        });

        var child = Layout(stack).Children[0];

        child.Bounds.X.Should().Be(x);
        child.Bounds.Width.Should().Be(width);
    }

    /// <summary>
    /// The same through a component that builds the Positioned: the contract is the parent's, and
    /// the web resolves it through the component too (#648 review).
    /// </summary>
    [Fact]
    public void AFillingChildPositionedByAComponent_FillsToTheOppositeEdge()
    {
        var stack = new Stack { Width = SizeValue.Fixed(400), Height = SizeValue.Fixed(100) };
        stack.Add(new HalfwayBar());

        var child = Layout(stack).Children[0];

        child.Bounds.X.Should().Be(200);
        child.Bounds.Width.Should().Be(200);
    }

    private sealed class HalfwayBar : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) =>
            new Positioned(new Primitives.Box(new BoxStyle { Width = SizeValue.Fill, Height = 20 })) { StartFraction = 0.5f };
    }

    /// <summary>
    /// A stack that sizes from its content has edges too, once that content is measured: a child
    /// that fills, anchored top and bottom, spans the height its flow sibling gave the stack, as the
    /// web's absolute box spans its grid and Flutter's positioned child spans its stack. Measured
    /// beside the flow instead, it took the room it was offered and stood its content's height at
    /// the top: the Wallet's "Dispute" action was a 40dp strip on a 78dp row, on Android and macOS.
    /// </summary>
    [Fact]
    public void AFillingChildAnchoredOnBothSides_SpansAStackThatSizesFromItsContent()
    {
        var stack = new Stack { Width = SizeValue.Fill };
        stack.Add(new Positioned(new Primitives.Box(new BoxStyle { Width = 96, Height = SizeValue.Fill }),
            top: 0, bottom: 0, end: 0));
        stack.Add(new Primitives.Box(new BoxStyle { Width = SizeValue.Fill, Height = 78 }));

        var laid = Layout(stack, 400, float.PositiveInfinity);

        laid.Bounds.Height.Should().Be(78, "the flow child sizes the stack");
        laid.Children[0].Bounds.Should().Be(new Rect(304, 0, 96, 78),
            "the action spans the stack's height, pinned to its end");
    }

    /// <summary>The same when a component builds the Positioned: it is placed with the others, once
    /// the stack knows its size.</summary>
    [Fact]
    public void AFillingChildPositionedByAComponent_SpansAStackThatSizesFromItsContent()
    {
        var stack = new Stack { Width = SizeValue.Fill };
        stack.Add(new EndStrip());
        stack.Add(new Primitives.Box(new BoxStyle { Width = SizeValue.Fill, Height = 64 }));

        var laid = Layout(stack, 300, float.PositiveInfinity);

        laid.Children[0].Bounds.Should().Be(new Rect(250, 0, 50, 64));
    }

    private sealed class EndStrip : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) =>
            new Positioned(new Primitives.Box(new BoxStyle { Width = 50, Height = SizeValue.Fill }), top: 0, bottom: 0, end: 0);
    }

    /// <summary>
    /// A box anchored at both the start and the end takes the room between them, as the web's block
    /// takes the width of an anchor pinned at both insets (#2125). The week's hour line, a box with a
    /// height and no width, was missing from every day on Photon while the browser drew it across
    /// the day, and the outline of where an event would land was its two borders and nothing between.
    /// </summary>
    [Fact]
    public void ABoxAnchoredAtBothEdges_SpansThem_AsTheWebsBlockDoes()
    {
        var day = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fixed(320) };
        day.Add(new Positioned(new Primitives.Box(new BoxStyle { Height = 1, Background = new ColorToken(Color.Black) }),
            top: 40, start: 0, end: 0));
        day.Add(new Positioned(new Primitives.Box(new BoxStyle { Height = 60, BorderWidth = 2, BorderColor = new ColorToken(Color.Black) }),
            top: 80, start: 2, end: 2));

        var laid = Layout(day, 128, 400);

        laid.Children[0].Bounds.Should().Be(new Rect(0, 40, 128, 1), "the line spans its day");
        laid.Children[1].Bounds.Should().Be(new Rect(2, 80, 124, 60), "the outline spans the room its insets leave");
    }

    /// <summary>
    /// The stretch is a block's, as on the web: the height is not stretched between a top and a
    /// bottom anchor, an inline boundary stops the width, under a shift the child keeps its own width,
    /// as the web's <c>fit-content</c> wrapper keeps it, and a box with a width of its own keeps it at
    /// the start, as a block with a width does in its anchor.
    /// </summary>
    [Fact]
    public void ABoxAnchoredAtBothEdges_StretchesOnlyAsABlockDoes()
    {
        var stack = new Stack { Width = SizeValue.Fixed(200), Height = SizeValue.Fixed(200) };
        stack.Add(new Positioned(new Primitives.Box(new BoxStyle { Width = 30 }), top: 10, bottom: 10, start: 0));
        stack.Add(new Positioned(new Pressable(new Primitives.Box(new BoxStyle { Height = 20 }), () => { }),
            top: 0, start: 0, end: 0));
        stack.Add(new Positioned(new Primitives.Box(new BoxStyle { Height = 20 }), top: 0, start: 0, end: 0)
        {
            ShiftY = -0.5f,
        });
        stack.Add(new Positioned(new Primitives.Box(new BoxStyle { Width = 40, Height = 20 }), top: 0, start: 16, end: 16));

        var laid = Layout(stack);

        laid.Children[0].Bounds.Height.Should().Be(0, "a block's height is its content's, between a top and a bottom");
        laid.Children[1].Bounds.Width.Should().Be(0, "a pressable is a button, an inline boundary the block stretch stops at");
        laid.Children[2].Bounds.Width.Should().Be(0, "under a shift the child keeps its own width");
        laid.Children[3].Bounds.Should().Be(new Rect(16, 0, 40, 20), "a width of its own wins, at the start");
    }

    /// <summary>The component the defect was seen in: its action is as tall as its row.</summary>
    [Fact]
    public void ASwipeableRowsAction_IsAsTallAsItsRow()
    {
        var row = new SwipeableRow(new Primitives.Box(new BoxStyle { Width = SizeValue.Fill, Height = 78 }),
            "Dispute", new Icon(Icons.Warning));

        var laid = Layout(row, 390, float.PositiveInfinity);
        var stack = Find(laid, node => node.Source is Stack)!;
        var action = stack.Children[0];

        stack.Bounds.Height.Should().Be(78);
        action.Bounds.Height.Should().Be(78, "the action fills the row it sits behind, as the web draws it");
        action.Bounds.Width.Should().Be(PhotonTheme.Instance.List!.SwipeActionWidth!.Value);
    }

    private static LayoutNode? Find(LayoutNode node, Func<LayoutNode, bool> match)
    {
        if (match(node)) return node;
        foreach (var child in node.Children)
            if (Find(child, match) is { } found) return found;
        return null;
    }

    [Fact]
    public void CenterAlignment_CentersNonPositionedChildren()
    {
        var stack = new Stack(Alignment.Center) { Width = SizeValue.Fixed(100), Height = SizeValue.Fixed(100) };
        stack.Add(new Primitives.Box(new BoxStyle { Width = 20, Height = 20 }));

        var child = Layout(stack).Children[0];
        child.Bounds.X.Should().Be(40);
        child.Bounds.Y.Should().Be(40);
    }

    [Fact]
    public void BadgeOverlay_Golden()
    {
        var stack = new Stack();
        stack.Add(new Avatar("AB", SizeVariant.XLarge, name: "Ana Beatriz") { Status = PresenceStatus.Online });
        stack.Add(new Positioned(new Badge(3) { Ring = true }, top: -4, end: -4));

        var root = new Primitives.Box(new BoxStyle { Padding = EdgeInsets.All(Space.S4) }, stack);
        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(96, 96);
        var host = new PhotonHost(root, PhotonTheme.Instance, ThemeMode.Dark, 96, 96);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        backend.Render(builder.Build(), surface);
        GoldenImage.Match(surface, "stack-badge-overlay");
    }
}
