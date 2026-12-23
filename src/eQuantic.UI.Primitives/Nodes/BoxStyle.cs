namespace eQuantic.UI.Primitives;

/// <summary>
/// Box appearance + sizing (spec A1) — the engine fence surfaced as style: solid background,
/// 2-stop linear gradient, inside border, per-corner radius, Elevation shadow, rrect Clip.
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

    /// <summary>Solid background token; <c>null</c> = transparent (layout-only Box).</summary>
    public ColorToken? Background { get; init; }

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

    /// <summary>2-stop linear gradient fill (the engine fence's exact gradient primitive) — draws
    /// OVER <see cref="Background"/> when both are set (translucent stops show the solid through,
    /// the CSS background-image/background-color composition). <c>null</c> = no gradient.</summary>
    public LinearGradient? Gradient { get; init; }

    /// <summary>
    /// Repeating artwork behind the content (#1937): a grid, a vector tile or a raster tile, each a
    /// <see cref="Pattern"/>. The list paints IN ORDER, the last on top, as a <see cref="Stack"/>
    /// orders its children, and every pattern sits above <see cref="Background"/> and below
    /// <see cref="Glow"/> and <see cref="Gradient"/>: from the bottom, the background colour, the
    /// patterns, the glow, the gradient. <c>null</c> or empty = none.
    /// <para>Equality is the list's reference, as for <see cref="Shadows"/>.</para>
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A tile with neither a width, a height nor a fit,
    /// which a pattern's own initializer cannot refuse, since its fit is set after its constructor.</exception>
    public IReadOnlyList<Pattern>? Patterns
    {
        get => _patterns;
        init
        {
            if (value is not null)
                foreach (var pattern in value)
                    if (pattern is null) throw new ArgumentNullException(nameof(Patterns), "A pattern of the list is null.");
                    else if (pattern is ArtworkPattern { IsSized: false } unsized)
                        throw new ArgumentOutOfRangeException(nameof(ArtworkPattern.Fit), unsized, ArtworkPattern.Unsized);
            _patterns = value;
        }
    }

    private readonly IReadOnlyList<Pattern>? _patterns;

    /// <summary>Elliptical "spotlight" glow, painted ABOVE the patterns and the solid background and
    /// below <see cref="Gradient"/>. <c>null</c> = none.</summary>
    public RadialGradient? Glow { get; init; }

    public CornerRadii CornerRadius { get; init; }

    /// <summary>Uniform border width, drawn INSIDE the bounds (spec fence). 0 = no border.</summary>
    public float BorderWidth { get; init; }
    public ColorToken BorderColor { get; init; }

    /// <summary>
    /// WHICH edges the border draws on. All by default, so nothing written before this changes.
    /// <para>
    /// A rule above a section, an accent bar down the side of a callout, a table cell that shares
    /// its neighbour's line — none of those is a Divider (a Divider is a sibling BETWEEN two things,
    /// and these belong to the box itself), and the only way to draw one was a Row wrapping a
    /// one-dp Box, which is a layout lie about what the design meant.
    /// </para>
    /// <para>
    /// FENCE: with a corner radius, a partial border differs slightly between targets at the corner
    /// where a present edge meets an absent one — the web mitres it, Photon squares it. At radius 0,
    /// which is what a rule or an accent bar has, the two are identical. Use
    /// <see cref="BorderSides.All"/> for a rounded outline.
    /// </para>
    /// </summary>
    public BorderSides BorderSides { get; init; } = BorderSides.All;

    /// <summary>Elevation level 0–5 (spec §05) — the theme resolves it to the analytic ShadowSpec;
    /// exactly ONE shadow per node. Dark E1–E2 additionally want a 1dp border (component-level).</summary>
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
    /// CUSTOM shadow (the design's <c>shadow-glow</c>, colored button glows, halos) — a full
    /// <see cref="ShadowSpec"/> (offset/blur/spread/color), distinct from <see cref="Elevation"/>'s
    /// theme-laddered neutral depth (they compose into one shadow list). A centered halo is
    /// <c>new ShadowSpec(0, blur, 0, color)</c>. Photon draws it with the same analytic rrect
    /// shadow the elevation system uses. <c>null</c> = none.
    /// </summary>
    public ShadowSpec? Shadow { get; init; }

    /// <summary>
    /// COMPOSED custom shadows, in paint order (the design's ring + projected-glow pairs:
    /// <c>0 0 0 1px ring, 0 8px 40px -8px glow</c>). Combines with <see cref="Elevation"/>,
    /// <see cref="Shadow"/> and <see cref="InsetHighlight"/> into one list. <c>null</c> = none.
    /// </summary>
    public IReadOnlyList<ShadowSpec>? Shadows { get; init; }

    /// <summary>
    /// The 1px INNER TOP highlight (the design's glossy <c>inset 0 1px 0 white/25</c> on primary
    /// buttons). Web = an inset box-shadow entry; Photon = a hairline fill clipped to the top edge
    /// of the inner rrect, the padding box the inset shadow paints in. <c>null</c> = none.
    /// </summary>
    public ColorToken? InsetHighlight { get; init; }

    /// <summary>
    /// ELEMENT blur (the design's <c>blur-3xl</c> glow washes): blurs THIS box's own pixels —
    /// distinct from <see cref="BackdropBlur"/>, which blurs what lies behind. Web =
    /// <c>filter: blur()</c>; Photon fence: renders the subtree as an offscreen layer through the
    /// engine's dual-Kawase pyramid when a native consumer arrives (the machinery is the same one
    /// BackdropBlur uses). 0 = none.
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
    /// A <see cref="StyleDiff.Gradient"/> does not interpolate, and a <see cref="StyleDiff.BorderWidth"/> moves layout, so a
    /// diff that sets either is refused where it is written.
    /// </para>
    /// </summary>
    /// <exception cref="ArgumentException">A diff that sets <see cref="StyleDiff.Gradient"/> or
    /// <see cref="StyleDiff.BorderWidth"/>, naming the member.</exception>
    public StyleDiff? Collapsed
    {
        get => _collapsed;
        init
        {
            if (value?.Gradient is not null)
                throw new ArgumentException(
                    "A collapsed look cannot set Gradient: a gradient does not interpolate between two looks.",
                    nameof(Collapsed));
            if (value?.BorderWidth is not null)
                throw new ArgumentException(
                    "A collapsed look cannot set BorderWidth: a border's width moves layout, and a collapse moves only paint.",
                    nameof(Collapsed));
            if (value?.Width is not null || value?.Height is not null)
                throw new ArgumentException(
                    $"A collapsed look cannot set {(value.Width is not null ? nameof(StyleDiff.Width) : nameof(StyleDiff.Height))}: "
                    + "a state's size lays the box's content out again, and a collapse moves only paint.",
                    nameof(Collapsed));
            _collapsed = value;
        }
    }

    private readonly StyleDiff? _collapsed;

    /// <summary>What the mouse pointer looks like over this box — the CSS <c>cursor</c> mirror.
    /// Web emits the declaration; Photon registers a cursor region the host answers from.
    /// <see cref="PointerCursor.Default"/> = inherit whatever the surface underneath says.</summary>
    public PointerCursor Cursor { get; init; }
}
