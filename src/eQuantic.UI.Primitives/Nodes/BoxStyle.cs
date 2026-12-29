namespace eQuantic.UI.Primitives;

/// <summary>
/// Box appearance + sizing (spec A1) — the engine fence surfaced as style: a background brush,
/// a border of four sides, per-corner radius, Elevation shadow, rrect Clip.
/// Opacity groups join as the engine grows that primitive (speced, deliberately not stubbed).
/// </summary>
public readonly record struct BoxStyle
{
    // Required by CS8983: a struct with property initializers (HaloBlur's default) must declare
    // its parameterless constructor explicitly.
    public BoxStyle() { }

    public SizeValue Width { get; init; }
    public SizeValue Height { get; init; }
    public float MinWidth { get; init; }
    public float MinHeight { get; init; }
    /// <summary>
    /// The widest this box may be — <c>Hug</c> (the default) is unbounded, a number is dp, and
    /// <see cref="SizeValue.WindowMinus"/> is the window less an inset. Unbounded is Hug and NOT
    /// zero: a zero here is a box zero wide.
    /// </summary>
    public SizeValue MaxWidth { get; init; }

    /// <summary>
    /// The tallest this box may be — <c>Hug</c> (the default) is unbounded, a number is dp, and
    /// <see cref="SizeValue.WindowMinus"/> is the window less an inset.
    /// <para>
    /// A <see cref="SizeValue"/> rather than a float because the cap an overlay needs cannot be
    /// written as a number: "as tall as the window allows" is the requirement of every menu and
    /// dialog, and any constant clips early in one window and overflows in another. A plain
    /// number still works — <c>MaxHeight = 620</c> converts — so nothing that had a cap changes.
    /// </para>
    /// </summary>
    public SizeValue MaxHeight { get; init; }

    public EdgeInsets Padding { get; init; }

    /// <summary>
    /// What the box is filled with: a colour (a <see cref="ColorToken"/> converts to one), a gradient,
    /// repeating artwork, or several of these over one another (<see cref="Brush.Layered"/>). <c>null</c> =
    /// nothing is painted (a layout-only Box).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A tile with neither a width, a height nor a fit.</exception>
    public Brush? Background
    {
        get => _background;
        init => _background = Brush.Sized(value);
    }

    private readonly Brush? _background;

    /// <summary>
    /// The colour the text and the icons inside take when they name none of their own: Flutter's
    /// <c>DefaultTextStyle</c> and <c>IconTheme</c>, which a control resolves per state and hands
    /// down. A <see cref="Text"/>, an <see cref="Icon"/>, a <see cref="Vector"/> or a <see cref="Spinner"/> with no
    /// <c>Color</c> is drawn in the foreground of the nearest box above it that states one, and in
    /// the theme's <c>TextPrimary</c> when none does. A state's diff can change it, so a label and its
    /// arrow brighten together under the pointer (#614). <c>null</c> = take the one above.
    /// </summary>
    public ColorToken? Foreground { get; init; }

    /// <summary>
    /// The rest of what the text and the icons inside take when they name none of their own: the role, the type
    /// style, the line limit and the alignment of a <see cref="Text"/>, and the size of an <see cref="Icon"/>
    /// (Flutter's <c>DefaultTextStyle</c> and <c>IconTheme</c> beside <see cref="Foreground"/>, #1577). Laid over the
    /// look of the box above it member by member; <c>null</c> = take the one above.
    /// </summary>
    public ContentStyle? Content { get; init; }

    public CornerRadii CornerRadius { get; init; }

    /// <summary>
    /// The box's border: four sides, each with its width, colour and line, where it sits against the edge and whether it
    /// is drawn over the box (<see cref="Primitives.Border"/>). Inside the edge by default, the box keeping its content
    /// out of it (<see cref="Primitives.Border.Room"/>). <c>default</c> = none. A rule above a section, an accent bar down
    /// a callout's side or a table cell that shares its neighbour's line is <see cref="Primitives.Border.Only"/>.
    /// </summary>
    /// <exception cref="ArgumentException">A border whose widths, lines, alignment or overlay differ from the
    /// <see cref="Collapsed"/> look's, naming <c>Border</c>.</exception>
    public Border Border
    {
        get => _border;
        init
        {
            if (_collapsed?.Border is { } collapsed) RequireCollapsedShape(value, collapsed);
            _border = value;
        }
    }

    private readonly Border _border;

    /// <summary>Elevation level 0–5 (spec §05): the theme answers the list of shadows of the level
    /// (<see cref="IAppTheme.Elevation"/>), painted under the box's own <see cref="Shadows"/>. Dark E1–E2 additionally want
    /// a 1dp border (component-level).</summary>
    public int Elevation { get; init; }

    /// <summary>Clips the child subtree to this Box's rrect (engine PushClip / CSS overflow:hidden) —
    /// the container side of loop motion (a sweeping segment stays inside its track). Chrome
    /// (background/border/shadow) is the shape itself and is never clipped.</summary>
    public bool Clip { get; init; }

    /// <summary>
    /// GROUP opacity 0–1 (spec S1): the whole subtree (chrome + children) composites as ONE layer at
    /// this alpha — overlapping children never double-blend (engine PushLayer / CSS opacity).
    /// <c>null</c> = fully opaque (no layer).
    /// </summary>
    public float? Opacity { get; init; }

    /// <summary>
    /// Frosted glass (spec S3): blurs the BACKDROP — everything already painted behind this box —
    /// inside its rrect by this radius (logical px), underneath the box's own background/border.
    /// CSS <c>backdrop-filter: blur()</c> on web; the engine's BackdropBlur pass split on Photon.
    /// 0 = none. FENCE (both targets): inside a group-opacity subtree the backdrop is isolated —
    /// CSS opacity creates a containing stacking context, Photon skips the command inside layers.
    /// </summary>
    public float BackdropBlur { get; init; }

    /// <summary>
    /// The box's own shadows, the first on top, inner and outer in one list, each as its author states it
    /// (<see cref="ShadowSpec"/>): the design's ring and projected glow, a glossy button's inner highlight
    /// (<c>new ShadowSpec(0, 1, 0, 0, white) { Inner = true }</c>), a drawer's shadow cast sideways. They are painted over
    /// the shadows of <see cref="Elevation"/>, and a focus ring over both. <c>null</c> = none.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A shadow whose blur is below zero, naming <c>Shadows</c>.</exception>
    public IReadOnlyList<ShadowSpec>? Shadows
    {
        get => _shadows;
        init => _shadows = ShadowSpec.Drawable(value, nameof(Shadows));
    }

    private readonly IReadOnlyList<ShadowSpec>? _shadows;

    /// <summary>
    /// ELEMENT blur (the design's <c>blur-3xl</c> glow washes): blurs THIS box's own pixels —
    /// distinct from <see cref="BackdropBlur"/>, which blurs what lies behind. The number is a
    /// Gaussian's standard deviation in logical px, and everything the box draws takes it: its shadow,
    /// its border and its children, before its <see cref="Opacity"/> and before what clips the box, so
    /// the glow runs past the box's bounds. Web = <c>filter: blur()</c>; Photon draws the subtree as a
    /// layer through the engine's dual-Kawase pyramid, up to some 375 device px. 0 = none.
    /// </summary>
    public float Blur { get; init; }

    /// <summary>
    /// Static 2D transform (spec S1), anchored at the box CENTER (the CSS default origin). PAINT
    /// ONLY — layout is untouched, exactly like CSS transforms. <c>null</c> = identity.
    /// </summary>
    public Transform2D? Transform { get; init; }

    /// <summary>
    /// Width ÷ height constraint (spec S1 — the CSS <c>aspect-ratio</c> twin): when exactly one axis
    /// is determined, the other derives from it. Both axes explicit → both win (no constraint).
    /// 0 = none.
    /// </summary>
    public float AspectRatio { get; init; }

    /// <summary>Spec S6: animates CHANGES to this box's style — hover diffs, the scrolled variant,
    /// re-rendered values — per the spec's channels/duration/easing. <c>null</c> = snap.</summary>
    public TransitionSpec? Transition { get; init; }

    /// <summary>Spec S5: style DIFF applied while the pointer hovers (never fires on touch) —
    /// CSS <c>:hover</c> on web, the pointer-over interaction on Photon. <c>null</c> = none.</summary>
    public StyleDiff? Hover { get; init; }

    /// <summary>
    /// Spec S5: style DIFF applied while the CONTROL this box is inside has keyboard focus (the
    /// <see cref="Pressable"/> around it, which is what takes focus; a box never does). On the web
    /// the control's <c>:focus-visible</c>, on Photon the focus walk's control. <c>null</c> = none.
    /// The focus ring is drawn beside it either way (#508). The control is the NEAREST one: a box of
    /// a control nested in the focused one is that inner control's, and stays as it is (#616).
    /// </summary>
    public StyleDiff? Focus { get; init; }

    /// <summary>
    /// Style DIFF applied while the CONTROL this box is inside is pressed: a pointer held down on it
    /// on both targets, and a held key on the web (Photon activates on the key's way down and has no
    /// held press). The handoff's <c>:active { transform: scale(.985) }</c>, and its pressed fill: a
    /// pressed fill is the <see cref="StyleDiff.Background"/> of the box it fills (spec §01, a real
    /// token swap on the same rrect, never an overlay), the one mechanism on both targets (#616).
    /// Pressed beats focus, and focus beats hover, member by member. <c>null</c> = none (#508). The
    /// control is the NEAREST one: pressing a row leaves the button in it unpressed, and pressing
    /// the button leaves the row (#616).
    /// </summary>
    public StyleDiff? Pressed { get; init; }

    /// <summary>
    /// Style DIFF applied while the control this box is inside is POPULATED: a <see cref="Control"/> is while a
    /// <see cref="TextEntry"/> it holds has text, or as its <see cref="Control.Populated"/> says (#3010). A field's label
    /// that rises once there is a value, a clear button that shows only while there is something to clear. No handler and
    /// no rebuild: the realizer tells it, as it tells a focus, so the server's first paint of a field with a value is
    /// already populated. The control is the nearest <see cref="Control"/>, a <see cref="Pressable"/> inside one being a
    /// part of it, and one nested in it being a control of its own; outside every <c>Control</c> it never applies. It is
    /// what the field IS, so it lies under what the pointer and the keyboard do: the box's own style, then
    /// <see cref="Scrolled"/>, <see cref="Collapsed"/>, this, <see cref="Hover"/>, <see cref="Focus"/> and
    /// <see cref="Pressed"/>, member by member. A disabled control still shows it. <c>null</c> = none.
    /// </summary>
    public StyleDiff? Populated { get; init; }

    /// <summary>
    /// Style DIFF applied while the HEADER this box is inside is scrolled: the nearest
    /// <see cref="Pinned"/> around it, from the moment its own <see cref="Pinned.ScrolledStyle"/>
    /// would apply (its surface past <see cref="Pinned.ScrolledThreshold"/>). A header that swaps
    /// what it shows as the page scrolls (a large badge giving way to a small mark) draws both
    /// layers and gives each one, and <see cref="Transition"/> glides the swap; nothing is rebuilt.
    /// Inside no header it never applies. A control's states are laid over it: the box's own
    /// style, then this, then <see cref="Hover"/>, <see cref="Focus"/> and <see cref="Pressed"/>,
    /// member by member. On the web a rule selecting on the header's <c>data-eq-scrolled</c>; on
    /// Photon the header's state, carried to its subtree. <c>null</c> = none (#1769).
    /// </summary>
    public StyleDiff? Scrolled { get; init; }

    /// <summary>
    /// Style DIFF this box blends into in proportion to how far the nearest COLLAPSING header around it has
    /// collapsed: a <see cref="Pinned"/> whose <see cref="Pinned.CollapseExtent"/> is above zero, at the fraction
    /// <c>clamp((Offset - top) / CollapseExtent, 0, 1)</c>, <c>top</c> being where that header is drawn. Each member the
    /// diff names is drawn at its RESTING value plus the fraction of the way to the diff's value, continuously as the
    /// view scrolls and with nothing built again: a title shrinking into a toolbar, a cover fading out, a bar gaining
    /// its shadow. Inside no collapsing header it never applies, and a header that collapses nothing passes the one
    /// around it through, so a toolbar pinned inside a collapsing bar still follows the bar.
    /// <para>
    /// The order, member by member: the box's own style, then <see cref="Scrolled"/>, then this, then
    /// <see cref="Hover"/>, <see cref="Focus"/> and <see cref="Pressed"/>. It blends from the RESTING value of each
    /// member it names and not from the scrolled one, because the web writes the interpolation where it lowers and cannot
    /// know whether the scrolled look applies; Photon does the same, so the two agree. A member both name takes this
    /// one's blend. A member it names follows the scroll without <see cref="Transition"/>, or each frame's value would
    /// glide behind the finger; a hover on that same member snaps for the same reason.
    /// </para>
    /// <para>
    /// Only one colour interpolates into another, and of a <see cref="StyleDiff.Border"/> only the colours blend: a
    /// width moves layout. So a diff whose <see cref="StyleDiff.Background"/> is not one plain colour, or whose border
    /// differs from the box's own in a width, a line, its alignment or its overlay, is refused where it is written. A
    /// plain colour is a <see cref="SolidBrush"/> laid and clipped at the border box: where a fill is laid or clipped
    /// does not blend either, and the collapse keeps the resting fill's.
    /// </para>
    /// </summary>
    /// <exception cref="ArgumentException">A diff whose <see cref="StyleDiff.Background"/> is not a
    /// <see cref="SolidBrush"/> at the border box, naming <c>Background</c>, or whose <see cref="StyleDiff.Border"/> is
    /// not of the box's own <see cref="Border"/>'s shape, naming <c>Border</c>.</exception>
    public StyleDiff? Collapsed
    {
        get => _collapsed;
        init
        {
            if (value?.Background is not (null or SolidBrush { Area: BoxArea.Border, ClipTo: BoxArea.Border }))
                throw new ArgumentException(
                    "A collapsed look's Background is one plain colour: a gradient or artwork does not interpolate between two looks, and neither does where a fill is laid or clipped.",
                    nameof(StyleDiff.Background));
            // Written before the box's border, it is checked where that one is written; a box that never writes one is
            // checked where a realizer blends it (RequireCollapsedBorder).
            if (value?.Border is { } collapsed && !_border.IsNone) RequireCollapsedShape(_border, collapsed);
            if (value?.Width is not null || value?.Height is not null)
                throw new ArgumentException(
                    $"A collapsed look cannot set {(value.Width is not null ? nameof(StyleDiff.Width) : nameof(StyleDiff.Height))}: "
                    + "a state's size lays the box's content out again, and a collapse moves only paint.",
                    nameof(Collapsed));
            if (value?.Transition is not null)
                throw new ArgumentException(
                    "A collapsed look cannot set Transition: it follows the scroll exactly, and has no motion of its own.",
                    nameof(Collapsed));
            if (value?.Type is not null)
                throw new ArgumentException(
                    "A collapsed look cannot set Type: a text set again moves layout, and a collapse moves only paint.",
                    nameof(Collapsed));
            _collapsed = value;
        }
    }

    private readonly StyleDiff? _collapsed;

    /// <summary>Whether the box's border states a <see cref="Border.Cutout"/>, at rest or in any state: the box then claims
    /// the <see cref="BorderCutout"/> under it (#3011).</summary>
    public bool StatesCutout => Border.Cutout || Hover?.Border?.Cutout == true || Focus?.Border?.Cutout == true
        || Pressed?.Border?.Cutout == true || Scrolled?.Border?.Cutout == true || Populated?.Border?.Cutout == true;

    /// <summary>
    /// Refuses a <see cref="Collapsed"/> look whose border is not of this box's own <see cref="Border"/>'s shape. Where
    /// both are written it is refused as the second is; every realizer asks it where it blends a collapsed look, which is
    /// where a box with no border of its own meets one.
    /// </summary>
    /// <exception cref="ArgumentException">A collapsed border of another shape, naming <c>Border</c>.</exception>
    public void RequireCollapsedBorder()
    {
        if (_collapsed?.Border is { } collapsed) RequireCollapsedShape(_border, collapsed);
    }

    private static void RequireCollapsedShape(Border border, Border collapsed)
    {
        static bool Alike(BorderSide side, BorderSide other) =>
            side.Width == other.Width && (side.IsNone || side.Line == other.Line);

        if (Alike(border.Start, collapsed.Start) && Alike(border.Top, collapsed.Top) && Alike(border.End, collapsed.End)
            && Alike(border.Bottom, collapsed.Bottom) && border.Align == collapsed.Align && border.Overlay == collapsed.Overlay && border.Cutout == collapsed.Cutout)
            return;
        throw new ArgumentException(
            "A collapsed look's border keeps the box's widths, lines, alignment, overlay and cutout: only its colours blend, since "
            + "a border's width moves layout.",
            nameof(Border));
    }

    /// <summary>What the mouse pointer looks like over this box — the CSS <c>cursor</c> mirror.
    /// Web emits the declaration; Photon registers a cursor region the host answers from.
    /// <see cref="PointerCursor.Default"/> = inherit whatever the surface underneath says.</summary>
    public PointerCursor Cursor { get; init; }
}
