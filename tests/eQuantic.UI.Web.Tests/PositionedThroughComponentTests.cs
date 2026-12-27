using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A <c>Positioned</c> that comes out of a COMPONENT still positions.
/// <para>
/// It is a contract with the parent — like a flex weight, it means nothing anywhere else — and both
/// realizers asked <c>child is Positioned</c>, which a component wrapping one does not satisfy. The
/// child then degraded to the ordinary flow: a corner button rendered ABOVE the slab it belonged
/// to, hard against the left edge, silently. A button in the wrong place is worse than no button.
/// </para>
/// </summary>
public class PositionedThroughComponentTests
{
    private sealed class CornerAction : Primitives.StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) =>
            new Positioned(new Primitives.Box(new BoxStyle { Width = 32, Height = 32 }), top: 0, end: 0);
    }

    private static string Css(VisualNode node)
    {
        var sink = new StyleSink();
        WebRealizer.Lower(node, PhotonTheme.Instance, TypeScale.None, sink);
        return sink.Css;
    }

    private static Stack WithCorner(VisualNode corner)
    {
        var stack = new Stack();
        stack.Add(new Primitives.Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Background = PhotonTheme.Instance.Surface,
        }, new Text("code", TypeRole.BodyM)));
        stack.Add(corner);
        return stack;
    }

    [Fact]
    public void AComponentReturningPositioned_IsStillPositioned()
    {
        Css(WithCorner(new CornerAction())).Should().Contain("position:absolute");
    }

    /// <summary>The direct form was never broken — this is what the component form has to match.</summary>
    [Fact]
    public void ItMatchesTheDirectForm()
    {
        var direct = new Positioned(new Primitives.Box(new BoxStyle { Width = 32, Height = 32 }), top: 0, end: 0);

        Css(WithCorner(new CornerAction())).Should().Contain("position:absolute");
        Css(WithCorner(direct)).Should().Contain("position:absolute");
    }

    /// <summary>
    /// The chain may be LONGER than the loop that used to resolve it. `ResolveForPositioning` walked
    /// at most eight hops and then gave up, handing back a still-unresolved component — whose
    /// `Positioned` was never seen, so the corner button silently rejoined the flow, which is the
    /// exact defect this file exists for, one composition deeper. It recurses through the component
    /// boundary now, and stops at the boundary's own bound rather than at a hop count of its own.
    /// </summary>
    [Fact]
    public void APositionedBehindALongChainOfComponents_StillPositions()
    {
        Css(WithCorner(new WrappedCorner(depth: 10))).Should().Contain("position:absolute");
    }

    private sealed class WrappedCorner(int depth) : Primitives.StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) =>
            depth <= 0 ? new CornerAction() : new WrappedCorner(depth - 1);
    }
}

/// <summary>
/// A positioned child that FILLS spans its stack, instead of shrink-wrapping to its content.
/// <para>
/// An absolutely-positioned box with one edge shrink-wraps; with two it spans between them. Native
/// measures a positioned child against the stack's full extent, so the same tree came out 768 wide
/// there and 64 here — a corner row whose Spacer had nothing to push against, so the button landed
/// at the top LEFT, on top of the first line of code.
/// </para>
/// </summary>
public class PositionedSpanTests
{
    private static string Css(VisualNode node)
    {
        var sink = new StyleSink();
        WebRealizer.Lower(node, PhotonTheme.Instance, TypeScale.None, sink);
        return sink.Css;
    }

    private static Stack Corner(VisualNode child)
    {
        var stack = new Stack { Width = SizeValue.Fill };
        stack.Add(new Primitives.Box(new BoxStyle { Width = SizeValue.Fill, Height = 100 }));
        stack.Add(new Positioned(child, top: 0, end: 0));
        return stack;
    }

    private static Row FillingRow()
    {
        var row = new Row(gap: 0) { Width = SizeValue.Fill };
        row.Add(new Spacer(1));
        row.Add(new Primitives.Box(new BoxStyle { Width = 32, Height = 32 }));
        return row;
    }

    [Fact]
    public void AFillingChild_SpansBetweenBothEdges()
    {
        var css = Css(Corner(FillingRow()));

        css.Should().Contain("inset-inline-start:0", "the opposite edge is what gives it a definite width");
        css.Should().Contain("inset-inline-end:0");
    }

    /// <summary>A child that does NOT fill still shrink-wraps — pinning both edges on a plain badge
    /// would stretch it across the slab.</summary>
    [Fact]
    public void AHuggingChild_StaysWhereItWasPut()
    {
        var css = Css(Corner(new Primitives.Box(new BoxStyle { Width = 32, Height = 32 })));

        css.Should().NotContain("inset-inline-start:0");
    }

    /// <summary>Both edges given explicitly is the author saying it already — nothing to infer.</summary>
    [Fact]
    public void BothEdgesGiven_AreLeftAlone()
    {
        var stack = new Stack { Width = SizeValue.Fill };
        stack.Add(new Positioned(FillingRow(), top: 0, start: 8, end: 8));

        Css(stack).Should().Contain("inset-inline-start:8px").And.Contain("inset-inline-end:8px");
    }

    /// <summary>
    /// An edge is a point, a fraction of the stack, or both added; the shift is a fraction of the
    /// child's own box — a tooltip centred 16 above a point at 50% / 25% of a map.
    /// </summary>
    [Fact]
    public void FractionsOfTheStackAndAShiftOfTheChild_LowerToPercentagesCalcAndATranslate()
    {
        var stack = new Stack { Width = SizeValue.Fill };
        stack.Add(new Positioned(new Primitives.Box(new BoxStyle { Width = 100, Height = 30 }), top: -16)
        {
            StartFraction = 0.5f,
            TopFraction = 0.25f,
            ShiftX = -0.5f,
            ShiftY = -1f,
        });

        Css(stack).Should().Contain("inset-inline-start:50%")
            .And.Contain("top:calc(25% - 16px)")
            .And.Contain("transform:translate(calc(var(--eq-inline, 1) * -50%), -100%)");
    }

    /// <summary>
    /// A drawing at its parent's width fills, through a pressable too: its anchor pins the opposite
    /// edge, so `width: 100%` is the room between the two (the TS `fills` twin, #648 review).
    /// </summary>
    [Fact]
    public void AFillingDrawing_ThroughAPressable_PinsTheOppositeEdge()
    {
        var art = new VectorDrawing(0, 0, 10, 10, [new VectorShape("M0 0L10 0L10 10Z", VectorPaint.Solid(Color.FromRgb(0, 0, 0)))]);
        var stack = new Stack { Width = SizeValue.Fill };
        stack.Add(new Positioned(new Pressable(new Drawing(art, SizeValue.Fill), () => { })) { StartFraction = 0.5f });

        var css = Css(stack);
        css.Should().Contain("inset-inline-start:50%").And.Contain("inset-inline-end:0");
    }

    /// <summary>
    /// Both edges stretch the anchor around a child that does not fill, so the shift goes on a
    /// child-sized wrapper: -0.5 is half the child, as Photon moves it (#648 review).
    /// </summary>
    [Fact]
    public void AShiftInAStretchedAnchor_MovesByTheChild()
    {
        var stack = new Stack { Width = SizeValue.Fill };
        stack.Add(new Positioned(new Primitives.Box(new BoxStyle { Width = 100, Height = 30 }), start: 10, end: 10) { ShiftX = -0.5f });

        var css = Css(stack);
        css.Should().Contain("width:fit-content").And.Contain("transform:translate(calc(var(--eq-inline, 1) * -50%), 0)");
    }

    /// <summary>A fraction alone on the end edge, and no shift means no transform.</summary>
    [Fact]
    public void AnEndFractionAlone_IsAPercentage_AndNoShiftIsNoTransform()
    {
        var stack = new Stack { Width = SizeValue.Fill };
        stack.Add(new Positioned(new Primitives.Box(new BoxStyle { Width = 40, Height = 20 })) { EndFraction = 0.1f });

        var css = Css(stack);
        css.Should().Contain("inset-inline-end:10%");
        css.Should().NotContain("translate(");
    }
}
