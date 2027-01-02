using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The nodes that register a REGION rather than paint one: what the host routes a press, a
/// hover, a key, a link or a drag to. Their pixels are their children's.
/// </summary>
internal sealed partial class EmitVisitor
{
    /// <summary>Whether a box of this control, up to a control nested in it, declares a Hover diff:
    /// what the control's hover would show. Walked by index, every frame, so it forms nothing: a cache
    /// keyed on the laid-out node missed on every frame the layout ran again, and paid an entry and a
    /// box for each control, which a steady frame measured (#614).</summary>
    private static bool HoversWithItsControl(LayoutNode control)
    {
        var children = control.Children;
        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            if (child.Source is Pressable or Control) continue;
            if (child.Source is Box { Style.Hover.IsEmpty: false }) return true;
            if (HoversWithItsControl(child)) return true;
        }
        return false;
    }

    private void EmitPressable(Pressable pressable, EmitState s)
    {
        // A pressable answers where what it holds is DRAWN, as Flutter's GestureDetector defers to
        // its child: the lone box it wraps, moved by a transform (a hover lift, a press), takes the
        // pressable's target with it, where it stayed behind at the box's layout (#513).
        var input = s.Input;
        if (s.Node.Children.Count == 1 && DrawnUnder(s.Node.Children[0], s) is { } moved)
        {
            input = s.Input.Under(moved);
            input.MoveTarget(s.Node.Bounds);
        }
        input.Add(new HitRegion(ExpandHitRect(s.Node.Bounds, s.Press.Density), s.Node.Bounds, pressable,
            PositionOf(s.Node))
        {
            Lent = LentControl.PressOf(pressable, s.Node),
            OnlyLink = LentControl.LinkOf(s.Node),
        });
        // An enabled control is hovered as a whole, and its boxes show their Hover diff while it is,
        // wherever the pointer is on it (#614): the host tracks it as it tracks a hovering box, and
        // only when a box of its own hovers with it, so a pointer crossing plain controls repaints
        // nothing. Its drawn bounds, not the slop a finger is given: a pointer hovers what it is over.
        if (!pressable.Disabled && HoversWithItsControl(s.Node))
            input.Add(new HoverRegion(s.Node.Bounds, pressable, PositionOf(s.Node)));

        // A PRESSABLE IS THE STOP FOR ITS SUBTREE, exactly as a link, an Adjustable and a Navigable
        // are, and for the reason all four share: `Visit(Pressable)` announces and CONSUMES, so
        // anything inside it is not announced — and a stop nothing names is an offer nothing
        // performs. Measured on a Link inside a Pressable: announced `Button@r/0`, stops `r/0` AND
        // `r/0/0`. A TextEntry inside one had the same shape before any of this, and takes the same
        // answer; the tree is nonsense either way (the web calls nested interactive elements
        // invalid), and what matters is that the two walks agree about what one control is.
        foreach (var child in s.Node)
            Emit(s with { Node = child, Input = s.Input.WithoutFocusStops() });
    }

    // One control of several nodes (#2602) draws nothing and registers nothing: its hover and its press are read from
    // what a pointer lands on, up through the positions around it (PhotonHost.LandsOn).
    private void EmitControl(EmitState s)
    {
        foreach (var child in s.Node)
            Emit(s with { Node = child });
    }

    // Draws its subtree AS IF it were in these states. Nothing is tracked and no handler
    // runs — the states are pushed for the child's emission and restored after, so a
    // preview cannot leak into the sibling beside it.
    private void EmitSimulated(Simulated simulated, EmitState s)
    {
        var before = s.Press.Picture(simulated.State);
        try
        {
            foreach (var child in s.Node)
                Emit(s with { Node = child });
        }
        finally
        {
            s.Press.Leave(before);
        }
    }

    // Presence, reported on the TRANSITIONS. The web observes; here the walk already has
    // the bounds and the surface, so the answer costs a rectangle comparison: of where the child is drawn,
    // through its own transform and every one around it, with what shows there, as the browser's observer
    // compares them (#3353).
    private void EmitInView(Primitives.InView inView, EmitState s)
    {
        var bounds = s.Node.Bounds;
        var room = s.Press.Surface.Room;
        var input = s.Node.Children.Count == 1 && DrawnUnder(Watched(s.Node.Children[0]), s) is { } moved
            ? s.Input.Under(moved)
            : s.Input;
        var shown = s.Press.Surface.PartOf(input.Locate(bounds).Bounds);
        // A threshold of 0 means ANY sliver, which is not the same as "zero of it".
        var onScreen = inView.Threshold <= 0
            ? shown > 0
            : shown >= InViewThreshold.Needed(inView.Threshold, bounds.Width, bounds.Height, room.Width, room.Height);
        if (s.Press.ReportsInView && InViewState.Changed(s.Node.Element, onScreen))
            inView.OnChanged(onScreen);
        foreach (var child in s.Node)
            Emit(s with { Node = child });
    }

    /// <summary>What draws an InView's child: the child, or what is inside one that only wraps, as another InView does. The
    /// browser half finds it in the same way (<c>drawnOf</c>).</summary>
    private static LayoutNode Watched(LayoutNode child)
    {
        while (child is { Source: Primitives.InView or InFlow, Children.Count: 1 }) child = child.Children[0];
        return child;
    }

    // The size the child was laid out at (#2067), reported from the frame that is drawn, which is the measure the tree
    // kept, and only in a tree that is drawn again, as an InView reports.
    private void EmitMeasured(Measured measured, EmitState s)
    {
        var size = new Size(s.Node.Bounds.Width, s.Node.Bounds.Height);
        if (s.Press.ReportsInView && MeasuredState.Changed(s.Node.Element, size))
            measured.OnChanged(size);
        Descend(s);
    }

    // S5 programmable hover: the region rides the SAME pointer pipeline Style.Hover uses;
    // the host fires OnChanged on the transitions (PhotonHost.PointerMove).
    private void EmitHoverable(Hoverable hoverable, EmitState s)
    {
        s.Input.Add(new HoverRegion(s.Node.Bounds, hoverable, PositionOf(s.Node)));
    }

    // ONE Tab stop for the whole control; the press targets inside it stay pointer-only —
    // stopping on "decrease half" and then "increase half" is two stops for one slider,
    // and neither of them answers to the arrows.
    private void EmitAdjustable(Adjustable adjustable, EmitState s)
    {
        var at = PositionOf(s.Node);
        s.Input.Add(new FocusStop(at.Id, at, null, null, s.Node.Bounds, adjustable));
        foreach (var child in s.Node)
            Emit(s with { Node = child, Input = s.Input.WithoutFocusStops() });
    }

    /// <summary>
    /// The 2-D twin of the line above, and the same two moves: ONE stop for the whole grid, and the
    /// cells inside it pointer-only. Its own node says why — "one Tab stop for the whole thing, and
    /// a keyboard that moves a selection around inside it" — and the moment the rows started laying
    /// out (#248) the alternative was measurable: a month became 31 Tab presses.
    /// </summary>
    private void EmitNavigable(Navigable navigable, EmitState s)
    {
        var at = PositionOf(s.Node);
        s.Input.Add(new FocusStop(at.Id, at, null, null, s.Node.Bounds, Grid: navigable));
        foreach (var child in s.Node)
            Emit(s with { Node = child, Input = s.Input.WithoutFocusStops() });
    }

    // Spec S8: being on screen IS the subscription — the binding lives for exactly as long
    // as this frame, so an unmounted dialog's Esc stops firing with no bookkeeping. A focus-scoped
    // one answers for its own subtree, which its position heads.
    private void EmitShortcut(Shortcut shortcut, EmitState s)
    {
        // Not enabled, the chord binds nothing this frame, and the key goes on to whatever else
        // would take it.
        if (!shortcut.Enabled) return;
        s.Input.Add(new ShortcutBinding(shortcut.Chord, shortcut.OnPressed,
            shortcut.FocusScoped ? PositionOf(s.Node) : null, shortcut.Convention));
    }

    private void EmitLink(Link link, EmitState s)
    {
        // Navigation surface: pure semantics — the child paints; a tap that no pressable claims
        // resolves to this region through the host's navigation seam.
        var at = PositionOf(s.Node);
        s.Input.Add(new LinkRegion(s.Node.Bounds, link.Destination, at.Id, at, link.OpensBeside));

        // "Tab reaches every interactive control" (handoff, Foundations · Keyboard conventions), and
        // a link is one — the web gets the stop and the activate from <a href> for nothing, and
        // Photon announced a link it could then reach by neither (#255). The stop is the TAB half
        // only; following it is the REGION's, which is what survives a composite's suppression.
        s.Input.Add(new FocusStop(at.Id, at, null, null, s.Node.Bounds));

        // A focused link's ring is around the link, words that they are, and not around a box it holds. Radius
        // zero: the ring follows the text's own rectangle.
        PlaceRing(s, default);

        // A LINK IS THE STOP FOR ITS SUBTREE, which the semantics walk already says by CONSUMING it
        // (Visit(Link) announces and stops). Without this the emit walk disagreed with the walk
        // beside it: a Link over a paragraph holding its own linked run registered two stops and
        // announced one, so Tab landed on an inner run no reader names — the empty offer #256 spent
        // two rounds removing, one level down. Measured: stops `r/0`, `r/0/0#0`; announced `r/0`.
        // The same shape as Adjustable and Navigable, for the same reason.
        foreach (var child in s.Node)
            Emit(s with { Node = child, Input = s.Input.WithoutFocusStops() });
    }

    private void EmitDrag(EmitState s, Element at)
    {
        // Gestures v2: the surface registers for the host's drag routing, and the current offset
        // (active follow or glide-back) paints as a translate — layout untouched, exactly like
        // loop motion. Hit regions inside register at their laid-out bounds; mid-drag taps are
        // cancelled by the slop rule, so the transient misalignment is unreachable.
        s.Input.Add(new DragRegion(s.Node.Bounds, at, s.Node.Source));
        // The axis is the node's: a swipe-to-reveal travels sideways, a sheet down.
        var dragOffset = s.Node.DragOffset;
        var horizontal = s.Node.Source is Draggable { Axis: DragAxis.Horizontal };
        if (dragOffset != 0)
        {
            s.Builder.PushTransform(horizontal
                ? Matrix2D.Translation(dragOffset, 0)
                : Matrix2D.Translation(0, dragOffset));
        }
        foreach (var child in s.Node)
            Emit(s with { Node = child, UnderTransform = s.UnderTransform || dragOffset != 0 });
        if (dragOffset != 0) s.Builder.Pop();
    }

    /// <summary>Hit contract (spec §08): every interactive node exposes ≥ 48dp per side under a finger,
    /// and ≥ 24dp under a pointer — visual bounds may be smaller; the hit rect expands symmetrically.</summary>
    private static Rect ExpandHitRect(Rect bounds, Density density = Density.Comfortable)
    {
        // A POINTER lands where it is aimed: the §08 minimum is a FINGER's contract, and applying
        // it to a dense toolbar grew every 26dp button into its neighbour's margin. A pointer's target
        // keeps WCAG 2.2's floor instead, which a 20dp checkbox needs and a 26dp button is past (#430).
        var minimum = density == Density.Compact ? Touch.MinPointerTarget : Touch.MinTarget;
        var growX = MathF.Max(0, minimum - bounds.Width) / 2;
        var growY = MathF.Max(0, minimum - bounds.Height) / 2;
        return new Rect(bounds.X - growX, bounds.Y - growY, bounds.Width + growX * 2, bounds.Height + growY * 2);
    }
}
