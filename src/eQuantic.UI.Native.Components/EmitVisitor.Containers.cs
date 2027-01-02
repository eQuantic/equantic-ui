using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The nodes that change what happens to their CHILDREN — clipped, queued for a later pass,
/// translated, faded, or laid over the viewport. Each one descends itself.
/// </summary>
internal sealed partial class EmitVisitor
{
    // A ScrollView clips its subtree to the viewport (spec A6) — the engine clip primitive.
    private void EmitScrollView(ScrollView scrollView, EmitState s)
    {
        // Scroll compositor v1: the host routes wheel/drag to the topmost region (paint order).
        // Where the content actually is: layout clamped the offset to what the content can scroll.
        // The view's position keeps it, so a view with none has no region: it would scroll nothing.
        var offset = s.Node.ScrollOffset;
        var cut = false;
        ScrollRegion? region = null;
        if (s.Node.Element is { } at)
        {
            region = new ScrollRegion(s.Node.Bounds, at, s.Node.ScrollRange, scrollView.Axis) { Drawn = offset };
            s.Input.Add(region.Value);
            // The out channel: a component that windows its content needs the offset and the viewport's
            // size, both extents of it, and none is knowable before layout. Reported from the realized
            // frame, which is the first moment each is true.
            scrollView.OnViewportChanged?.Invoke(new Size(s.Node.Bounds.Width, s.Node.Bounds.Height));
            // Reported where the view IS: an offset asked past the end stands at the end, and settles there now
            // that the layout is the one the frame keeps.
            // A view that content which shrank pulled back reports it after what it holds, so a box in it that shrank
            // is heard first and counts from where the view stood (#2067). A browser says them in that order too: its
            // scroll event comes a frame after the size.
            cut = ScrollClock.Settle(s.Node);
            if (!cut) scrollView.OnScrolled?.Invoke(offset);
        }
        // The surface a pinned header in here pins to: scrolled past the threshold on the axis a
        // header pins along, it draws its ScrolledStyle (#506). The nearest scroll view decides.
        var outerScrolled = s.Press.SurfaceScrolled;
        s.Press.SurfaceScrolled = scrollView.Axis != ScrollAxis.Horizontal && offset > Pinned.ScrolledThreshold;
        s.Builder.PushClip(new RRect(s.Node.Bounds));
        // …and the SUBTREE'S INPUT to the same rectangle. A row scrolled out of the viewport is
        // drawn nowhere, so it takes no taps — otherwise it keeps taking the ones aimed at
        // whatever the app shows there instead, and a fixed toolbar goes dead the moment the
        // list under it moves.
        var scrolled = s.Input.Under(s.Node.Bounds);
        // …and what counts as ON SCREEN. A row scrolled out of a list is not visible, and an
        // InView measured against the whole window would have said it was — the same mistake
        // in a third channel, after paint and input.
        var outerSurface = s.Press.Surface;
        s.Press.Surface = outerSurface.Inside(s.Node.Bounds, s.Input);
        // An edge the content moves under is no edge of the content: a row half scrolled out keeps the ring it had. One that
        // scrolls both ways is as wide as its content here, and moves down alone.
        var moves = s.Node.ScrollRange > 0;
        var inside = s.UnderClip(s.Node.Bounds, default, across: moves && scrollView.Axis == ScrollAxis.Horizontal,
            down: moves && scrollView.Axis != ScrollAxis.Horizontal);
        var stops = s.Input.StopCount;
        EmitChildren(inside with { Input = scrolled });
        if (cut) scrollView.OnScrolled?.Invoke(offset);
        // A scroll view nothing inside of which takes the keyboard is a Tab stop itself, as it is on the web, so a person
        // without a pointer can scroll it with the keys a focused scroller takes (#2433; the host's ScrollByKey). It is
        // decided from the tree and not from the range, as the web decides it before anything is measured, so a view whose
        // content fits is a stop on both targets alike.
        if (region is { } own && s.Node.Children.Count > 0 && s.Input.StopCount == stops)
            s.Input.Add(new FocusStop(own.Element.Id, own.Element, null, null, s.Node.Bounds, Scroller: own));
        s.Press.Surface = outerSurface;
        s.Press.SurfaceScrolled = outerScrolled;
        s.Builder.PopClip();
    }

    // A clipping Box confines its CHILDREN to its rrect (chrome already drew unclipped above) —
    // the container side of loop motion (the sweeping segment stays inside the track). The radii are
    // the ones its chrome drew this frame, a state's and a glide's included (#2569).
    private void EmitClippedBox(Box clipBox, CornerRadii radii, EmitState s) =>
        EmitThrough(InsideBorder(s.Node.Bounds, clipBox.Style, radii), s);

    /// <summary>The room inside a box's border, where a box that clips or scrolls shows its content, as the web's does:
    /// what scrolls by passes under the border, not over it, and a picture that fills the box has the round corners of the
    /// border's inner edge (#3422).</summary>
    private static RRect InsideBorder(Rect bounds, BoxStyle style, CornerRadii radii)
    {
        // A border over the box, or outside its edge, takes no room, so nothing is held inside it (#712).
        var room = style.Border.Room;
        return new RRect(
            new Rect(bounds.X + room.Start, bounds.Y + room.Top,
                MathF.Max(0, bounds.Width - room.Start - room.End), MathF.Max(0, bounds.Height - room.Top - room.Bottom)),
            new CornerRadii(
                Inner(radii.TopLeft, room.Start, room.Top), Inner(radii.TopRight, room.End, room.Top),
                Inner(radii.BottomRight, room.End, room.Bottom), Inner(radii.BottomLeft, room.Start, room.Bottom)));

        // CSS gives the inner corner an ellipse of its two sides' own; a clip has one radius a corner, the smaller.
        static float Inner(float radius, float side, float edge) => MathF.Max(0, radius - MathF.Max(side, edge));
    }

    /// <summary>The children, drawn, pressed and on screen only where <paramref name="shape"/> shows them.</summary>
    private void EmitThrough(RRect shape, EmitState s)
    {
        s.Builder.PushClip(shape);
        var confined = s.Input.Under(shape.Rect);
        // Clipped out is not on screen either — the same three channels as a ScrollView.
        var outer = s.Press.Surface;
        // A box scrolls when its panel is cut to the room the window has for it, and only down.
        s.Press.Surface = s.Node.ScrollRange > 0 ? outer.Inside(shape.Rect, s.Input) : outer.Under(shape.Rect, s.Input);
        EmitChildren(s.UnderClip(shape.Rect, shape.Radii, down: s.Node.ScrollRange > 0) with { Input = confined });
        s.Press.Surface = outer;
        s.Builder.PopClip();
    }

    private void EmitSheet(SheetSurface sheetSurface, EmitState s)
    {
        // The child paints the cells, the selection, the active ring and the cell's editor, write-once in
        // the shared component, so web and native cannot drift. This node registers the input region and
        // paints the one mark that blinks, the entry's caret, over everything the child drew, as a code
        // surface paints its own.
        TellRoom(sheetSurface.OnRoomChanged, s);
        UnderSurface(s, sheetSurface.Model.FocusNode, sheetSurface.OnChanged)
            .Add(new SheetRegion(s.Node.Bounds, sheetSurface, PositionOf(s.Node)));
        // What the grid says now is announced as a polite live region's text is, recorded here because this
        // walk runs once a frame (#1081, the Visit(LiveRegion) arm says why); the semantics walk makes the
        // surface's field the region a shell marks live. A sheet that arrives says nothing, as on the web: its
        // field says where it is to a reader who reaches it (#1444).
        s.Input.Add(new LiveRegionMark(PositionOf(s.Node), "", LiveRegionUrgency.Polite, s.Node,
            sheetSurface.Announcement, ArrivesSilent: true));
        var children = s.Node.Children;
        if (children.Count > 0) Emit(s with { Node = children[0] });
        EmitCarets(s.Node, sheetSurface.Model.Carets, sheetSurface.CaretColor, s.Section, s.Mode, s.Contrast, s.Builder, s.Press);
        // The list and the notes over the carets and over the page, as a code surface's (#1024): a press there never
        // reaches the grid (#989).
        QueueOffers(s);
    }

    // An Overlay queues for the viewport pass — nothing renders in the page flow. Its child is
    // built there, in the overlay's own deferred slot, and only when the layer is shown.
    private void EmitOverlay(Overlay overlay, EmitState s)
    {
        s.Overlays.Add(new QueuedLayer(overlay, s.Node.Element as NodeElement, s.Press.InScrolledHeader,
            s.Press.CollapseFraction, StatesOfItsControl(s), s.Content, FocusChain: s.Input.FocusChain));
    }

    // Wave 3 anchored overlay: the anchor renders in flow; while Open, a SYNTHETIC overlay
    // layer carries [full-viewport filler (scrim Pressable when dismissible) + the panel
    // Positioned from the anchor's ABSOLUTE bounds] — pure reuse of the overlay machinery,
    // so panel pressables, hit routing and painter's order all come for free.
    private void EmitAnchored(Anchored anchored, EmitState s)
    {
        foreach (var child in s.Node)
            Emit(s with { Node = child });

        // Wave 3b hover reveal (the Tooltip mechanism): the anchor registers for the host's
        // pointer tracking; the panel opens while hovered — no scrim (leave = closed).
        var hoverOpen = false;
        if (anchored.OpenOnHover)
        {
            s.Input.Add(new HoverRegion(s.Node.Bounds, anchored, PositionOf(s.Node)));
            // By chain like every other hover read: hovering the TRIGGER inside is
            // hovering the anchored (CSS ancestor semantics), and the position survives the
            // rebuild its own opening causes.
            hoverOpen = s.Press.IsHovered(s.Node.Element, anchored);
        }
        // A text field a listbox hangs from is an editable combobox, whose list says the option the keyboard is
        // on from the field (#1088); a closed list says nothing, so its option is news when it opens.
        var comboField = anchored.PanelRole == AnchorPanelRole.Listbox ? ComboAnnouncement.FieldOf(s.Node)?.Element : null;
        if (!anchored.Open && !hoverOpen)
        {
            if (comboField is not null)
                s.Input.Add(ComboAnnouncement.Silent(PositionOf(s.Node), comboField, s.Node));
            return;
        }

        // Mega-menu dimming: ScrimStyle paints the outside-tap scrim (a full Box — veil
        // gradient, backdrop blur) instead of the invisible filler.
        var filler = new Box((anchored.ScrimStyle ?? default) with { Width = SizeValue.Fill, Height = SizeValue.Fill });
        var layer = new Stack();
        // Hover-open panels take no scrim: leaving the anchor closes them.
        var scrim = anchored.OnDismiss is { } dismiss && !hoverOpen ? new Pressable(filler, dismiss, label: "Dismiss") : null;
        layer.Add(scrim as VisualNode ?? filler);
        // Same rule for an anchored panel — a menu you opened with the keyboard has to be
        // closable with it. Hover-open panels are excluded: leaving closes them, and there is
        // nothing for Escape to do.
        if (anchored.OnDismiss is { } escapable && !hoverOpen)
            s.Input.Add(new ShortcutBinding(KeyChord.Escape, escapable));

        // The MinWidth goes ON the panel's own box when there is one, not on a wrapper around
        // it: a hugging wrapper clamps its own frame and its hugging child re-measures at
        // intrinsic width inside it — a 550dp panel whose option rows stayed 178dp wide. On
        // the panel itself, the Min/Max reflow hands the final width down to the rows, which
        // is also exactly what the web's min-width:100% does.
        var panel = !anchored.MatchAnchorWidth ? anchored.Panel
            : anchored.Panel is Box panelBox
                ? new Box(panelBox.Style with
                {
                    MinWidth = MathF.Max(panelBox.Style.MinWidth, s.Node.Bounds.Width),
                }, panelBox.Child)
                : new Box(new BoxStyle { MinWidth = s.Node.Bounds.Width }, anchored.Panel);
        var b = s.Node.Bounds;
        var gap = s.Node.Distance;
        // A panel at a point of the anchor (#1531): its top-left corner there, plus the gap on both axes, as a
        // menu opens where the pointer asked for it.
        var place = anchored.At is { } at
            ? new Positioned(panel, top: b.Y + at.Y + gap, start: b.X + at.X + gap)
            : anchored.Placement switch
        {
            AnchorPlacement.BottomEnd => new Positioned(panel, top: b.Bottom + gap, end: s.Motion.ViewportW - b.Right),
            AnchorPlacement.TopStart => new Positioned(panel, bottom: s.Motion.ViewportH - b.Y + gap, start: b.X),
            AnchorPlacement.TopEnd => new Positioned(panel, bottom: s.Motion.ViewportH - b.Y + gap, end: s.Motion.ViewportW - b.Right),
            AnchorPlacement.BottomCenter => new Positioned(CenteredOn(panel, b.Center.X), top: b.Bottom + gap, start: 0),
            AnchorPlacement.TopCenter => new Positioned(CenteredOn(panel, b.Center.X), bottom: s.Motion.ViewportH - b.Y + gap, start: 0),
            _ => new Positioned(panel, top: b.Bottom + gap, start: b.X),
        };
        layer.Add(place);
        // What the LAYER is to a reader. It is Photon's own device, the web has none (its panel sits
        // in the page), so it is a dialog exactly when the PANEL is one: the calendar a date picker
        // opens, whose focus moves inside, which the web also calls role="dialog" (LowerAnchored).
        // A menu's, a listbox's and a tooltip's layer is no stop at all, and their own items say what
        // they are. The layer was a modal one by default, which read as an unnamed group in front of
        // every open menu and select, and would have read as a DIALOG once a modal layer became one
        // (#501). Nothing else on Photon reads the flag: the pointer only ever hits registered
        // regions, so the scrim's tap-outside is the scrim's, not the layer's.
        //
        // The layer is the anchored node's DEFERRED slot: built when it is shown, as the panel inside it
        // always was, so a component in an open menu keeps its state from frame to frame and one in a
        // closed menu leaves the tree.
        s.Overlays.Add(new QueuedLayer(new Overlay(layer, modal: anchored.PanelRole == AnchorPanelRole.Dialog),
            s.Node.Element as NodeElement, s.Press.InScrolledHeader, s.Press.CollapseFraction,
            StatesOfItsControl(s), s.Content,
            comboField is null ? null : new ComboAnnouncement(PositionOf(s.Node), comboField, s.Node, anchored.ActiveIndex),
            Panel: AnchoredPanel.Of(anchored, panel, place, b, gap), FocusChain: s.Input.FocusChain,
            Scrim: scrim as VisualNode ?? filler));
    }


    // Loop motion: translate the subtree by the frame-clock offset (spec §06 transform-only).
    /// <summary>
    /// A value that moves (#1559) draws the child its run built, and keeps the frames coming while the run moves, as a
    /// transition does. The end of a run is told here, in the frame that drew the resting value, and only in a tree
    /// that is drawn again, as an <see cref="InView"/> reports: a tree laid out once would tell it to nobody.
    /// </summary>
    private void EmitAnimated(AnimatedBuilder node, EmitState s)
    {
        if (NodeStates.Find<ValueAnimation>(s.Node.Element) is { } animation)
        {
            double now = s.Motion.TimeMs;
            if (animation.IsMoving(now)) s.Motion.Active = true;
            if (s.Press.ReportsInView && animation.TakeEnd(now)) node.OnEnd?.Invoke();
        }

        Descend(s);
    }

    /// <summary>
    /// A loop (#713) reads its value from the <see cref="CurveSimulation"/> an <see cref="AnimatedBuilder"/> would hand
    /// its builder for the same motion, at the frame's time plus its phase, and applies it by its effect: a translate
    /// by a fraction of the node's own width (CSS <c>translateX(%)</c> has the same base), a scale about the node's
    /// centre (CSS centres <c>transform-origin</c>), or a group-opacity layer over the subtree (CSS <c>opacity</c> on
    /// the wrapper, so overlapping children never blend twice). Reduce Motion draws the child as it is, or nothing where
    /// the loop hides at rest, and asks for no frame.
    /// </summary>
    private void EmitLoopMotion(LoopMotion loop, EmitState s)
    {
        if (s.Motion.Reduced && loop.HideAtRest) return;
        var bounds = s.Node.Bounds;
        var value = LoopValue(loop, bounds.Width, s.Motion);
        // A scale of 0 draws nothing, and its matrix has no inverse for the input under it to hit-test through.
        if (value == 0 && loop.Effect == LoopEffect.Scale) return;
        // The centre a scale keeps is the one the box has where it lands on its pixels, as Chrome keeps it: about the
        // centre it was laid out with, a ring left the still dot inside it by half a pixel times its growth.
        var centre = loop.Effect == LoopEffect.Scale ? s.Builder.OnDevicePixels(bounds).Center : default;
        Matrix2D? matrix = value is not { } v ? null : loop.Effect switch
        {
            LoopEffect.SlideX when v != 0 => Matrix2D.Translation(v * bounds.Width, 0),
            LoopEffect.Scale when v != 1 => Matrix2D.Translation(-centre.X, -centre.Y)
                * Matrix2D.Scale(v, v)
                * Matrix2D.Translation(centre.X, centre.Y),
            _ => null,
        };
        float? opacity = value is { } o && loop.Effect == LoopEffect.Fade && o < 1 ? MathF.Max(o, 0) : null;
        var input = s.Input;
        // A loop that slides or scales is a transform for as long as it runs, the instant it leaves the child in place
        // included, as an animated `scale(1)` is one in CSS: read off the matrix, a window's pattern jumped for that frame.
        var moved = s.UnderTransform || (value is not null && loop.Effect != LoopEffect.Fade);
        if (matrix is { } m)
        {
            // A slide is a place, and a scale is of the paint: a dot that pulses keeps its shape and its centre.
            if (loop.Effect == LoopEffect.Scale) s.Builder.PushPaintTransform(m);
            else s.Builder.PushTransform(m);
            input = input.Under(m);
        }
        // Neither end of the layer is paint of the loop's (PointerTargets).
        if (opacity is { } alpha) s.Builder.PushLayer(alpha);
        s.Input.Targets.Settle(s.Builder.CommandCount);
        foreach (var child in s.Node)
            Emit(s with { Node = child, Input = input, UnderTransform = moved });
        if (opacity is not null) s.Builder.PopLayer();
        s.Input.Targets.Settle(s.Builder.CommandCount);
        if (matrix is not null) s.Builder.Pop();
    }

    private void EmitPresence(Presence presence, EmitState s)
    {
        // Enter motion (spec §06): a mid-entrance subtree paints inside a GROUP-opacity layer
        // (CSS-opacity semantics — overlapping children never double-blend) with the SlideUp
        // rise as a paint-only translate. Reduce Motion drops the movement (the store already
        // shortened the clock to the crossfade) — fade only, exactly the web media query.
        // Settled subtrees paint plainly (no layer cost at rest). Either way, the commands are
        // SNAPSHOTTED onto the presence's position — the frame its position leaves in replays them
        // as the exit (a mid-enter departure carries its inner layer, so the cross-fade composes).
        var start = s.Builder.CommandCount;
        var entering = s.Node.Presence < 1f;
        var rise = entering && presence.Enter == PresenceMotion.SlideUp && !s.Motion.Reduced
            ? (1f - s.Node.Presence) * Presence.SlideDistance
            : 0f;
        var input = s.Input;
        var moved = s.UnderTransform;
        if (rise != 0)
        {
            var matrix = Matrix2D.Translation(0, rise);
            s.Builder.PushTransform(matrix);
            input = input.Under(matrix);
            moved = true;
        }
        // Neither end of the layer is paint of the presence's (PointerTargets).
        if (entering) s.Builder.PushLayer(s.Node.Presence);
        s.Input.Targets.Settle(s.Builder.CommandCount);
        foreach (var child in s.Node)
            Emit(s with { Node = child, Input = input, UnderTransform = moved });
        if (entering) s.Builder.PopLayer();
        s.Input.Targets.Settle(s.Builder.CommandCount);
        if (rise != 0) s.Builder.Pop();
        if (s.Motion.Presences is { } presences && s.Node.Element is { } at)
            presences.Snapshot(at, presence.Enter, s.Builder.PictureFrom(start), start);
    }

    /// <summary>Centers a panel on the anchor's X WITHOUT measuring it: a symmetric fixed-width
    /// row around the center point with Main=Center (panels wider than 2× the center overflow —
    /// the documented flip/clamp fence).</summary>
    private static VisualNode CenteredOn(VisualNode panel, float centerX)
    {
        var row = new Row(gap: 0) { Main = MainAlign.Center, Width = 2 * centerX };
        row.Add(panel);
        return row;
    }

    /// <summary>One edge of a partial border: the full outline, clipped to that edge's band.</summary>
    /// <summary>The overlap of two rectangles, or an empty one where they do not meet.</summary>
    private static Rect Intersect(Rect a, Rect b)
    {
        var x = MathF.Max(a.X, b.X);
        var y = MathF.Max(a.Y, b.Y);
        var right = MathF.Min(a.X + a.Width, b.X + b.Width);
        var bottom = MathF.Min(a.Y + a.Height, b.Y + b.Height);
        return right <= x || bottom <= y ? new Rect(x, y, 0, 0) : new Rect(x, y, right - x, bottom - y);
    }

    /// <summary>The curve of a loop made with none: the identity, which <see cref="CurveEvaluator.Ease"/> answers
    /// without solving.</summary>
    private static readonly Curve LinearLoop = new(0, 0, 1, 1);

    /// <summary>
    /// The loop's value at the scope's clock, in its effect's unit: what a <see cref="CurveSimulation"/> with the loop's
    /// endpoints, period, curve and repeat answers at the frame's time plus <see cref="LoopMotion.Phase"/> of the
    /// period. Null when the loop stands still, under Reduce Motion, with no period, or as a slide with no width to
    /// slide by; a value that moves keeps the frame active.
    /// </summary>
    private static float? LoopValue(LoopMotion loop, float width, MotionScope motion)
    {
        if (motion.Reduced || loop.DurationMs <= 0) return null;
        if (loop.Effect == LoopEffect.SlideX && width <= 0) return null;
        motion.Active = true;
        var simulation = new CurveSimulation(loop.From, loop.To, loop.DurationMs, loop.Curve ?? LinearLoop, loop.Repeat);
        return (float)simulation.X((motion.TimeMs + (loop.Phase * loop.DurationMs)) / 1000.0);
    }
}
