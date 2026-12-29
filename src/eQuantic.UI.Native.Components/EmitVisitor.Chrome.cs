using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The box itself: its background, border, shadow and the two paint-only channels a
/// <c>Transition</c> glides (opacity and transform). Every other family draws INSIDE one of these.
/// </summary>
internal sealed partial class EmitVisitor
{
    // Everything a box paints is its EFFECTIVE style: its own, with the diff of every state it is in
    // laid over it — every member, not the colours alone (#504, #508).

    /// <summary>
    /// The chrome a style draws, at the node's bounds: a box's, and a pinned header's while its
    /// surface is scrolled (<paramref name="box"/> null), which is its scrolled diff over
    /// <see cref="Pinned.ScrolledBase"/> (#506). A control's pending fill and ring are a BOX's to
    /// take, the first one under the control, so a header leaves them where they are.
    /// </summary>
    private void EmitStyledChrome(BoxStyle style, Box? box, EmitState s)
    {
        if (style.Cursor != PointerCursor.Default)
            s.Input.Add(new CursorRegion(s.Node.Bounds, style.Cursor));

        // Spec S3 frosted glass: the backdrop blurs FIRST — under the shadow and the box's
        // own translucent fill (the engine consumes this as a pass split).
        if (style.BackdropBlur > 0)
            s.Builder.BackdropBlur(new RRect(s.Node.Bounds, style.CornerRadius), style.BackdropBlur);

        // Spec S6 — honoured: `BoxStyle.Transition` glides colours, opacity, transform and
        // shadow under the box's own spec (the Anchored/Pinned/Text siblings still snap, and
        // a gradient fill snaps: only solid tokens interpolate). Size glides in layout.
        // Spec S1 FENCE: a gradient's `Via` midpoint is ignored — the shader interpolates two
        // stops, so native paints From→To until the 3-stop paint lands.

        // §05: the analytic shadow draws under the fill (one per node, theme-resolved).
        if (TransitionClock.Only(style.Transition, StyleChannels.Shadow) is { } shadowSpec
            && s.Motion.Transitions is { } st)
        {
            // The elevation's shadow glides as its resolved components, so a card that lifts
            // from level 1 to 3 on hover grows its shadow instead of swapping it — and one
            // that drops to 0 fades it, which "if (Elevation > 0)" alone could never draw.
            // Level 0 is a real spec — zero geometry and a TRANSPARENT colour — so there is
            // no special case to write: asking the theme for the level the box declares
            // gives the right target every time, and the alpha fades with the geometry the
            // way `box-shadow: none` interpolates in CSS.
            var target = s.Theme.Elevation(style.Elevation);
            var at = s.Node.Element;
            var offsetY = st.Resolve(at, GlideChannel.ElevationOffsetY, target.OffsetY, s.Motion.TimeMs, shadowSpec, s.Motion.Reduced);
            var blur = st.Resolve(at, GlideChannel.ElevationBlur, target.Blur, s.Motion.TimeMs, shadowSpec, s.Motion.Reduced);
            var spread = st.Resolve(at, GlideChannel.ElevationSpread, target.Spread, s.Motion.TimeMs, shadowSpec, s.Motion.Reduced);
            var shadowColor = st.ResolveColor(at, GlideChannel.ElevationColor, target.Color.Resolve(s.Mode, s.Contrast),
                s.Motion.TimeMs, shadowSpec, s.Motion.Reduced);
            if (blur > 0 || offsetY != 0 || spread != 0)
            {
                s.Builder.ShadowRRect(new RRect(s.Node.Bounds, style.CornerRadius),
                    offsetY, blur, spread, shadowColor);
            }
        }
        else if (style.Elevation > 0)
        {
            // The plain path, byte-for-byte what it was: no transition, no tracks.
            var spec = s.Theme.Elevation(style.Elevation);
            if (!spec.IsNone)
            {
                s.Builder.ShadowRRect(new RRect(s.Node.Bounds, style.CornerRadius),
                    spec.OffsetY, spec.Blur, spec.Spread, spec.Color.Resolve(s.Mode, s.Contrast));
            }
        }

        // CUSTOM shadow (glows, halos): the same analytic rrect shadow with the caller's
        // full spec — composes with the neutral elevation above. Lists draw in order. A shadow
        // with no geometry draws nothing, and the web leaves it out of its list the same way.
        // Under a Transition over the shadow channel the list GLIDES, position by position (#508).
        if (TransitionClock.Only(style.Transition, StyleChannels.Shadow) is { } customSpec
            && s.Motion.Transitions is { } customClock)
        {
            GlideCustomShadows(s, style, customSpec, customClock);
        }
        else
        {
            if (style.Shadow is { IsNone: false } custom)
            {
                s.Builder.ShadowRRect(new RRect(s.Node.Bounds, style.CornerRadius),
                    custom.OffsetY, custom.Blur, custom.Spread, custom.Color.Resolve(s.Mode, s.Contrast));
            }
            if (style.Shadows is { Count: > 0 } customList)
            {
                foreach (var entry in customList)
                {
                    if (entry.IsNone) continue;
                    s.Builder.ShadowRRect(new RRect(s.Node.Bounds, style.CornerRadius),
                        entry.OffsetY, entry.Blur, entry.Spread, entry.Color.Resolve(s.Mode, s.Contrast));
                }
            }
        }

        // The pressed fill beats the hover's (§10) inside the effective style itself: its Pressed diff
        // is laid over its hover and its focus, so the fill drawn is the state's (#616). A state's fill
        // replaces the whole of the box's (#2528).
        var fill = style.Background;
        var borderColor = style.BorderColor;
        var borderWidth = style.BorderWidth;
        // Spec S5: hover-reactive boxes register for the host's pointer tracking. Inside an enabled
        // control the hover is the control's, which registers its own region, so a box there adds
        // none: it would be tracked and never read (#614).
        if (box?.Style.Hover is { IsEmpty: false } && s.Press.ControlHovered is null)
            s.Input.Add(new HoverRegion(s.Node.Bounds, box, PositionOf(s.Node)));

        // Colours glide as resolved sRGB (what CSS does), wrapped back into a token that
        // resolves the same in both modes — the interpolation already picked the mode.
        if (TransitionClock.Only(style.Transition, StyleChannels.Colors) is { } colorSpec
            && s.Motion.Transitions is { } colorClock)
        {
            var at = s.Node.Element;
            // A member the box's collapsed look names follows the scroll without the transition (#1558): the fill and the
            // border are two members of this one channel, and each is left out on its own.
            var collapsed = box?.Style.Collapsed;
            // Only a colour glides, to a colour: any other fill swaps at once, as CSS types background-image as
            // discrete, and forgets the colour it was gliding, so the next colour starts where it is (#2528).
            if (fill is SolidBrush solid && collapsed?.Background is null)
                fill = new SolidBrush(new ColorToken(colorClock.ResolveColor(at, GlideChannel.Background,
                    solid.Color.Resolve(s.Mode, s.Contrast), s.Motion.TimeMs, colorSpec, s.Motion.Reduced)))
                { Area = solid.Area, ClipTo = solid.ClipTo };
            else if (fill is not (null or SolidBrush))
                colorClock.ResolveColor(at, GlideChannel.Background, default, s.Motion.TimeMs, null, s.Motion.Reduced);
            if (collapsed?.BorderColor is null)
                borderColor = new ColorToken(colorClock.ResolveColor(at, GlideChannel.Border, borderColor.Resolve(s.Mode, s.Contrast), s.Motion.TimeMs, colorSpec, s.Motion.Reduced));
        }

        EmitChrome(s, s.Node.Bounds, fill, style.CornerRadius, borderColor, borderWidth,
            s.Node.Padding, style.BorderSides, style.InsetHighlight);

        // Focus double ring (spec §01): 2dp Surface gap + 2dp FocusRing OUTSIDE the control, following the radius of
        // the box that fills it, a state's and a glide's included (#2569).
        if (box is not null) PlaceRing(s, style.CornerRadius);
    }

    /// <summary>
    /// The style a pinned header draws its chrome with (#506), or null when it draws none: its
    /// <c>ScrolledStyle</c> over <see cref="Pinned.ScrolledBase"/> while the surface it pins to has
    /// scrolled past the threshold. Under a <c>Transition</c> it draws the base at rest too, with the
    /// diff's own fill at alpha 0 where it has one, so the veil glides in AND out, as the web's
    /// <c>background-color</c> glides to its initial transparent when the rule stops applying. Its own
    /// colour rather than transparent black: Photon interpolates without premultiplying, and toward
    /// black the veil darkened as it faded, where the browser keeps its hue.
    /// </summary>
    private static BoxStyle? PinnedStyle(Pinned pinned, bool scrolled)
    {
        if (pinned.ScrolledStyle is not { IsEmpty: false } diff) return null;
        if (!scrolled && pinned.Transition is null) return null;
        var resting = Pinned.ScrolledBase with
        {
            // A colour fades in from itself at alpha 0; any other fill swaps in when the surface scrolls (#2528).
            Background = diff.Background is SolidBrush veil ? veil.WithOpacity(0) : null,
            Transition = pinned.Transition,
        };
        return scrolled ? Over(resting, diff) : resting;
    }

    /// <summary>The pending ring is this node's when the node stands where the ring goes: drawn now, outside it, or kept
    /// for the end of the control's subtree when the clips around it leave it no room there (#2807).</summary>
    private static void PlaceRing(in EmitState s, CornerRadii radii)
    {
        if (s.Ring is not { Placed: false } ring || ring.Around != s.Node.Resting) return;
        // A box a state resizes fills its control at rest, and the ring is around it as it is drawn (#2569).
        ring.Around = s.Node.Bounds;
        PlaceRing(s, ring, radii);
    }

    private static void PlaceRing(in EmitState s, PendingRing ring, CornerRadii radii)
    {
        ring.Placed = true;
        ring.Under = s.Input.Transform;
        ring.Inside = ClipRoom.InsideFor(ring.Room, ring.Around, ring.Under, radii);
        if (ring.Inside is null) FocusRing(s, ring.Around, radii);
    }

    /// <summary>The focused control's subtree is drawn. One no box fills, a text, an image or a row of them, has its ring
    /// around what it holds all the same, as the web's is on the control's child (#2830), and one with no room outside has
    /// it over that, moved as the box it goes in was, in the colours of the section the control stands in: the web draws
    /// that one on the control too.</summary>
    private static void EndRing(in EmitState s, PendingRing ring)
    {
        if (!ring.Placed) PlaceRing(s, ring, default);
        if (ring.Inside is not { } inside || inside.Bounds.IsEmpty) return;
        var moved = ring.Under != s.Input.Transform;
        if (moved)
        {
            // From the box's own space to the control's: the ones around the control are drawn under already.
            if ((s.Input.Transform ?? Matrix2D.Identity).Invert() is not { } toControl) return;
            s.Builder.PushTransform((ring.Under ?? Matrix2D.Identity) * toControl);
        }
        var (bounds, radii) = inside;
        // The middle of a line two wide: of a sliver thinner than that, its own middle.
        var least = MathF.Min(bounds.Width, bounds.Height);
        StrokeRing(s, bounds.Inflate(-MathF.Min(1, least / 2)), Grown(radii, -1), s.Section.FocusRing);
        // What is left of a sliver has no middle for the second line.
        if (least > 6) StrokeRing(s, bounds.Inflate(-3), Grown(radii, -3), s.Section.Surface);
        if (moved) s.Builder.Pop();
    }

    /// <summary>
    /// The focus ring of spec §01, from ONE place: 2dp of Surface then 2dp of FocusRing outside the
    /// control, in the colours of the section it stands in, each following its radius.
    /// </summary>
    private static void FocusRing(in EmitState s, Rect bounds, CornerRadii radii)
    {
        StrokeRing(s, bounds.Inflate(1), Grown(radii, 1), s.Section.Surface);
        StrokeRing(s, bounds.Inflate(3), Grown(radii, 3), s.Section.FocusRing);
    }

    private static void StrokeRing(in EmitState s, Rect bounds, CornerRadii radii, ColorToken color) =>
        s.Builder.StrokeRRect(new RRect(bounds, radii), 2, Paint.Solid(color.Resolve(s.Mode, s.Contrast)));

    private static CornerRadii Grown(CornerRadii radii, float by) => new(
        MathF.Max(0, radii.TopLeft + by), MathF.Max(0, radii.TopRight + by),
        MathF.Max(0, radii.BottomRight + by), MathF.Max(0, radii.BottomLeft + by));

    private void EmitFlexBackground(FlexNode flex, EmitState s)
    {
        EmitChrome(s, s.Node.Bounds, flex.Background, flex.CornerRadius, default, 0);
    }

    private static void EmitChrome(in EmitState s, Rect bounds, Brush? fill, CornerRadii radius,
        ColorToken borderColor, float borderWidth,
        ResolvedInsets padding = default, BorderSides sides = BorderSides.All, ColorToken? insetHighlight = null)
    {
        if (bounds.IsEmpty) return;
        var (mode, contrast, builder) = (s.Mode, s.Contrast, s.Builder);

        // The fill, each kind of it placed in the box's areas and clipped to them (BrushPainter): a colour and
        // gradients over the whole box, a layered brush from its first layer to its last, as the web lays the last
        // of them first (#2528).
        fill?.Accept(BrushPainter.Shared, new BrushLayer(s, PatternPlacement.Of(bounds, radius, borderWidth, sides, padding)));

        // The inner top highlight draws over every background layer and under the border: CSS paints an inset shadow
        // inside the padding box, above the background (#1036).
        if (insetHighlight is { } highlight)
            EmitInsetHighlight(bounds, radius, highlight, borderWidth, sides, mode, contrast, builder);

        if (borderWidth > 0 && sides != BorderSides.None)
        {
            var color = borderColor.Resolve(mode, contrast);
            if (color.A > 0)
            {
                // Borders draw INSIDE the bounds (spec fence). The engine stroke is centered, so a
                // centered stroke on the half-width-deflated shape covers exactly [0, w] inward.
                var stroke = new RRect(bounds.Inflate(-borderWidth / 2), radius.Deflate(borderWidth / 2));

                if (sides == BorderSides.All)
                {
                    builder.StrokeRRect(stroke, borderWidth, Paint.Solid(color));
                }
                else
                {
                    // Only SOME edges: stroke the whole outline, clipped to the band each present
                    // edge occupies. Clipping rather than filling rectangles is what keeps a rounded
                    // box's partial border curving with its corners instead of cutting across them.
                    //
                    // FENCE (stated on BoxStyle.BorderSides): where a present edge meets an absent
                    // one this squares the corner and CSS mitres it. At radius 0 — a section rule,
                    // an accent bar, a table cell, which is what partial borders are for — the two
                    // are identical.
                    EmitBorderEdge(sides, BorderSides.Top, bounds, borderWidth, stroke, color, builder,
                        b => new Rect(b.X, b.Y, b.Width, borderWidth));
                    EmitBorderEdge(sides, BorderSides.Bottom, bounds, borderWidth, stroke, color, builder,
                        b => new Rect(b.X, b.Y + b.Height - borderWidth, b.Width, borderWidth));
                    EmitBorderEdge(sides, BorderSides.Start, bounds, borderWidth, stroke, color, builder,
                        b => new Rect(b.X, b.Y, borderWidth, b.Height));
                    EmitBorderEdge(sides, BorderSides.End, bounds, borderWidth, stroke, color, builder,
                        b => new Rect(b.X + b.Width - borderWidth, b.Y, borderWidth, b.Height));
                }
            }
        }
    }

    /// <summary>
    /// <see cref="BoxStyle.InsetHighlight"/>, the 1dp inner top highlight: a hairline fill clipped to the top edge of
    /// the box's inner rrect, which is the web's <c>inset 0 1px 0</c> box-shadow entry. The inner rrect is the padding
    /// box an inset shadow paints in: past the border on each side that has one, its corners rounded by the outer
    /// radius less that border, as CSS's inner border radius is. Clipping the rule to it keeps the highlight inside a
    /// rounded corner (#1036).
    /// </summary>
    private static void EmitInsetHighlight(Rect bounds, CornerRadii radius, ColorToken highlight, float borderWidth,
        BorderSides sides, ThemeMode mode, ContrastLevel contrast, DisplayListBuilder builder)
    {
        var color = highlight.Resolve(mode, contrast);
        if (color.A == 0) return;

        // The padding box, where CSS paints an inset shadow: the same area a pattern is placed in by default.
        var padding = PatternPlacement.Of(bounds, radius, borderWidth, sides, default).Padding;
        var (inner, radii) = (padding.Rect, padding.Radii);
        if (inner.Width <= 0 || inner.Height <= 0) return;

        builder.PushClip(new RRect(inner, radii));
        builder.FillRect(new Rect(inner.X, inner.Y, inner.Width, Math.Min(1, inner.Height)), Paint.Solid(color));
        builder.PopClip();
    }

    private static void EmitBorderEdge(BorderSides sides, BorderSides edge, Rect bounds, float width,
        RRect stroke, Color color, DisplayListBuilder builder, Func<Rect, Rect> band)
    {
        if (!sides.HasFlag(edge)) return;

        builder.PushClip(new RRect(band(bounds)));
        builder.StrokeRRect(stroke, width, Paint.Solid(color));
        builder.PopClip();
    }

    /// <summary>
    /// The identity, spelled through the PRIMARY constructor. <c>new Transform2D()</c> is the record
    /// struct's parameterless constructor and zeroes every field — ScaleX = ScaleY = 0 — which drew
    /// every box that declared no transform at zero size: an empty golden, found by 81 of them.
    /// </summary>
    private static readonly Transform2D IdentityTransform = new(ScaleX: 1, ScaleY: 1);

    /// <summary>
    /// The custom shadows under a <c>Transition</c> over the shadow channel: the single one first,
    /// then the list, as the web writes them, each position gliding its offset, blur, spread and
    /// colour as the elevation's shadow glides. A position the list gained on a box drawn before is
    /// seeded at nothing so it glides in, and one it lost glides out to a transparent shadow of its
    /// last colour before it stops being drawn: the padding CSS gives the shorter of two lists.
    /// </summary>
    private static void GlideCustomShadows(in EmitState s, in BoxStyle style, TransitionSpec spec, TransitionClock clock)
    {
        // The positions are the shadows that DRAW: the web's list leaves a shadow with no geometry
        // out, so CSS pairs the ones around it, and so does this (#508).
        var count = Drawn(style);
        var at = s.Node.Element;
        var known = clock.ShadowsDrawn(at);
        var positions = Math.Max(known ?? count, count);
        var time = s.Motion.TimeMs;
        var reduced = s.Motion.Reduced;
        var leaving = false;
        for (var i = 0; i < positions; i++)
        {
            var offsetTrack = new TrackKey(GlideChannel.ShadowOffsetY, i);
            var blurTrack = new TrackKey(GlideChannel.ShadowBlur, i);
            var spreadTrack = new TrackKey(GlideChannel.ShadowSpread, i);
            var colorTrack = new TrackKey(GlideChannel.ShadowColor, i);
            ShadowSpec? target = i < count ? DrawnAt(style, i) : null;
            Color color;
            if (target is { } shown)
            {
                color = shown.Color.Resolve(s.Mode, s.Contrast);
                // New in a list drawn before: start from nothing, then glide to the target.
                if (known is not null && clock.Target(at, offsetTrack) is null)
                {
                    clock.Resolve(at, offsetTrack, 0, time, spec, reduced);
                    clock.Resolve(at, blurTrack, 0, time, spec, reduced);
                    clock.Resolve(at, spreadTrack, 0, time, spec, reduced);
                    clock.ResolveColor(at, colorTrack, color with { A = 0 }, time, spec, reduced);
                }
            }
            else
            {
                // Gone from the list: fade the colour it had, rather than toward black.
                color = (clock.TargetColor(at, colorTrack) ?? default) with { A = 0 };
            }
            var offsetY = clock.Resolve(at, offsetTrack, target?.OffsetY ?? 0, time, spec, reduced);
            var blur = clock.Resolve(at, blurTrack, target?.Blur ?? 0, time, spec, reduced);
            var spread = clock.Resolve(at, spreadTrack, target?.Spread ?? 0, time, spec, reduced);
            var shadowColor = clock.ResolveColor(at, colorTrack, color, time, spec, reduced);
            var visible = (blur > 0 || offsetY != 0 || spread != 0) && shadowColor.A > 0;
            if (target is null && visible) leaving = true;
            if (visible)
                s.Builder.ShadowRRect(new RRect(s.Node.Bounds, style.CornerRadius), offsetY, blur, spread, shadowColor);
        }
        clock.RememberShadowsDrawn(at, leaving ? positions : count);
    }

    /// <summary>How many custom shadows a box draws: those with geometry, the single one first.</summary>
    private static int Drawn(in BoxStyle style)
    {
        var count = style.Shadow is { IsNone: false } ? 1 : 0;
        if (style.Shadows is { } list)
            for (var i = 0; i < list.Count; i++)
                if (!list[i].IsNone) count++;
        return count;
    }

    /// <summary>The custom shadow a box draws at <paramref name="position"/>, counting only those
    /// <see cref="Drawn"/> counts.</summary>
    private static ShadowSpec DrawnAt(in BoxStyle style, int position)
    {
        if (style.Shadow is { IsNone: false } single)
        {
            if (position == 0) return single;
            position--;
        }
        var list = style.Shadows!;
        for (var i = 0; i < list.Count; i++)
        {
            if (list[i].IsNone) continue;
            if (position == 0) return list[i];
            position--;
        }
        throw new ArgumentOutOfRangeException(nameof(position));
    }

    /// <summary>
    /// The style a box paints with this frame: its own, with each active state's diff laid over it
    /// in the handoff's order — its header's scroll, then its header's collapse, then its own hover, then its
    /// control's focus, then its control's press, so a press beats a focus, a focus beats a hover and a hover beats
    /// the collapse and the scroll, member by member, as the web's selectors do by specificity (#508, #1769, #1558). A state
    /// is active when the host tracks it (the hover chain by position,
    /// the control's scope for focus and press) or a <see cref="Simulated"/> node pictures it. One
    /// answer for both halves of the box, the wrapper that fades and moves it and the chrome that
    /// fills, borders and shadows it, so the two cannot disagree about what state the box is in.
    /// </summary>
    private static BoxStyle EffectiveStyle(Box box, in EmitState s)
    {
        var press = s.Press;
        // The states in force (ControlStates, which the measure asks too): the nearest header's scroll, the hover, the
        // control's focus and its press.
        var states = press.Of(box.Style, box, s.Node.Element);
        // The radii each look is drawn with (#2569), held as the web writes them.
        var corners = new StateCorners(box.Style);
        var style = box.Style with { CornerRadius = corners.Resting };
        // The nearest header's scroll, under every state of the box's own and its control's (#1769).
        if (states.Scrolled is { } scrolled) style = Lay(style, scrolled, corners);
        // The nearest collapsing header's collapse, over the scroll and under every state (#1558). A member it names follows
        // the scroll exactly, so it leaves the box's transition wherever the box is, in a header or not.
        if (box.Style.Collapsed is { IsEmpty: false } collapsed)
        {
            if (press.CollapseFraction is { } fraction)
                style = new CollapsedLook(box.Style, collapsed, fraction, states.Hover, states.Focus, states.Pressed,
                    s.Ink(null), s.Theme, s.Mode, s.Contrast).Over(style);
            if (style.Transition is { } transition)
                style = style with { Transition = transition with { Channels = transition.Channels & ~CollapsedLook.Follows(collapsed) } };
        }
        if (states.Hover is { } hover) style = Lay(style, hover, corners);
        if (states.Focus is { } focus) style = Lay(style, focus, corners);
        if (states.Pressed is { } pressed) style = Lay(style, pressed, corners);
        return style;
    }

    /// <summary>A state of the box's own laid over it (<see cref="Over"/>), with the radii that state is drawn with, which
    /// a state that changes only the size changes too (#2569).</summary>
    private static BoxStyle Lay(in BoxStyle style, StyleDiff diff, in StateCorners corners) =>
        Over(style, diff) with { CornerRadius = corners.Of(diff) ?? style.CornerRadius };

    /// <summary>
    /// The radii the chrome, the clip and the focus ring draw this frame (#2569): the effective style's, each corner gliding
    /// on a track of its own under the geometry channel, and, for a box that holds its radii, none past half the shorter
    /// side of the rectangle this frame draws, which a size that is gliding passes through.
    /// </summary>
    private static CornerRadii DrawnCorners(in BoxStyle style, Box? box, in EmitState s)
    {
        var radii = style.CornerRadius;
        var at = s.Node.Element;
        // Corners the box's collapsed look names follow the scroll without the transition, as its other members do (#1558).
        if (box?.Style.Collapsed?.CornerRadius is null
            && s.Motion.Transitions is { } clock
            && TransitionClock.Only(style.Transition, StyleChannels.Size) is { } spec)
        {
            var (time, reduced) = (s.Motion.TimeMs, s.Motion.Reduced);
            radii = new CornerRadii(
                clock.Resolve(at, new TrackKey(GlideChannel.Corner, 0), radii.TopLeft, time, spec, reduced),
                clock.Resolve(at, new TrackKey(GlideChannel.Corner, 1), radii.TopRight, time, spec, reduced),
                clock.Resolve(at, new TrackKey(GlideChannel.Corner, 2), radii.BottomRight, time, spec, reduced),
                clock.Resolve(at, new TrackKey(GlideChannel.Corner, 3), radii.BottomLeft, time, spec, reduced));
        }
        if (box is null || !new StateCorners(box.Style).Holds) return radii;
        var half = MathF.Min(s.Node.Bounds.Width, s.Node.Bounds.Height) / 2;
        return new CornerRadii(MathF.Min(radii.TopLeft, half), MathF.Min(radii.TopRight, half),
            MathF.Min(radii.BottomRight, half), MathF.Min(radii.BottomLeft, half));
    }

    /// <summary>
    /// A state's diff over the base: each member the diff sets replaces the base's, and its custom
    /// shadows replace BOTH of the base's (<c>Shadow</c> and <c>Shadows</c>), as on the web, where
    /// the state writes the box-shadow list again from the same parts.
    /// </summary>
    internal static BoxStyle Over(in BoxStyle style, StyleDiff diff) => style with
    {
        Background = diff.Background ?? style.Background,
        CornerRadius = diff.CornerRadius ?? style.CornerRadius,
        Foreground = diff.Foreground ?? style.Foreground,
        BorderColor = diff.BorderColor ?? style.BorderColor,
        BorderWidth = diff.BorderWidth ?? style.BorderWidth,
        Elevation = diff.Elevation ?? style.Elevation,
        Opacity = diff.Opacity ?? style.Opacity,
        BackdropBlur = diff.BackdropBlur ?? style.BackdropBlur,
        Transform = diff.Transform ?? style.Transform,
        Shadow = diff.Shadows is null ? style.Shadow : null,
        Shadows = diff.Shadows ?? style.Shadows,
    };

    /// <summary>The five components of a transform, each its own track — so a rotate-and-scale
    /// hover glides both together under one spec, and removing the transform glides back to identity.</summary>
    private static Transform2D GlideTransform(TransitionClock? clock, Element? at, Transform2D target,
        double timeMs, TransitionSpec? spec, bool reduced)
    {
        if (clock is null) return target;
        return new Transform2D(
            clock.Resolve(at, GlideChannel.TranslateX, target.TranslateX, timeMs, spec, reduced),
            clock.Resolve(at, GlideChannel.TranslateY, target.TranslateY, timeMs, spec, reduced),
            clock.Resolve(at, GlideChannel.Rotation, target.RotationDegrees, timeMs, spec, reduced),
            clock.Resolve(at, GlideChannel.ScaleX, target.ScaleX, timeMs, spec, reduced),
            clock.Resolve(at, GlideChannel.ScaleY, target.ScaleY, timeMs, spec, reduced));
    }

    /// <summary>
    /// The matrix a box draws its subtree under this frame: its effective transform (a state's
    /// included) where its transition has glided it, about its centre. Null for a node that is no
    /// box, or a box drawn where it was laid out. Asking twice in a frame answers the same: a glide
    /// resolves to the same value at the same time. The box's states are read as ITS OWN emission
    /// reads them, through its node: read through the pressable's, a hover lift never reached the
    /// pressable's target, since no hover region carries a pressable's position.
    /// </summary>
    private static Matrix2D? DrawnUnder(LayoutNode node, in EmitState s)
    {
        if (node.Source is not Box box) return null;
        var style = EffectiveStyle(box, s with { Node = node });
        // A fraction is of the box as laid out, so it becomes units here, before the glide: the
        // transition then animates one offset, whatever mix of the two the states declare (#614).
        var transform = (style.Transform ?? IdentityTransform).Resolved(node.Bounds.Width, node.Bounds.Height);
        if (style.Transition is { } glide && s.Motion.Transitions is { } store
            && (glide.Channels & StyleChannels.Transform) != 0)
            transform = GlideTransform(store, node.Element, transform, s.Motion.TimeMs, glide, s.Motion.Reduced);
        return transform.IsIdentity ? null : CenterAnchored(transform, node.Bounds.Center);
    }

    /// <summary>The CSS transform list twin: translate → rotate → scale, anchored at the box center.</summary>
    private static Matrix2D CenterAnchored(in Transform2D t, Point center) =>
        Matrix2D.Translation(-center.X, -center.Y)
        * Matrix2D.Scale(t.ScaleX, t.ScaleY)
        * Matrix2D.Rotation(t.RotationDegrees * MathF.PI / 180f)
        * Matrix2D.Translation(center.X + t.TranslateX, center.Y + t.TranslateY);
}
