using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Framework;

/// <summary>The nodes that hold others and decide where they land: a box and its padding, a
/// stack's layers, a grid's tracks, a scroller's content, and the host's own insets.</summary>
internal sealed partial class MeasureVisitor
{
    /// <summary>
    /// Insets from the HOST (notch, status bar, home indicator) plus the caller's own padding. The
    /// host reports them; on a desktop window they are zero, which is the correct answer there.
    /// </summary>
    private LayoutNode MeasureSafeArea(SafeArea safeArea, LayoutConstraints constraints,
        LayoutContext ctx, Element? at)
    {
        var (maxW, maxH) = (constraints.MaxWidth, constraints.MaxHeight);
        var host = ctx.SafeAreaInsets;
        var top = (safeArea.Edges.HasFlag(SafeEdges.Top) ? host.Top : 0) + safeArea.Extra.Top;
        var bottom = (safeArea.Edges.HasFlag(SafeEdges.Bottom) ? host.Bottom : 0) + safeArea.Extra.Bottom;
        var start = (safeArea.Edges.HasFlag(SafeEdges.Start) ? host.Start : 0) + safeArea.Extra.Start;
        var end = (safeArea.Edges.HasFlag(SafeEdges.End) ? host.End : 0) + safeArea.Extra.End;
        // The window controls' corner is HORIZONTAL room only: the toolbar that asks for it IS the
        // strip they float over, so their height is its height, not a margin above it.
        if (safeArea.Edges.HasFlag(SafeEdges.WindowControls))
        {
            start += ctx.WindowControlsInsets.Start;
            end += ctx.WindowControlsInsets.End;
        }

        // Transparent to stretch, like every wrapper: the system's margins shrink the box, they
        // do not change who decides the size.
        var child = Measure(safeArea.Child, constraints.WithMax(
            MathF.Max(0, maxW - start - end), MathF.Max(0, maxH - top - bottom)), ctx, at?.ChildAt(0));
        child.Bounds = child.Bounds with { X = start, Y = top };

        var node = ctx.Node(safeArea,
            new Rect(0, 0, child.Bounds.Width + start + end, child.Bounds.Height + top + bottom));
        node.Adopt(child);
        return node;
    }

    /// <summary>Spec A3: sizes to the largest NON-positioned child (explicit Width/Height override);
    /// non-positioned children align by <see cref="Stack.Align"/>; Positioned children anchor to the
    /// resolved frame with signed offsets (unset axes fall back to the alignment). Paint order is
    /// child order — the LayoutNode children keep it.</summary>
    private LayoutNode MeasureStack(Stack stack, LayoutConstraints constraints, LayoutContext ctx, Element? at)
    {
        var (maxW, maxH) = (constraints.MaxWidth, constraints.MaxHeight);
        var result = ctx.Node(stack);
        // The cell IS the stack's available space — the contract the web's grid keeps (LowerStack):
        // a Fill child covers a stack that has a size of its own. Measured against the INCOMING
        // constraints instead, a Fill canvas under a scroll view's unbounded axis measured zero
        // inside a stack standing 240dp tall — the first chart drew nothing on Photon while the
        // browser drew it. An explicit axis decides for the children, and is determinate for them
        // whatever the parent said; the other axes pass the question through unchanged.
        var childMaxW = stack.Width.Kind == SizeKind.Fixed ? stack.Width.Value : maxW;
        var childMaxH = stack.Height.Kind == SizeKind.Fixed ? stack.Height.Value : maxH;
        var outerIndeterminateW = constraints.Width.Indeterminate;
        var outerIndeterminateH = constraints.Height.Indeterminate;
        // An explicit axis DECIDES for the children and is determinate for them whatever the parent
        // said; the other axes pass the question through unchanged. Computed for the child's own
        // constraint rather than written onto the context and undone afterwards.
        var stackIndetW = stack.Width.Kind != SizeKind.Fixed && outerIndeterminateW;
        var stackIndetH = stack.Height.Kind != SizeKind.Fixed && outerIndeterminateH;
        var contentW = 0f;
        var contentH = 0f;
        // A hugging axis a FLEX line stretches is the line's, as the web's grid is when its flex item
        // stretches (#1158): it was the content's, and the line moved the bounds after the children had
        // been aligned in the smaller box, so a centred child stood at the corner. A block stretch stays
        // the content's, as a box's stretch reaches no grid on the web.
        var stretchedW = stack.Width.Kind == SizeKind.Hug && FlexStretched(constraints.Width);
        var stretchedH = stack.Height.Kind == SizeKind.Hug && FlexStretched(constraints.Height);
        // The stack's own extent where it is known before its children are: the box a positioned
        // child's fractions are of, and the room a filling one is measured against.
        float? knownW = stack.Width.Kind == SizeKind.Fixed ? stack.Width.Value
            : (stack.Width.Kind == SizeKind.Fill || stretchedW) && !float.IsPositiveInfinity(maxW) ? maxW : null;
        float? knownH = stack.Height.Kind == SizeKind.Fixed ? stack.Height.Value
            : (stack.Height.Kind == SizeKind.Fill || stretchedH) && !float.IsPositiveInfinity(maxH) ? maxH : null;

        // The children in the flow first: they decide the stack's size, and a positioned child is
        // measured against that size, as the web's absolute box is against its grid and Flutter's
        // positioned child is against its stack. Measured beside them instead, a filling child
        // anchored top and bottom in a stack that sizes from its content had no edge to fill to,
        // and a swipeable row's action stood its label's height at the top of a taller row.
        var measuredChildren = new LayoutNode[stack.Children.Count];
        // Made by the first child that is anchored. A stack that holds none, a page's stack of open layers, would
        // pay for each of its children in every frame.
        (Positioned? Node, Element? At)[]? anchors = null;
        for (var stackIndex = 0; stackIndex < stack.Children.Count; stackIndex++)
        {
            var child = stack.Children[stackIndex];
            // A component that builds a Positioned is one, and is placed with the others that are.
            var (built, builtAt) = BuiltAt(child, at?.ChildAt(stackIndex), ctx);
            if (built is Positioned positioned)
            {
                anchors ??= new (Positioned? Node, Element? At)[stack.Children.Count];
                anchors[stackIndex] = (positioned, builtAt);
                continue;
            }
            var measured = Measure(
                child,
                constraints.ForChild(childMaxW, childMaxH).DecidedByContent(stackIndetW, stackIndetH),
                ctx, at?.ChildAt(stackIndex));
            measuredChildren[stackIndex] = measured;
            contentW = MathF.Max(contentW, measured.Bounds.Width);
            contentH = MathF.Max(contentH, measured.Bounds.Height);
        }

        var width = ResolveSelf(stack.Width, maxW, contentW, stretched: stretchedW);
        var height = ResolveSelf(stack.Height, maxH, contentH, stretched: stretchedH);
        result.Bounds = new Rect(0, 0, width, height);

        // The stack's extent is known now, whatever decided it, and a positioned child is offered the
        // room its anchors leave in it, once: what it is comes from what was built, so nothing is measured
        // to find out. Measured first to be asked, a builder inside a component was told a height with no
        // end, and then another, in every frame, and each level of stacks doubled the ones inside it.
        for (var stackIndex = 0; anchors is not null && stackIndex < anchors.Length; stackIndex++)
        {
            var (anchored, anchoredAt) = anchors[stackIndex];
            if (anchored is null) continue;
            var room = PositionedRoom(anchored, childMaxW, childMaxH, knownW ?? width, knownH ?? height);

            // An axis it spans is decided by the stack now, whatever the parent left open, for what FILLS
            // it: a row's action under a hugging box filled nothing while that axis still read as the
            // content's. What hugs is its content's size, as an auto-sized box is in the web's anchor: a
            // hugging column has no height to share with a Flexible, nor does a tight room take one from it.
            // A scroller stops at the far anchor whatever it says of its height, since what it holds is what
            // runs past it.
            var sized = SizedAs(anchored.Child, anchoredAt?.ChildAt(0), ctx);
            var hugsW = DeclaredSize.KindOf(sized, horizontal: true) != SizeKind.Fill && !room.BlockWidth;
            var hugsH = sized is not ScrollView && DeclaredSize.KindOf(sized, horizontal: false) != SizeKind.Fill;
            measuredChildren[stackIndex] = Measure(
                stack.Children[stackIndex],
                constraints.ForChild(room.Width, room.SpansHeight && hugsH ? childMaxH : room.Height)
                    .DecidedByContent(room.SpansWidth ? hugsW : stackIndetW, room.SpansHeight ? hugsH : stackIndetH)
                    .Stretched(room.BlockWidth ? StretchKind.Block : StretchKind.None, StretchKind.None),
                ctx, at?.ChildAt(stackIndex));
        }
        result.AdoptAll(measuredChildren);

        for (var i = 0; i < stack.Children.Count; i++)
        {
            var measured = result.Children[i];
            var cw = measured.Bounds.Width;
            var ch = measured.Bounds.Height;
            var (alignX, alignY) = AlignOffset(stack.Align, width - cw, height - ch);

            if (anchors?[i].Node is { } positioned)
            {
                // An edge is its point offset plus its fraction of the stack, the web's
                // `calc(30% - 16px)`; then the shift moves the child by fractions of its OWN size,
                // the web's `translate(-50%, -100%)`. Applied to the laid-out position, so the hit
                // region follows the drawn box as it does under a CSS transform.
                var x = positioned.AnchorsStart
                    ? (positioned.Start ?? 0) + (positioned.StartFraction ?? 0) * width
                    : positioned.AnchorsEnd
                        ? width - cw - ((positioned.End ?? 0) + (positioned.EndFraction ?? 0) * width)
                        : alignX;
                var y = positioned.AnchorsTop
                    ? (positioned.Top ?? 0) + (positioned.TopFraction ?? 0) * height
                    : positioned.AnchorsBottom
                        ? height - ch - ((positioned.Bottom ?? 0) + (positioned.BottomFraction ?? 0) * height)
                        : alignY;
                measured.Bounds = measured.Bounds with
                {
                    X = x + positioned.ShiftX * cw,
                    Y = y + positioned.ShiftY * ch,
                };
            }
            else
            {
                measured.Bounds = measured.Bounds with { X = alignX, Y = alignY };
            }
        }

        // Spec S7 z-order: children paint (and hit-test, topmost-last) in Layer order — a stable
        // sort keeps declaration order for equal values (flow order = the painter's default).
        if (anchors is not null && AnyLayered(anchors))
        {
            var ordered = new List<(LayoutNode Node, int Z, int I)>(result.Children.Count);
            for (var i = 0; i < result.Children.Count; i++)
                ordered.Add((result.Children[i], anchors[i].Node?.Layer ?? 0, i));
            ordered.Sort((a, b) => a.Z != b.Z ? a.Z.CompareTo(b.Z) : a.I.CompareTo(b.I));

            var sorted = new LayoutNode[ordered.Count];
            for (var i = 0; i < ordered.Count; i++) sorted[i] = ordered[i].Node;
            result.ReleaseChildren();
            result.AdoptAll(sorted);
        }

        return result;
    }

    /// <summary>Whether a flex line, or a grid's cell, decided this axis for the node: a stack and a grid take that size,
    /// as the web's grid does in its flex item.</summary>
    private static bool FlexStretched(AxisConstraint axis) =>
        axis.Stretch == StretchKind.Flex && !axis.Indeterminate && !axis.IsUnbounded;

    /// <summary>Whether any child asked for a layer — the cheap question, asked before the sort that
    /// answering it would otherwise pay for on every Stack in the tree.</summary>
    private static bool AnyLayered((Positioned? Node, Element? At)[] anchors)
    {
        foreach (var (node, _) in anchors)
            if (node is { Layer: not 0 }) return true;
        return false;
    }

    /// <summary>Spec A6: the child lays out UNBOUNDED on the scroll axis (bounded content measures its
    /// natural extent) and is offset by the programmatic scroll position; the viewport itself resolves
    /// explicit &gt; Fill &gt; hug-the-child (capped by the available space). Clipping happens at the
    /// realizer via the engine clip primitive.</summary>
    private LayoutNode MeasureScrollView(ScrollView scroll, LayoutConstraints constraints, LayoutContext ctx, Element? at)
    {
        var (maxW, maxH) = (constraints.MaxWidth, constraints.MaxHeight);
        var result = ctx.Node(scroll);
        var horizontal = scroll.Axis == ScrollAxis.Horizontal;

        var forChild = constraints.ForChild(
            horizontal ? float.PositiveInfinity : maxW,
            horizontal ? maxH : float.PositiveInfinity);
        // What the scroller shows of its axis, for a table inside that fills an axis it left
        // unbounded: its own fixed extent, or the room it has. Unbounded too, it passes on the
        // extent the scroller around IT showed.
        var shown = horizontal ? maxW : maxH;
        var declared = horizontal ? scroll.Width : scroll.Height;
        if (declared.Kind == SizeKind.Fixed) shown = MathF.Min(declared.Value, shown);
        if (float.IsFinite(shown))
            forChild = horizontal
                ? forChild with { Width = forChild.Width with { Visible = shown } }
                : forChild with { Height = forChild.Height with { Visible = shown } };
        // A table that takes this scroller's extent ends where the scroller's visible part ends, from where
        // it starts in the content: measured again, once, when one started elsewhere than assumed (#1006).
        var taking = OpenTaking(horizontal);
        // Whether the content stands under a scrolled view (#506), for a box its header's scrolled look sizes (#2569). Taken
        // from where the view was scrolled to, before the content is measured and its range known.
        var states = ctx.States;
        var outerScrolled = states?.SurfaceScrolled ?? false;
        if (states is not null)
            states.SurfaceScrolled = !horizontal && (ScrollClock.OffsetOf(at) ?? scroll.Offset) > Pinned.ScrolledThreshold;
        var stated = StatedWidth();
        if (stated is { } known) forChild = forChild with { Width = FilledTo(forChild.Width, known) };
        var child = Measure(scroll.Child, forChild, ctx, at?.ChildAt(0));
        if (StartedElsewhere(taking, child)) child = Measure(scroll.Child, forChild, ctx, at?.ChildAt(0));

        var width = WidthOver(child.Bounds.Width);
        var height = HeightOver(child);
        if (scroll.FillViewport)
        {
            child = FillViewport(scroll, child, forChild, width, height, ctx, at);
            // Content that took the viewport's width wraps less than it did with none, so it can be shorter.
            height = HeightOver(child);
        }
        CloseTaking(taking);
        result.Adopt(child);
        result.Bounds = new Rect(0, 0, width, height);

        // Content that stated its width keeps it, and what runs past it, an automatic column of a grid say, is
        // reached by scrolling further, as a browser's scroll area takes in what overflows its content.
        var extent = !horizontal ? child.Bounds.Height
            : stated is null ? child.Bounds.Width
            : MathF.Max(child.Bounds.Width, FurthestEnd(child));
        var maxOffset = MathF.Max(0, extent - (horizontal ? width : height));
        // Scroll compositor v1: where the view stands is its position's to keep. The node's own Offset is where it STARTS,
        // as Flutter's scroll position takes its pixels from initialScrollOffset and as the web applies it to the element it
        // adopts: read again on every build, a view nobody had scrolled yet moved when an app built it with another Offset
        // (#2641). Read here and written by the paint walk (ScrollClock.Settle), off the node the tree KEEPS: a measure of a
        // frame may be a provisional one (a Flexible's ceiling, a line not wrapped yet, the two rooms a LayoutBuilder is
        // measured in), and one that wrote the axis, the offset or the request it stood by left the next one, and the next
        // frame, a view that had turned, or a request spent on the wrong end. What the content before the offset grew by
        // since the last total (ScrollView.OffsetCorrection, #2067) is read the same way.
        // A tree measured with no elements keeps nothing, so its view stands at its own offset.
        var offset = Math.Clamp(NodeStates.For<ScrollState>(at)?.Standing(scroll) ?? ScrollState.Asked(scroll.Offset), 0, maxOffset);
        result.ScrollRange = maxOffset;
        result.ScrollOffset = offset;
        child.Bounds = child.Bounds with
        {
            X = horizontal ? -offset : 0,
            Y = horizontal ? 0 : -offset,
        };

        // A header's place is the web's sticky, at EVERY offset: one that stands above its Offset (less its
        // CollapseExtent) at rest is drawn there from the first frame, not from the first scroll.
        if (!horizontal)
            PinSticky(child, originY: child.Bounds.Y);
        if (states is not null) states.SurfaceScrolled = outerScrolled;

        return result;

        // The width of content that fills a sideways view and states its least width: the wider of the two, as the
        // web's `width: 100%` and `min-width` are, and both are known before anything is measured. Measured with no
        // bound first, every text of a table with room to spare was measured twice, in every frame (#2722).
        float? StatedWidth() =>
            horizontal && scroll.FillViewport && !constraints.Width.IsUnbounded
            && (scroll.Width.Kind != SizeKind.Hug || constraints.Width.IsStretched)
            && scroll.Child is Box { Style: { Width.Kind: SizeKind.Fill, MinWidth: > 0 } box }
                ? MathF.Max(WidthOver(0), box.MinWidth)
                : null;

        // A hugging axis the parent STRETCHES is the stretched size, as a box's and a row's are, and as
        // the web's `height: 100%` is (#1143). The row used to move the bounds after the scroller had
        // measured its content against its own height, so nothing inside could fill the row.
        float WidthOver(float content)
        {
            var own = ResolveSelf(scroll.Width, maxW, MathF.Min(content, maxW), stretched: constraints.Width.IsStretched);
            // A Flexible's slot caps a scroller's declared width at the slot, the web's `max-width:
            // 100%` (LayoutConstraints.WidthIsACeiling): capped HERE, before the scroll range above is
            // taken from it, so a horizontal scroller scrolls as far as its capped viewport needs.
            return constraints.WidthIsACeiling ? MathF.Min(own, maxW) : own;
        }

        // A view that states no height is as tall as its content, and no taller than its room. One that scrolls
        // sideways cannot show what that room cuts, so in a parent that takes its height from its content it is as
        // tall as the content whatever the room is, which is what the web's `height: 100%` is there (#2722).
        float HeightOver(LayoutNode content) => ResolveSelf(scroll.Height, maxH,
            horizontal && constraints.Height.Indeterminate ? content.Bounds.Height : MathF.Min(content.Bounds.Height, maxH),
            stretched: constraints.Height.IsStretched);
    }

    /// <summary>One axis with its extent decided, and stretched to it: what content that fills a viewport is measured under.</summary>
    private static AxisConstraint FilledTo(AxisConstraint axis, float extent) =>
        axis.WithMax(extent).DecidedByContent(false).Stretched(StretchKind.Flex);

    /// <summary>How far what stands under <paramref name="node"/> reaches across, counted from the node's own start. What a
    /// box, a view or a table's viewport cuts does not count, since it is not drawn there, and neither does what floats
    /// over the window, which no scroll moves.</summary>
    private static float FurthestEnd(LayoutNode node)
    {
        var end = node.Bounds.Width;
        if (node.Source is Box { Style.Clip: true } or ScrollView or TableViewport or Pinned { Float: true }) return end;
        for (var i = 0; i < node.Children.Count; i++)
            end = MathF.Max(end, node.Children[i].Bounds.X + FurthestEnd(node.Children[i]));
        return end;
    }

    /// <summary>
    /// Content that fills its viewport (<see cref="ScrollView.FillViewport"/>, #1143): measured again at the
    /// viewport's size, stretched, on each axis it came out smaller on, so a hugging row takes the viewport's
    /// height and hands it to what it stretches. A size the content states stands, on either axis, as under
    /// any stretch and as the web's flex line keeps it, and so does a cap. Decided here, in the measure that sizes the viewport: a
    /// size reported after the frame and built back lagged one, so a pane that shrank ran its content past
    /// it until the next.
    /// </summary>
    private LayoutNode FillViewport(ScrollView scroll, LayoutNode child, LayoutConstraints forChild,
        float width, float height, LayoutContext ctx, Element? at)
    {
        var shortW = child.Bounds.Width < width - 0.01f;
        var shortH = child.Bounds.Height < height - 0.01f;
        if (!shortW && !shortH) return child;
        var filled = forChild with
        {
            Width = shortW ? FilledTo(forChild.Width, width) : forChild.Width,
            Height = shortH ? FilledTo(forChild.Height, height) : forChild.Height,
        };
        child = Measure(scroll.Child, filled, ctx, at?.ChildAt(0));
        // The arrange half of the stretch, for the one node that cannot take it while it measures: a text
        // sizes itself to its lines, and is given the extent through the wrappers that take its size, as a
        // row's stretch gives it the line's. A container that measured at less than the extent did so for a
        // reason (a cap, a size of its own) and keeps it, with what it holds arranged in it.
        if (TextUnder(child))
        {
            if (shortW) Pin(child, horizontal: true, width);
            if (shortH) Pin(child, horizontal: false, height);
        }
        return child;

        static bool TextUnder(LayoutNode node)
        {
            while (TakesItsChildSize(node)) node = node.Children[0];
            return node.Source is Text;
        }
    }

    /// <summary>Gives an extent to a node measured at less, and to every one under it that is the size of what it holds,
    /// down to the one that sizes them: a control around a text is as tall as the row, and so is what answers its press.</summary>
    private static void Pin(LayoutNode node, bool horizontal, float extent)
    {
        while (true)
        {
            if ((horizontal ? node.Bounds.Width : node.Bounds.Height) < extent)
                node.Bounds = horizontal ? node.Bounds with { Width = extent } : node.Bounds with { Height = extent };
            if (!TakesItsChildSize(node)) return;
            node = node.Children[0];
        }
    }

    /// <summary>What <see cref="SizedBy"/> walks, a component among them, whose node is what it built (#1158): a component
    /// that builds a text is a text to the web's flex line, which lays out the element it built.</summary>
    private static bool TakesItsChildSize(LayoutNode node) =>
        node.Children.Count == 1 && IsSizedByItsChild(node.Source);

    /// <summary>
    /// Draws every <see cref="Pinned"/> of the scrolled content where the web's <c>position: sticky</c> draws it
    /// (vertical): at <c>max(flow, min(Offset - CollapseExtent, end - extent))</c> from the viewport's start, where
    /// <c>flow</c> is where the header stands in flow, <c>extent</c> its own height and <c>end</c> the end of the
    /// content box of its containing block: the nearest node above it that draws a box (<see cref="DrawsNoBox"/>).
    /// That node's padding and border are left out of <c>end</c> because a sticky box stays inside its containing
    /// block's content box, so a header is let go where the content ends and not where the padding does. The walk goes on INTO a header it moved, with its new
    /// position, so a header inside a pinned header pins inside it. A nested <see cref="ScrollView"/> owns its own pass, and a
    /// <see cref="Pinned.Float"/> header is fixed to the window, where <see cref="LayoutEngine"/> places it.
    /// </summary>
    /// <param name="parent">The node whose children are placed, its bounds still relative to ITS parent.</param>
    /// <param name="originY">Where <paramref name="parent"/>'s top stands from the viewport's start.</param>
    /// <param name="end">The end of the content box that holds <paramref name="parent"/>, from the viewport's start:
    /// the end its children are released at when <paramref name="parent"/> draws no box of its own.</param>
    private void PinSticky(LayoutNode parent, float originY, float? end = null)
    {
        var contentEnd = end is { } holder && DrawsNoBox(parent)
            ? holder
            : originY + parent.Bounds.Height - BottomInset(parent.Source);
        foreach (var child in parent)
        {
            // A floating header is fixed to the window and scrolls with nothing (LayoutEngine places it).
            if (child.Source is ScrollView or Pinned { Float: true }) continue;
            var top = originY + child.Bounds.Y;
            if (child.Source is Pinned pinned)
            {
                var collapse = pinned.CollapseExtent;
                // Moved toward its line as far as its containing block lets it, and never against it: a header whose
                // parent ends before it does stays where it stands in flow, as the web's sticky box does.
                var shown = MathF.Max(top, MathF.Min(pinned.Offset - collapse, contentEnd - child.Bounds.Height));
                child.Bounds = child.Bounds with { Y = child.Bounds.Y + (shown - top) };
                top = shown;
                // The look of what it holds follows how far it has gone up toward that line, read from where it is DRAWN.
                child.CollapseFraction = collapse > 0 ? Math.Clamp((pinned.Offset - shown) / collapse, 0f, 1f) : null;
            }
            PinSticky(child, top, contentEnd);
        }
    }

    /// <summary>
    /// Whether <paramref name="node"/> is a containing block a sticky box can be held by. A component and a wrapper
    /// that takes its child's size (<see cref="LayoutTransparency"/>) are not: the web draws no box for them (a
    /// component renders what it built, a wrapper like <see cref="InView"/> is <c>display: contents</c>), so a header
    /// a component builds is released at the end of the section that holds the component. A <see cref="Pinned"/> is
    /// one: it is the sticky box, and what it holds is released inside it.
    /// </summary>
    internal static bool DrawsNoBox(LayoutNode node) =>
        node.Source is Anchored or UiComponent
        || node.Source is SingleChildNode wrapper and not Pinned && wrapper.IsLayoutTransparent();

    /// <summary>
    /// What a node keeps between its bottom edge and the content it lays out: the padding of a flex line, a grid
    /// or a box, and a box's border where it is drawn (<see cref="InsetsOf"/>). Every other node lays its child out
    /// edge to edge.
    /// </summary>
    private static float BottomInset(VisualNode source) => source switch
    {
        Box box => InsetsOf(box.Style).Bottom,
        FlexNode flex => flex.Padding.Bottom,
        Grid grid => grid.Padding.Bottom,
        _ => 0,
    };

    /// <summary>
    /// What a box keeps between its edge and its child: its padding, and the room its resting border takes inside the
    /// edge (<see cref="Border.Room"/>, #712). The web lowers a box <c>border-box</c>, and Flutter's <c>Container</c>
    /// insets its child by its decoration's border too. Photon read the padding alone, so it laid the child over the
    /// border and a hugging box came out two borders smaller than its web twin (#629).
    /// </summary>
    internal static EdgeInsets InsetsOf(BoxStyle style)
    {
        var padding = style.Padding;
        var room = style.Border.Room;
        return new EdgeInsets(padding.Start + room.Start, padding.Top + room.Top, padding.End + room.End, padding.Bottom + room.Bottom);
    }

    /// <summary>
    /// A box: <paramref name="source"/> laid out with <paramref name="style"/> around
    /// <paramref name="content"/>, the child at slot 0 of <paramref name="at"/>. A <see cref="Box"/> is
    /// one, and so is a <see cref="LayoutBuilder"/>, which takes its room as a box that fills and lays
    /// out the child it built inside it. The child is measured with the box's look laid over the look
    /// around it (<see cref="BoxStyle.Content"/>, <see cref="ContentStyle.Merge"/>, #1577), and the look
    /// around it is back after, whatever the child's measurement did.
    /// </summary>
    private LayoutNode MeasureBox(VisualNode source, BoxStyle style, VisualNode? content,
        LayoutConstraints constraints, LayoutContext ctx, Element? at)
    {
        var around = _content;
        _content = ContentStyle.Merge(around, style.Content);
        var typed = StyleDiff.ChangesType(style);
        if (typed) _content = WithStateType(_content, style, source, at, ctx);
        var handed = _content;
        try
        {
            var measured = MeasureBoxUnderItsLook(source, style, content, constraints, ctx, at);
            // What the paint hands down is what was measured, a type that is gliding included.
            if (typed) measured.Handed = handed;
            return measured;
        }
        finally
        {
            _content = around;
        }
    }

    /// <summary>
    /// The look a box whose states change the type hands down (#3010): the type of the last state in force, else the one
    /// it rests in, with the face it rests in, gliding where the box's transition names the geometry. A text that states
    /// its own role or style is unaffected, as it takes none of the look's.
    /// </summary>
    private ContentStyle WithStateType(ContentStyle? handed, in BoxStyle style, VisualNode source, Element? at, LayoutContext ctx)
    {
        var rest = handed?.Type ?? ctx.Theme.Type(handed?.Role ?? TypeRole.BodyL);
        var target = ctx.States?.Of(style, source, at).TypeOver(rest) ?? rest;
        if (ctx.Transitions is { } clock && TransitionClock.Only(style.Transition, StyleChannels.Size) is { } spec)
        {
            float Glided(GlideChannel channel, float value) => clock.Resolve(at, channel, value, ctx.TimeMs, spec, ctx.ReducedMotion);
            var size = Glided(GlideChannel.TypeSize, target.Size);
            var line = Glided(GlideChannel.TypeLineHeight, target.LineHeight);
            var tracking = Glided(GlideChannel.TypeTracking, target.Tracking);
            var weight = (FontWeight)(int)MathF.Round(Glided(GlideChannel.TypeWeight, (int)target.Weight));
            // Settled, the style is the target itself; on the way it has a size of its own, which no table of stops states.
            if (size != target.Size || line != target.LineHeight || tracking != target.Tracking || weight != target.Weight)
                target = target with
                {
                    Scaling = size != target.Size ? TypeScaling.Fixed : target.Scaling,
                    Fluid = size != target.Size ? null : target.Fluid,
                    Size = size, LineHeight = line, Tracking = tracking, Weight = weight,
                };
        }
        return (handed ?? new ContentStyle()) with { Type = target };
    }

    private LayoutNode MeasureBoxUnderItsLook(VisualNode source, BoxStyle style, VisualNode? content,
        LayoutConstraints constraints, LayoutContext ctx, Element? at)
    {
        var (maxW, maxH) = (constraints.MaxWidth, constraints.MaxHeight);
        var (stretchW, stretchH) = (constraints.Width.Stretch, constraints.Height.Stretch);
        var result = ctx.Node(source);
        // A state that changes the size (#2569) needs both of the box's sides stated, and is refused where it is not.
        var stated = style;
        var sized = StyleDiff.RequireStatedSize(stated);

        // Spec S6, the Size channel: a FIXED width or height that changed glides to its new value
        // under the box's own Transition — measured at the interpolated size, so everything that
        // depends on it (the child's wrap, the siblings' share of the row) follows the glide too,
        // which is what `transition: width` does in a browser. Hug/Fill have no number to glide.
        if (ctx.Transitions is { } glide
            && TransitionClock.Only(style.Transition, StyleChannels.Size) is { } sizeSpec)
        {
            if (style.Width.Kind == SizeKind.Fixed)
                style = style with { Width = glide.Resolve(at, GlideChannel.Width, style.Width.Value, ctx.TimeMs, sizeSpec, ctx.ReducedMotion) };
            if (style.Height.Kind == SizeKind.Fixed)
                style = style with { Height = glide.Resolve(at, GlideChannel.Height, style.Height.Value, ctx.TimeMs, sizeSpec, ctx.ReducedMotion) };
        }

        // A state's size (#2569): the box takes its place in the flow at its resting size, and its content and its rectangle
        // take the state's. What the state adds glides on a track of its own, beside the resting size's.
        Size? resting = null;
        if (sized && ctx.States is { } states)
        {
            var active = states.Of(stated, source, at);
            var grownWidth = (active.Width ?? stated.Width.Value) - stated.Width.Value;
            var grownHeight = (active.Height ?? stated.Height.Value) - stated.Height.Value;
            if (ctx.Transitions is { } clock
                && TransitionClock.Only(stated.Transition, StyleChannels.Size) is { } stateSpec)
            {
                grownWidth = clock.Resolve(at, GlideChannel.StateWidth, grownWidth, ctx.TimeMs, stateSpec, ctx.ReducedMotion);
                grownHeight = clock.Resolve(at, GlideChannel.StateHeight, grownHeight, ctx.TimeMs, stateSpec, ctx.ReducedMotion);
            }
            if (grownWidth != 0 || grownHeight != 0)
            {
                resting = new Size(style.Width.Value, style.Height.Value);
                style = style with { Width = style.Width.Value + grownWidth, Height = style.Height.Value + grownHeight };
            }
        }

        // Between the box's edge and its child: the padding, and the border where it is drawn (#629).
        var insets = InsetsOf(style);

        // The indeterminate flags AS INHERITED — what the PARENT said about this axis, before this
        // box restates them for its own child below. A Fill on an axis the parent is sizing from
        // content has nothing to fill; the flex container has honoured that from the start, but a
        // BOX child read its available maximum anyway — which is how every option row of a hugging
        // Select panel came out the full width of the window.
        var inheritedIndeterminateW = constraints.Width.Indeterminate;
        var inheritedIndeterminateH = constraints.Height.Indeterminate;

        var maxWidthDp = CapDp(style.MaxWidth, ctx.WindowWidth);
        var maxHeightDp = CapDp(style.MaxHeight, ctx.WindowHeight);
        var selfMaxW = CapMax(maxW, maxWidthDp);
        var selfMaxH = CapMax(maxH, maxHeightDp);

        // Content box the child may use (explicit/Fill pin it; Hug passes the available through).
        var childMaxW = (style.Width.Kind == SizeKind.WindowMinus
            ? WindowSize(style.Width, ctx.WindowWidth)
            : ResolveForChild(style.Width, selfMaxW)) - insets.Horizontal;
        var childMaxH = (style.Height.Kind == SizeKind.WindowMinus
            ? WindowSize(style.Height, ctx.WindowHeight)
            : ResolveForChild(style.Height, selfMaxH)) - insets.Vertical;

        LayoutNode? child = null;
        if (content is not null)
        {
            // The available space still bounds the child (text has to wrap somewhere), but on an
            // axis this box HUGS there is nothing to fill: say so, and a Fill child measures itself.

            // What the CHILD may fill against: Fixed decides the axis, Hug decides nothing — and
            // FILL passes the question through, because a Fill in a context that hands out no
            // width hands out none either. Treating Fill as determinate was the leak: an option
            // row's Fill box told ITS Fill row the width was known, the row took the viewport's
            // maximum, and every hugging ancestor up to the Select's panel followed it — one
            // dropdown as wide as the window.
            // A STRETCHED auto axis is determined after all: the parent already decided the size
            // this box will take (ResolveSelf below returns the available maximum), so the child
            // may fill it — this is what lets a page whose root box hugs still hand the window's
            // width to a Fill child, the way a CSS body does.
            var boxIndetW = style.Width.Kind switch
            {
                SizeKind.Fixed => false,
                SizeKind.Hug => !(stretchW != StretchKind.None && !inheritedIndeterminateW && !float.IsPositiveInfinity(selfMaxW)),
                _ => inheritedIndeterminateW,
            };
            var boxIndetH = style.Height.Kind switch
            {
                SizeKind.Fixed => false,
                SizeKind.Hug => !(stretchH != StretchKind.None && !inheritedIndeterminateH && !float.IsPositiveInfinity(selfMaxH)),
                _ => inheritedIndeterminateH,
            };
            // CSS block semantics on the WIDTH: a box whose width is determined stretches an
            // auto-sized child across it — a div's child div is full-width without asking. This is
            // what keeps a hugging Column inside a Fill card at the card's width on native, the way
            // the SAME tree already behaves on the web, where a Column realizes as width:auto.
            var boxStretchW = boxIndetW ? StretchKind.None : StretchKind.Block;
            // And on the HEIGHT, where CSS gives nothing and the author paid for it: a box with a
            // decided height hands that height to its child. A 56dp bar holding a Row got a Row as
            // tall as its tallest label, so `Cross = Center` centred inside THAT — and the toolbar
            // sat against the top of its own bar. The fix used to be `Height = Fill` on the child,
            // written by hand, in every bar, remembered every time.
            //
            // It reaches exactly what an auto-sized CONTAINER is: a Box, a Row, a Column. A Text
            // takes the WIDTH (it is a block, #659) and keeps the height of its lines, images and
            // icons size themselves, and a button, a link or an input hugs, because a Block stretch
            // stops at an inline-block — the same fence the width has always respected.
            var boxStretchH = boxIndetH ? StretchKind.None : StretchKind.Block;
            child = Measure(
                content,
                constraints.ForChild(MathF.Max(0, childMaxW), MathF.Max(0, childMaxH))
                    .DecidedByContent(boxIndetW, boxIndetH)
                    .Stretched(boxStretchW, boxStretchH),
                ctx, at?.ChildAt(0));
            child.Bounds = child.Bounds with { X = insets.Start, Y = insets.Top };
            result.Adopt(child);
        }

        var width = ResolveSelf(style.Width, selfMaxW, (child?.Bounds.Width ?? 0) + insets.Horizontal, ctx.WindowWidth,
            indeterminate: inheritedIndeterminateW, stretched: stretchW != StretchKind.None);
        var height = ResolveSelf(style.Height, selfMaxH, (child?.Bounds.Height ?? 0) + insets.Vertical, ctx.WindowHeight,
            indeterminate: inheritedIndeterminateH, stretched: stretchH != StretchKind.None);
        width = Clamp(width, style.MinWidth, maxWidthDp);
        height = Clamp(height, style.MinHeight, maxHeightDp);

        // Min/Max REFLOW (the CSS twin): when the clamp changed the box's extent after the child
        // was already measured, the child measured against a lie. Re-measure it against the final
        // size, which is now DETERMINATE on that axis — this is what lets a MatchAnchorWidth panel
        // hand its MinWidth down to the option rows instead of keeping them at their intrinsic
        // width inside a wider frame. Runs only when a Min/Max actually bit, so the common path
        // stays single-pass.
        if (child is not null
            && ((style.MinWidth > 0 || maxWidthDp >= 0)
                && MathF.Abs(width - insets.Horizontal - child.Bounds.Width) > 0.5f
                || (style.MinHeight > 0 || maxHeightDp >= 0)
                && MathF.Abs(height - insets.Vertical - child.Bounds.Height) > 0.5f))
        {
            var outerH2 = constraints.Height.Indeterminate;
            var clampedIndetH = style.Height.Kind == SizeKind.Hug
                && style.MinHeight <= 0 && maxHeightDp < 0 && outerH2;
            // The clamped width is a DECIDED size — block semantics again: the child stretches
            // across it, which is what centres a Stepper's reading inside its MinWidth cell.
            result.ReleaseChildren();
            child = Measure(
                content!,
                constraints.ForChild(MathF.Max(0, width - insets.Horizontal),
                        MathF.Max(0, height - insets.Vertical))
                    .DecidedByContent(false, clampedIndetH)
                    .Stretched(StretchKind.Block, StretchKind.None),
                ctx, at?.ChildAt(0));
            child.Bounds = child.Bounds with { X = insets.Start, Y = insets.Top };
            result.Adopt(child);
        }

        // Spec S1 aspect-ratio (CSS twin): when exactly one axis is author-determined, the other
        // derives from it; two explicit axes win over the ratio (no constraint fight). A box that states
        // neither takes the width it is given and derives its height, in a grid's cell too, whose row
        // stretches every other item (#2829): measured in Chromium, Firefox and WebKit.
        if (style.AspectRatio > 0)
        {
            var widthSet = style.Width.Kind != SizeKind.Hug;
            var heightSet = style.Height.Kind != SizeKind.Hug;
            var widthGiven = stretchW != StretchKind.None && !inheritedIndeterminateW && !float.IsPositiveInfinity(selfMaxW);
            if ((widthSet || widthGiven) && !heightSet)
                height = Clamp(width / style.AspectRatio, style.MinHeight, maxHeightDp);
            else if (heightSet && !widthSet)
                width = Clamp(height * style.AspectRatio, style.MinWidth, maxWidthDp);
        }

        // A Fill child stretches to the resolved content box (its own measurement saw the max already;
        // pin the bounds so realizers paint the full extent).
        if (child?.Source is Box { Style.Width.Kind: SizeKind.Fill })
            child.Bounds = child.Bounds with { Width = MathF.Max(0, width - insets.Horizontal) };
        if (child?.Source is Box { Style.Height.Kind: SizeKind.Fill })
            child.Bounds = child.Bounds with { Height = MathF.Max(0, height - insets.Vertical) };

        result.Bounds = new Rect(0, 0, width, height);
        if (resting is { } rest)
        {
            result.Drawn = new Size(width, height);
            result.Bounds = new Rect(0, 0, Clamp(rest.Width, style.MinWidth, maxWidthDp),
                Clamp(rest.Height, style.MinHeight, maxHeightDp));
        }
        return result;
    }

    // ---- flex ------------------------------------------------------------------------------------

    /// <summary>
    /// An auto-fill track (the grid's whole list, the constructor saw to that) becomes as many
    /// flexible tracks as fit its minimum with the gap between them, at least one: CSS's
    /// <c>repeat(auto-fill, minmax(min, 1fr))</c>. On a width the grid sizes from its content there
    /// is nothing to divide, and it is one column at its minimum, as CSS answers for an intrinsic
    /// width. Any other list passes through.
    /// </summary>
    private static IReadOnlyList<GridTrack> AutoFilled(IReadOnlyList<GridTrack> columns, float available, float gap)
    {
        if (columns.Count != 1 || !columns[0].Repeats) return columns;
        var track = columns[0];
        if (float.IsPositiveInfinity(available)) return [GridTrack.Fixed(track.Min)];
        var count = Math.Max(1, (int)MathF.Floor((available + gap) / (track.Min + gap)));
        var flexible = GridTrack.Flex(track.Value);
        var tracks = new GridTrack[count];
        Array.Fill(tracks, flexible);
        return tracks;
    }

    /// <summary>
    /// The room a positioned child is measured in. Anchored on BOTH sides of an axis it is offered the
    /// room between them, whatever the child is, as the web's anchor is an absolute box pinned at both
    /// insets: what fills it stops at the far one, a hugging scroller is capped there, and what has a
    /// size of its own keeps it. Asked of the child as it was written, whether it fills was answered
    /// for a box and not for a component that builds one, a scroller, a canvas or a theme around it,
    /// and each of those took the whole stack's height from the top anchor and ran past the bottom (#2595).
    /// <para>
    /// A child that FILLS an axis anchored on one side fills from that edge to the opposite one: the
    /// web pins the opposite edge (`left: 50%; right: 0`) for exactly this, so a filling child in a
    /// 400dp stack at <c>StartFraction = 0.5</c> is 200 wide on both targets. The stack's extent is
    /// the one its flow children resolved, so a stack that sizes from its content has edges too.
    /// </para>
    /// <para>
    /// A child that does not fill, anchored at BOTH the start and the end, takes the room between
    /// them as a block does (#2125): the web's anchor spans its two insets and the block inside it
    /// takes the anchor's width, so an hour line, a box with a height and no width, is as wide as its
    /// day there. Measured against that room as a maximum only, it kept its content's width here and
    /// drew nothing. The stretch is the block's, so an inline boundary (a <see cref="Pressable"/>, a
    /// <see cref="Link"/>) still stops it, and the height is not stretched, as a block's is not.
    /// Under a shift the web wraps the child in a <c>fit-content</c> box, so the shift is a fraction
    /// of the child, and the child keeps its own width there: so it does here.
    /// </para>
    /// </summary>
    private (float Width, float Height, bool SpansWidth, bool SpansHeight, bool BlockWidth) PositionedRoom(
        Positioned positioned, float maxW, float maxH, float knownW, float knownH)
    {
        var (fillsW, fillsH) = FillsOf(positioned.Child);
        var betweenW = positioned.AnchorsStart && positioned.AnchorsEnd;
        var betweenH = positioned.AnchorsTop && positioned.AnchorsBottom;
        var spansW = !float.IsPositiveInfinity(knownW)
            && (betweenW || (fillsW && (positioned.AnchorsStart || positioned.AnchorsEnd)));
        var spansH = !float.IsPositiveInfinity(knownH)
            && (betweenH || (fillsH && (positioned.AnchorsTop || positioned.AnchorsBottom)));
        var blockW = spansW && !fillsW && positioned.ShiftX == 0 && positioned.ShiftY == 0;
        var width = maxW;
        var height = maxH;
        if (spansW)
        {
            var start = positioned.AnchorsStart ? (positioned.Start ?? 0) + (positioned.StartFraction ?? 0) * knownW : 0;
            var end = positioned.AnchorsEnd ? (positioned.End ?? 0) + (positioned.EndFraction ?? 0) * knownW : 0;
            width = MathF.Max(0, knownW - start - end);
        }
        if (spansH)
        {
            var top = positioned.AnchorsTop ? (positioned.Top ?? 0) + (positioned.TopFraction ?? 0) * knownH : 0;
            var bottom = positioned.AnchorsBottom ? (positioned.Bottom ?? 0) + (positioned.BottomFraction ?? 0) * knownH : 0;
            height = MathF.Max(0, knownH - top - bottom);
        }
        return (width, height, spansW, spansH, blockW);
    }

    /// <summary>
    /// Whether a node fills its parent's width and height, looking through every wrapper the
    /// vocabulary calls layout-transparent (<see cref="LayoutTransparency.IsLayoutTransparent"/>): the
    /// web realizer's <c>Fills</c> reads the same rule, so the two targets agree on which positioned
    /// children span. Each kept a list of wrappers by hand, and both had left out a
    /// <see cref="SafeArea"/>, which takes its child's size on Photon and not on the web.
    /// </summary>
    private static (bool Width, bool Height) FillsOf(VisualNode node) => node switch
    {
        Box box => (box.Style.Width.Kind == SizeKind.Fill, box.Style.Height.Kind == SizeKind.Fill),
        FlexNode flex => (flex.Width.Kind == SizeKind.Fill, flex.Height.Kind == SizeKind.Fill),
        Stack stack => (stack.Width.Kind == SizeKind.Fill, stack.Height.Kind == SizeKind.Fill),
        Drawing drawing => (drawing.Width.Kind == SizeKind.Fill, false),
        // A builder's box fills on both axes, whatever it built inside it.
        LayoutBuilder => (true, true),
        // A custom layout takes its room as a builder does.
        CustomMultiChildLayout or CustomSingleChildLayout => (true, true),
        // As tall as its content whatever holds it, so it fills no height (#2590).
        Pinned pinned => (FillsOf(pinned.Child).Width, false),
        SingleChildNode wrapper when wrapper.IsLayoutTransparent() => FillsOf(wrapper.Child),
        _ => (false, false),
    };

    /// <summary>
    /// Shares <paramref name="leftover"/> among the flexible tracks by weight, as CSS finds the size of an <c>fr</c>: every
    /// track whose share is under its minimum takes the minimum and leaves the sharing, and the others share what is then
    /// left, until every share holds. Minimums that do not fit overflow the grid.
    /// </summary>
    private static void ShareAmongFlexible(IReadOnlyList<GridTrack> columns, float[] widths, float leftover)
    {
        Span<bool> held = widths.Length <= 64 ? stackalloc bool[widths.Length] : new bool[widths.Length];
        for (var again = true; again;)
        {
            again = false;
            var weights = 0f;
            for (var c = 0; c < widths.Length; c++)
                if (columns[c].Kind == SizeKind.Fill && !held[c]) weights += MathF.Max(0, columns[c].Value);
            var taken = 0f;
            for (var c = 0; c < widths.Length; c++)
            {
                if (columns[c].Kind != SizeKind.Fill || held[c]) continue;
                widths[c] = weights > 0 ? leftover * (MathF.Max(0, columns[c].Value) / weights) : 0;
                if (widths[c] >= columns[c].Min) continue;
                widths[c] = columns[c].Min;
                taken += widths[c];
                held[c] = again = true;
            }
            leftover = MathF.Max(0, leftover - taken);
        }
    }

    /// <summary>
    /// Spec S4 — the grid track-sizing pass (CSS Grid twin, v1 auto-flow): Fixed tracks take their
    /// dp; Auto tracks size to their widest starting single-span item; Flex tracks share the
    /// remaining width by weight, each its minimum at least (and no more than that in unbounded space).
    /// Children flow left→right, wrapping to a new row; a span clamps to the row's remainder. Rows size
    /// to their tallest cell. What a grid of a known size has left is shared by its Auto tracks where no
    /// column is flexible, and by its rows, as CSS stretches the tracks it sizes from their content.
    /// <para>
    /// An item that states no size fills its cell on both axes (#2829), CSS's default for a grid item, and the
    /// stretch is the one a flex line gives, so it reaches through a <see cref="Pressable"/> and a
    /// <see cref="Link"/>. The width is known before the item is measured. The height is its row's, known once
    /// every item of the row is, so an item that would come out otherwise is measured again at it, and no other is.
    /// </para>
    /// </summary>
    private LayoutNode MeasureGrid(Grid grid, LayoutConstraints constraints, LayoutContext ctx, Element? at)
    {
        var (maxW, maxH) = (constraints.MaxWidth, constraints.MaxHeight);
        var result = ctx.Node(grid);
        var rowGap = grid.RowGap ?? grid.Gap;
        var padH = grid.Padding.Horizontal;

        // The grid's own size where it is known before its items are, which is where it can have room left to share.
        // A hugging axis a FLEX line stretches is the line's, as a stack's is and as the web's grid is in its flex
        // item (#1158). A box stretches the width alone: the web's grid is a block, as wide as the box around it, and
        // as tall as its rows there.
        float? knownW = grid.Width.Kind switch
        {
            SizeKind.Fixed => grid.Width.Value,
            SizeKind.Fill when !float.IsPositiveInfinity(maxW) => maxW,
            SizeKind.Hug when constraints.Width is { IsStretched: true, Indeterminate: false, IsUnbounded: false } => maxW,
            _ => null,
        };
        float? knownH = grid.Height.Kind switch
        {
            SizeKind.Fixed => grid.Height.Value,
            SizeKind.Fill when !constraints.Height.Indeterminate && !float.IsPositiveInfinity(maxH) => maxH,
            SizeKind.Hug when FlexStretched(constraints.Height) => maxH,
            _ => null,
        };

        var avail = grid.Width.Kind == SizeKind.Fixed ? grid.Width.Value - padH
            : !float.IsPositiveInfinity(maxW) ? maxW - padH
            : float.PositiveInfinity;
        var columns = AutoFilled(grid.Columns, avail, grid.Gap);
        var count = columns.Count;
        var gapTotal = grid.Gap * MathF.Max(0, count - 1);

        // Place children into (column, span) slots — auto-flow with span clamping. An AdaptiveNode's
        // place is its arm's, span included (see LaidOutChildren).
        var children = new LaidOutChildren(grid.Children, ctx, at);
        var placements = new (VisualNode Node, int Column, int Span, int Row)[children.Count];
        var col = 0;
        var row = 0;
        for (var i = 0; i < children.Count; i++)
        {
            var span = Math.Clamp(children[i].GridSpan < 1 ? 1 : children[i].GridSpan, 1, count);
            if (col + span > count) { col = 0; row++; }
            placements[i] = (children[i], col, span, row);
            col += span;
            if (col >= count) { col = 0; row++; }
        }

        // Track sizing: fixed → value; auto → widest starting single-span item; flex → weighted rest, and
        // its minimum at least.
        var widths = new float[count];
        var used = gapTotal;
        for (var c = 0; c < count; c++)
            if (columns[c].Kind == SizeKind.Fixed) { widths[c] = columns[c].Value; used += widths[c]; }
        for (var c = 0; c < count; c++)
        {
            if (columns[c].Kind != SizeKind.Hug) continue;
            var widest = 0f;
            for (var i = 0; i < placements.Length; i++)
            {
                var pl = placements[i];
                // Probed with the child's OWN element: the instance a stateful child draws with is
                // the one it is measured with. The probe used to BUILD at one shared path, so every
                // stateful candidate of a type shared a single instance there and was measured with
                // that instance's state.
                if (pl.Column == c && pl.Span == 1)
                    widest = MathF.Max(widest, Measure(pl.Node, constraints.ForChild(float.PositiveInfinity, maxH), ctx,
                        children.At(i)).Bounds.Width);
            }
            widths[c] = widest;
            used += widest;
        }
        var leftover = float.IsPositiveInfinity(avail) ? 0 : MathF.Max(0, avail - used);
        ShareAmongFlexible(columns, widths, leftover);
        if (grid.Width.Kind == SizeKind.Fixed || (knownW is not null && !constraints.Width.Indeterminate))
            ShareAmongAuto(columns, widths, leftover);

        // Measure each child at its cell width; rows size to the tallest cell. The width is the cell's whatever
        // decides the grid's, and the height is not known yet, so nothing in the child fills it here.
        var rowCount = placements.Length > 0 ? placements[^1].Row + 1 : 0;
        var rowHeights = new float[rowCount];
        var gapsH = rowGap * MathF.Max(0, rowCount - 1);
        var roomH = knownH is { } ownH ? MathF.Max(0, ownH - grid.Padding.Vertical) : maxH;
        var laid = new LayoutNode[placements.Length];
        for (var i = 0; i < placements.Length; i++)
        {
            var child = Measure(placements[i].Node,
                constraints.ForChild(CellWidth(i), roomH)
                    .DecidedByContent(false, true)
                    .Stretched(StretchKind.Flex, StretchKind.None),
                ctx, children.At(i));
            laid[i] = child;
            rowHeights[placements[i].Row] = MathF.Max(rowHeights[placements[i].Row], child.Bounds.Height);
        }

        if (knownH is not null && rowCount > 0)
        {
            var taken = gapsH;
            foreach (var h in rowHeights) taken += h;
            var share = MathF.Max(0, roomH - taken) / rowCount;
            for (var r = 0; r < rowCount; r++) rowHeights[r] += share;
        }

        for (var i = 0; i < placements.Length; i++)
        {
            var rowH = rowHeights[placements[i].Row];
            if (children.IsOutOfFlow(i) || !TakesItsRow(laid[i], rowH)) continue;
            if (grid.Cross != CrossAlign.Stretch && !FillsItsRow(laid[i])) continue;
            if (SizedBy(laid[i]).Source is not (Text or TextEntry))
                laid[i] = Measure(placements[i].Node,
                    constraints.ForChild(CellWidth(i), rowH)
                        .DecidedByContent(false, false)
                        .Stretched(StretchKind.Flex, StretchKind.Flex),
                    ctx, children.At(i));
            // A text is as tall as its lines whatever it is given, and the item is its cell's all the same. A box
            // answered already, its cap and its aspect included.
            if (SizedBy(laid[i]).Source is not Box) Pin(laid[i], horizontal: false, rowH);
        }

        // Arrange.
        var xStarts = new float[count];
        var x = grid.Padding.Start;
        for (var c = 0; c < count; c++) { xStarts[c] = x; x += widths[c] + grid.Gap; }
        var y = grid.Padding.Top;
        for (var r = 0; r < rowCount; r++)
        {
            for (var i = 0; i < placements.Length; i++)
            {
                if (placements[i].Row != r) continue;
                var room = rowHeights[r] - laid[i].Bounds.Height;
                var down = grid.Cross switch { CrossAlign.Center => room / 2, CrossAlign.End => room, _ => 0f };
                laid[i].Bounds = laid[i].Bounds with { X = xStarts[placements[i].Column], Y = y + down };
                result.Adopt(laid[i]);
            }
            y += rowHeights[r] + rowGap;
        }

        var contentW = gapTotal + grid.Padding.Horizontal;
        foreach (var w in widths) contentW += w;
        result.Bounds = new Rect(0, 0, knownW ?? contentW, knownH ?? (rowCount > 0 ? y - rowGap : y) + grid.Padding.Bottom);
        return result;

        float CellWidth(int i)
        {
            var (_, c, span, _) = placements[i];
            var cellW = grid.Gap * (span - 1);
            for (var k = c; k < c + span; k++) cellW += widths[k];
            return cellW;
        }
    }

    /// <summary>What a grid of a known width has left, shared equally by its Auto columns where none of its columns is
    /// flexible: a flexible one takes it all.</summary>
    private static void ShareAmongAuto(IReadOnlyList<GridTrack> columns, float[] widths, float leftover)
    {
        var autos = 0;
        foreach (var column in columns)
        {
            if (column.Kind == SizeKind.Fill) return;
            if (column.Kind == SizeKind.Hug) autos++;
        }
        for (var c = 0; c < widths.Length; c++)
            if (columns[c].Kind == SizeKind.Hug) widths[c] += leftover / autos;
    }

    /// <summary>
    /// Whether a grid's item, measured before its row's height was known, comes out otherwise at that height: it states no
    /// height of its own, and it is shorter than its row, or something in it fills a height it was not told.
    /// </summary>
    private static bool TakesItsRow(LayoutNode item, float rowHeight) =>
        !DeclaredSize.IsKept(SizedBy(item).Source, horizontal: false)
        && (item.Bounds.Height < rowHeight - 0.01f || LeavesAHeightUnfilled(item));

    /// <summary>
    /// Whether an item takes its row's height where the grid's <see cref="Grid.Cross"/> puts a shorter one somewhere in it (#3172):
    /// it fills by itself, or it states no height and something it holds fills one, as the web answers (StretchWhereFilled).
    /// </summary>
    private static bool FillsItsRow(LayoutNode item)
    {
        var sized = SizedBy(item);
        return Fills(sized) || (DeclaredSize.KindOf(sized.Source, horizontal: false) == SizeKind.Hug
            && sized.Children.Any(held => held.Source is not Positioned && Fills(SizedBy(held))));

        static bool Fills(LayoutNode node) => DeclaredSize.KindOf(node.Source, horizontal: false) == SizeKind.Fill;
    }

    /// <summary>Whether something under <paramref name="node"/> fills the height of what holds it and ends before it does.
    /// What a scroller holds is not asked: it is laid out with no end to its room.</summary>
    private static bool LeavesAHeightUnfilled(LayoutNode node)
    {
        if (node.Source is ScrollView) return false;
        var end = node.Bounds.Height - BottomInset(node.Source) - 0.01f;
        foreach (var child in node)
            if ((DeclaredSize.KindOf(child.Source, horizontal: false) == SizeKind.Fill && child.Bounds.Y + child.Bounds.Height < end)
                || LeavesAHeightUnfilled(child))
                return true;
        return false;
    }
}
