using System.Runtime.InteropServices;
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
    /// surface is scrolled (<paramref name="box"/> null), which is its scrolled diff over a header
    /// that draws nothing of its own (#506). A control's pending fill and ring are a BOX's to
    /// take, the first one under the control, so a header leaves them where they are.
    /// </summary>
    private Border? EmitStyledChrome(BoxStyle style, in BoxMotion motion, Box? box, EmitState s)
    {
        if (style.Cursor != PointerCursor.Default)
            s.Input.Add(new CursorRegion(s.Node.Bounds, style.Cursor));

        // Spec S3 frosted glass: the backdrop blurs FIRST — under the shadow and the box's
        // own translucent fill (the engine consumes this as a pass split).
        if (style.BackdropBlur > 0)
            s.Builder.BackdropBlur(new RRect(s.Node.Bounds, style.CornerRadius), style.BackdropBlur);

        // Spec S6 — honoured: the box's motion glides colours, opacity, transform and
        // shadow, each channel on its own (#2728) (the Anchored/Pinned/Text siblings still snap, and
        // a gradient fill snaps: only solid tokens interpolate). Size glides in layout.
        // Spec S1 FENCE: a gradient's `Via` midpoint is ignored — the shader interpolates two
        // stops, so native paints From→To until the 3-stop paint lands.

        // The box's shadows (#2482): its own over its elevation's, the outer ones under the fill, each drawn outside the
        // box alone. Under a Transition over the shadow channel the list GLIDES, by kind and then by position (#508).
        var glide = s.Motion.Transitions is null ? null : motion.Of(GlideChannel.ShadowColor);
        var shadows = BoxShadows.Of(s.Theme, style.Elevation, style.Shadows, s.Mode, s.Contrast);
        var drawn = glide is null ? null : s.Motion.Transitions!.ShadowsDrawn(s.Node.Element);

        // The pressed fill beats the hover's (§10) inside the effective style itself: its Pressed diff
        // is laid over its hover and its focus, so the fill drawn is the state's (#616). A state's fill
        // replaces the whole of the box's (#2528).
        var fill = style.Background;
        var border = style.Border;
        // Spec S5: hover-reactive boxes register for the host's pointer tracking. Inside an enabled
        // control the hover is the control's, which registers its own region, so a box there adds
        // none: it would be tracked and never read (#614).
        if (box?.Style.Hover is { IsEmpty: false } && s.Press.ControlHovered is null)
            s.Input.Add(new HoverRegion(s.Node.Bounds, box, PositionOf(s.Node)));

        // Colours glide as resolved sRGB (what CSS does), wrapped back into a token that
        // resolves the same in both modes — the interpolation already picked the mode.
        if (motion.Of(GlideChannel.Background) is { } colorSpec && s.Motion.Transitions is { } colorClock)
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
            if (collapsed?.Border is null)
                border = Glided(border, colorClock, at, colorSpec, s);
        }

        // The list is one property, both kinds: it is sent to its targets before either kind is resolved.
        if (glide is { } moving) RetargetShadows(s, shadows, moving, drawn);

        // The outer shadows, under everything the box paints: after the colours are settled, since what covers the box's
        // edge decides how much shadow that edge's pixels keep.
        var covered = CoveredEdge(s, fill, border);
        var outer = PaintShadows(s, shadows, glide, drawn?.Outer, new RRect(s.Node.Bounds, style.CornerRadius), inner: false,
            covered);

        var inner = EmitChrome(s, s.Node.Bounds, fill, style.CornerRadius, border,
            style.Padding, shadows, glide, drawn?.Inner);
        // How many positions of each kind the next frame draws: an inner one not painted this frame keeps its count.
        if (glide is not null)
            s.Motion.Transitions!.RememberShadowsDrawn(s.Node.Element, outer, inner ?? drawn?.Inner ?? shadows.CountOf(true));

        // Focus double ring (spec §01): 2dp Surface gap + 2dp FocusRing OUTSIDE the control, following the radius of
        // the box that fills it, a state's and a glide's included (#2569).
        if (box is not null) PlaceRing(s, style.CornerRadius);

        return IsDrawnOver(border) && !border.IsNone ? border : null;
    }

    /// <summary>Whether <paramref name="border"/> is drawn over the box and its content: one over it, or centred or outside
    /// its edge, which CSS draws as an outline, painted over what the box holds (#712).</summary>
    private static bool IsDrawnOver(in Border border) => border.Overlay || border.Align != BorderAlign.Inside;

    /// <summary>
    /// The border with each side's colour on its way under <paramref name="spec"/>, a side a track of its own. One drawn
    /// over its box keeps its four sides alike, as it is built, so it glides as one.
    /// </summary>
    private static Border Glided(in Border border, TransitionClock clock, Element? at, TransitionSpec spec, in EmitState s)
    {
        ColorToken Track(ColorToken color, int side, in EmitState state) =>
            new(clock.ResolveColor(at, new TrackKey(GlideChannel.Border, side), color.Resolve(state.Mode, state.Contrast),
                state.Motion.TimeMs, spec, state.Motion.Reduced));

        if (IsDrawnOver(border)) return border.WithColor(Track(border.Start.Color, 0, s));
        var gliding = new Border(
            border.Start with { Color = Track(border.Start.Color, 0, s) },
            border.Top with { Color = Track(border.Top.Color, 1, s) },
            border.End with { Color = Track(border.End.Color, 2, s) },
            border.Bottom with { Color = Track(border.Bottom.Color, 3, s) });
        return gliding;
    }

    /// <summary>
    /// The band of <paramref name="border"/> on the box at <paramref name="bounds"/> (#712): inside its edge, or moved half
    /// its width out where it is centred on the edge and its whole width where it is outside, the corners the box's and the
    /// distance moved, a square one staying square. The engine draws it, each colour and line a command of its own.
    /// </summary>
    private static void PaintBorder(in EmitState s, Rect bounds, CornerRadii radius, in Border border)
    {
        if (bounds.IsEmpty || border.IsNone) return;
        var outside = Outside(border);
        var outer = new RRect(bounds.Inflate(outside), new CornerRadii(
            Grown(radius.TopLeft, outside), Grown(radius.TopRight, outside),
            Grown(radius.BottomRight, outside), Grown(radius.BottomLeft, outside)));
        var (mode, contrast) = (s.Mode, s.Contrast);
        BorderEdge Edge(BorderSide side) => new(side.Width, side.Color.Resolve(mode, contrast), side.Line);
        s.Builder.Border(outer, Edge(border.Start), Edge(border.Top), Edge(border.End), Edge(border.Bottom));

        static float Grown(float radius, float by) => radius > 0 ? radius + by : 0;
    }

    /// <summary>How far <paramref name="border"/>'s band reaches past the box's edge.</summary>
    private static float Outside(in Border border) => border.Align switch
    {
        BorderAlign.Center => border.Start.Width / 2,
        BorderAlign.Outside => border.Start.Width,
        _ => 0f,
    };

    /// <summary>
    /// The style a pinned header draws its chrome with (#506), or null when it draws none: its
    /// <c>ScrolledStyle</c> over no chrome of its own while the surface it pins to has
    /// scrolled past the threshold. Under a <c>Transition</c> it draws the base at rest too, with the
    /// diff's own fill at alpha 0 where it has one, so the veil glides in AND out, as the web's
    /// <c>background-color</c> glides to its initial transparent when the rule stops applying. Its own
    /// colour rather than transparent black: Photon interpolates without premultiplying, and toward
    /// black the veil darkened as it faded, where the browser keeps its hue.
    /// </summary>
    private static BoxStyle? PinnedStyle(Pinned pinned, bool scrolled, out BoxMotion motion)
    {
        // The header moves as a box does: its own motion, and into its scrolled look that look's (#3012).
        motion = new BoxMotion(new BoxStyle { Transition = pinned.Transition, Scrolled = pinned.ScrolledStyle },
            scrolled ? new ActiveStates(pinned.ScrolledStyle, null, null, null, null) : default);
        if (pinned.ScrolledStyle is not { IsEmpty: false } diff) return null;
        if (!scrolled && !motion.Moves) return null;
        var resting = new BoxStyle
        {
            // A colour fades in from itself at alpha 0; any other fill swaps in when the surface scrolls (#2528).
            Background = diff.Background is SolidBrush veil ? veil.WithOpacity(0) : null,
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
        EmitChrome(s, s.Node.Bounds, flex.Background, flex.CornerRadius, default);
    }

    /// <summary>The fill, the inner shadows and the border of a box, a border drawn over it left to the box to draw after
    /// its content. Answers how many inner positions the next frame draws, or null when this one painted none.</summary>
    private static int? EmitChrome(in EmitState s, Rect bounds, Brush? fill, CornerRadii radius, in Border border,
        EdgeInsets padding = default, BoxShadows shadows = default, TransitionSpec? glide = null, int? glided = null)
    {
        if (bounds.IsEmpty) return null;

        // The fill, each kind of it placed in the box's areas and clipped to them (BrushPainter): a colour and
        // gradients over the whole box, a layered brush from its first layer to its last, as the web lays the last
        // of them first (#2528).
        fill?.Accept(BrushPainter.Shared, new BrushLayer(s, PatternPlacement.Of(bounds, radius, border, padding)));

        // The inner shadows draw over every background layer and under the border, inside the padding box, where CSS
        // paints an inset shadow (#1036, #2482).
        int? inner = null;
        var padded = PatternPlacement.Of(bounds, radius, border, default).Padding;
        if (!padded.Rect.IsEmpty) inner = PaintShadows(s, shadows, glide, glided, padded, inner: true);

        if (!IsDrawnOver(border)) PaintBorder(s, bounds, radius, border);

        return inner;
    }

    /// <summary>
    /// The alpha of what a box paints over its own edge, which its outer shadows are cut by (<see cref="Sdf.OuterCut"/>):
    /// every colour and gradient that reaches the border box, at its faintest colour, and a border that runs round the whole
    /// edge inside it (<see cref="BorderOverEdge"/>). A pattern covers only where it draws, so it counts for nothing.
    /// </summary>
    private static float CoveredEdge(in EmitState s, Brush? fill, in Border border)
    {
        // A border inside the edge that takes its room stops a fill clipped inside it short of that edge.
        var clipsInside = !IsDrawnOver(border) && !border.IsNone;
        var through = (1 - CoveredBy(s, fill, clipsInside)) * (1 - BorderOverEdge(s, border));
        return 1 - through;
    }

    /// <summary>
    /// The alpha the border paints over the box's edge: the faintest of its four sides where each is there, solid and inside
    /// the edge, whether it is drawn under the content or, an overlay, after it, since both composite over the shadow by the
    /// box's own coverage. A side that is none or has gaps leaves the edge to the fill, and a centred or outside band covers
    /// what lies past the edge itself, so it leaves nothing for the shadow to be cut by (#712).
    /// </summary>
    private static float BorderOverEdge(in EmitState s, in Border border)
    {
        if (border.Align != BorderAlign.Inside) return 0;
        var (mode, contrast) = (s.Mode, s.Contrast);
        float Side(BorderSide side) =>
            side.Width > 0 && side.Line == BorderLine.Solid ? side.Color.Resolve(mode, contrast).A / 255f : 0;
        return MathF.Min(MathF.Min(Side(border.Start), Side(border.Top)), MathF.Min(Side(border.End), Side(border.Bottom)));
    }

    private static float CoveredBy(in EmitState s, Brush? brush, bool clipsInside)
    {
        if (brush is LayeredBrush layered)
        {
            var through = 1f;
            foreach (var layer in layered.Layers) through *= 1 - CoveredBy(s, layer, clipsInside);
            return 1 - through;
        }
        // A fill clipped inside a border stops short of the box's edge.
        if (brush is not (SolidBrush or Gradient) || !(brush.ClipTo == BoxArea.Border || (brush.ClipTo == BoxArea.Padding && !clipsInside)))
            return 0;
        if (brush is SolidBrush solid) return solid.Color.Resolve(s.Mode, s.Contrast).A / 255f;
        var faintest = 1f;
        foreach (var color in brush.Colors) faintest = MathF.Min(faintest, color.Resolve(s.Mode, s.Contrast).A / 255f);
        return faintest;
    }

    /// <summary>
    /// The identity, spelled through the PRIMARY constructor. <c>new Transform2D()</c> is the record
    /// struct's parameterless constructor and zeroes every field — ScaleX = ScaleY = 0 — which drew
    /// every box that declared no transform at zero size: an empty golden, found by 81 of them.
    /// </summary>
    private static readonly Transform2D IdentityTransform = new(ScaleX: 1, ScaleY: 1);

    /// <summary>
    /// The shadows of one kind of a box's list, painted from the last to the first. Under a <c>Transition</c> over the shadow
    /// channel (<paramref name="glide"/>) they GLIDE, by D4's rule: by kind, then by position, each position's offsets, blur,
    /// spread and colour on tracks of their own. A position the list gained on a box drawn before is seeded at nothing so it
    /// glides in, and one it lost glides out to a transparent shadow of its last colour before it stops being drawn: the
    /// padding CSS gives the shorter of two lists (#508, #2482). <paramref name="drawn"/> is how many positions the last frame
    /// drew; the answer is how many the next one draws, the ones gone from the list staying until they have glided out.
    /// </summary>
    private static int PaintShadows(in EmitState s, in BoxShadows shadows, TransitionSpec? glide, int? drawn, in RRect box,
        bool inner, float covered = 0)
    {
        if (glide is not { } spec || s.Motion.Transitions is not { } clock)
        {
            shadows.Paint(s.Builder, box, inner, covered);
            return 0;
        }

        var at = s.Node.Element;
        var time = s.Motion.TimeMs;
        var reduced = s.Motion.Reduced;
        var listed = shadows.CountOf(inner);
        var positions = Math.Max(drawn ?? listed, listed);
        var leaving = false;
        for (var i = positions - 1; i >= 0; i--)
        {
            var index = i * 2 + (inner ? 1 : 0);
            var offsetXTrack = new TrackKey(GlideChannel.ShadowOffsetX, index);
            var offsetYTrack = new TrackKey(GlideChannel.ShadowOffsetY, index);
            var blurTrack = new TrackKey(GlideChannel.ShadowBlur, index);
            var spreadTrack = new TrackKey(GlideChannel.ShadowSpread, index);
            var colorTrack = new TrackKey(GlideChannel.ShadowColor, index);
            var gone = shadows.LayerOf(inner, i) is null;
            var target = ShadowTarget(s, shadows, spec, drawn is not null, inner, i);
            var layer = new ShadowLayer(inner,
                clock.Resolve(at, offsetXTrack, target.OffsetX, time, spec, reduced),
                clock.Resolve(at, offsetYTrack, target.OffsetY, time, spec, reduced),
                clock.Resolve(at, blurTrack, target.Blur, time, spec, reduced),
                clock.Resolve(at, spreadTrack, target.Spread, time, spec, reduced),
                clock.ResolveColor(at, colorTrack, target.Color, time, spec, reduced));
            var visible = (layer.OffsetX != 0 || layer.OffsetY != 0 || layer.Blur > 0 || layer.Spread != 0) && layer.Color.A > 0;
            if (gone && visible) leaving = true;
            if (visible) layer.Paint(s.Builder, box, covered);
        }
        return leaving ? positions : listed;
    }

    /// <summary>
    /// Where the shadow at position <paramref name="i"/> of a kind is going: its own numbers, or, gone from the list, its
    /// last colour at no alpha, rather than toward black. One new to a list drawn before (<paramref name="seed"/>) is
    /// first mounted at nothing, so it glides in.
    /// </summary>
    private static ShadowLayer ShadowTarget(in EmitState s, in BoxShadows shadows, in TransitionSpec spec, bool seed,
        bool inner, int i)
    {
        var (clock, at, time, reduced) = (s.Motion.Transitions!, s.Node.Element, s.Motion.TimeMs, s.Motion.Reduced);
        var index = i * 2 + (inner ? 1 : 0);
        var colorTrack = new TrackKey(GlideChannel.ShadowColor, index);
        if (shadows.LayerOf(inner, i) is not { } shown)
            return new ShadowLayer(inner, 0, 0, 0, 0, (clock.TargetColor(at, colorTrack) ?? default) with { A = 0 });

        if (seed && clock.Target(at, new TrackKey(GlideChannel.ShadowOffsetY, index)) is null)
        {
            clock.Resolve(at, new TrackKey(GlideChannel.ShadowOffsetX, index), 0, time, spec, reduced);
            clock.Resolve(at, new TrackKey(GlideChannel.ShadowOffsetY, index), 0, time, spec, reduced);
            clock.Resolve(at, new TrackKey(GlideChannel.ShadowBlur, index), 0, time, spec, reduced);
            clock.Resolve(at, new TrackKey(GlideChannel.ShadowSpread, index), 0, time, spec, reduced);
            clock.ResolveColor(at, colorTrack, shown.Color with { A = 0 }, time, spec, reduced);
        }
        return shown;
    }

    /// <summary>A box's shadow list is one property, <c>box-shadow</c>: every number of every shadow of both kinds is sent
    /// to its target together, so the list turns round as one.</summary>
    private static void RetargetShadows(in EmitState s, in BoxShadows shadows, in TransitionSpec spec,
        (int Outer, int Inner)? drawn)
    {
        var clock = s.Motion.Transitions!;
        var property = clock.Property;
        property.Clear();
        for (var kind = 0; kind < 2; kind++)
        {
            var inner = kind == 1;
            var positions = Math.Max((inner ? drawn?.Inner : drawn?.Outer) ?? 0, shadows.CountOf(inner));
            for (var i = 0; i < positions; i++)
            {
                var target = ShadowTarget(s, shadows, spec, drawn is not null, inner, i);
                var index = i * 2 + kind;
                property.Add((new TrackKey(GlideChannel.ShadowOffsetX, index), 0, target.OffsetX));
                property.Add((new TrackKey(GlideChannel.ShadowOffsetY, index), 0, target.OffsetY));
                property.Add((new TrackKey(GlideChannel.ShadowBlur, index), 0, target.Blur));
                property.Add((new TrackKey(GlideChannel.ShadowSpread, index), 0, target.Spread));
                property.Add((new TrackKey(GlideChannel.ShadowColor, index), 0, target.Color.R));
                property.Add((new TrackKey(GlideChannel.ShadowColor, index), 1, target.Color.G));
                property.Add((new TrackKey(GlideChannel.ShadowColor, index), 2, target.Color.B));
                property.Add((new TrackKey(GlideChannel.ShadowColor, index), 3, target.Color.A));
            }
        }
        clock.Retarget(s.Node.Element, CollectionsMarshal.AsSpan(property), s.Motion.TimeMs, spec, s.Motion.Reduced);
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
    private static BoxStyle EffectiveStyle(Box box, in EmitState s, out BoxMotion motion)
    {
        var press = s.Press;
        // The states in force (ControlStates, which the measure asks too): the nearest header's scroll, the hover, the
        // control's focus and its press.
        var states = press.Of(box.Style, box, s.Node.Element);
        // A member the collapsed look names follows the scroll exactly, so it leaves the box's motion wherever the box is,
        // in a collapsing header or not (#1558).
        motion = new BoxMotion(box.Style, states,
            box.Style.Collapsed is { IsEmpty: false } followed ? CollapsedLook.Follows(followed) : StyleChannels.None);
        // The radii each look is drawn with (#2569), held as the web writes them.
        var corners = new StateCorners(box.Style);
        var style = box.Style with { CornerRadius = corners.Resting };
        // The nearest header's scroll, under every state of the box's own and its control's (#1769).
        if (states.Scrolled is { } scrolled) style = Lay(style, scrolled, corners);
        // The nearest collapsing header's collapse, over the scroll and under every state (#1558).
        if (box.Style.Collapsed is { IsEmpty: false } collapsed && press.CollapseFraction is { } fraction)
            style = new CollapsedLook(box.Style, collapsed, fraction, states.Populated, states.Hover, states.Focus,
                states.Pressed, s.Ink(null), s.Theme, s.Mode, s.Contrast).Over(style);
        // The control holding text (#3010), over the scroll and the collapse and under every other state.
        if (states.Populated is { } populated) style = Lay(style, populated, corners);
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
    /// on a track of its own under the corners' channel, and, for a box that holds its radii, none past half the shorter
    /// side of the rectangle this frame draws, which a size that is gliding passes through.
    /// </summary>
    private static CornerRadii DrawnCorners(in BoxStyle style, in BoxMotion motion, Box? box, in EmitState s)
    {
        var radii = style.CornerRadius;
        var at = s.Node.Element;
        // Corners the box's collapsed look names follow the scroll without the transition, as its other members do (#1558).
        if (box?.Style.Collapsed?.CornerRadius is null
            && s.Motion.Transitions is { } clock
            && motion.Of(GlideChannel.Corner) is { } spec)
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
    /// A state's diff over the base: each member the diff sets replaces the base's, its own shadows
    /// replacing the base's whole, as on the web, where the state writes the box-shadow list again.
    /// </summary>
    internal static BoxStyle Over(in BoxStyle style, StyleDiff diff) => style with
    {
        Background = diff.Background ?? style.Background,
        CornerRadius = diff.CornerRadius ?? style.CornerRadius,
        Foreground = diff.Foreground ?? style.Foreground,
        Border = diff.Border ?? style.Border,
        Elevation = diff.Elevation ?? style.Elevation,
        Opacity = diff.Opacity ?? style.Opacity,
        BackdropBlur = diff.BackdropBlur ?? style.BackdropBlur,
        Transform = diff.Transform ?? style.Transform,
        Shadows = diff.Shadows ?? style.Shadows,
    };

    /// <summary>The five components of a transform, each its own track — so a rotate-and-scale
    /// hover glides both together under one spec, and removing the transform glides back to identity.</summary>
    private static Transform2D GlideTransform(TransitionClock? clock, Element? at, Transform2D target,
        double timeMs, TransitionSpec? spec, bool reduced)
    {
        if (clock is null) return target;
        // The five components are one property (Retarget).
        clock.Retarget(at,
        [
            (GlideChannel.TranslateX, 0, target.TranslateX), (GlideChannel.TranslateY, 0, target.TranslateY),
            (GlideChannel.Rotation, 0, target.RotationDegrees), (GlideChannel.ScaleX, 0, target.ScaleX),
            (GlideChannel.ScaleY, 0, target.ScaleY),
        ], timeMs, spec, reduced);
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
        var style = EffectiveStyle(box, s with { Node = node }, out var motion);
        // A fraction is of the box as laid out, so it becomes units here, before the glide: the
        // transition then animates one offset, whatever mix of the two the states declare (#614).
        var transform = (style.Transform ?? IdentityTransform).Resolved(node.Bounds.Width, node.Bounds.Height);
        if (motion.Of(GlideChannel.TranslateX) is { } glide && s.Motion.Transitions is { } store)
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
