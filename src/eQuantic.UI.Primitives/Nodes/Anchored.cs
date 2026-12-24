namespace eQuantic.UI.Primitives;

/// <summary>
/// The ANCHORED overlay (wave 3): a floating <see cref="Panel"/> positioned relative to the
/// in-flow <see cref="Anchor"/> — the primitive under menus, selects and popovers. The anchor owns
/// layout (the node is layout-transparent); the panel exists only while <see cref="Open"/> and
/// paints ABOVE the page. When <see cref="OnDismiss"/> is set, an invisible viewport scrim behind
/// the panel consumes the outside tap and fires it (tap-outside-closes). Web realizes as a
/// position:relative host with an absolute panel, which CSS puts where its placement names, SSR-exact, and the
/// runtime moves only where CSS cannot know the page (the rules below); native
/// queues a synthetic overlay layer with the panel <c>Positioned</c> from the anchor's absolute
/// bounds. A dismissible OPEN panel declares Escape through the shortcut pipeline (close = the
/// same <see cref="OnDismiss"/> the scrim fires), and a hover-revealed one is Esc-SUPPRESSED by
/// the runtime controller (WCAG 1.4.13).
/// <para>
/// An open panel stands where the window has room for it, on both targets, by one rule (<see cref="PanelPlacement"/>). It
/// opens on the side its placement names when it fits there, and on the other side of the anchor when it fits only
/// there. One that fits on neither takes the side with more room, is as tall as that room, scrolls what it holds and
/// shows the row the keyboard is on (#2696). One past the start or the end edge is moved back inside,
/// <see cref="ViewportInset"/> from it (#1933).
/// </para>
/// <para>
/// It stands over the page, on both targets. No box around its anchor cuts it, one that cuts what it holds
/// (<see cref="BoxStyle.Clip"/>, #2681), one that scrolls or one with a transform, and none that comes after the anchor is
/// drawn over it, one with a <see cref="BoxStyle.Elevation"/> included (#2806). It follows its anchor, and it is drawn at
/// its own size where a box around the anchor scales what it holds.
/// </para>
/// v1 fence: on the web a painted scrim (<see cref="ScrimStyle"/>) stands in the page, where a box that cuts, scrolls or
/// has a transform cuts it.
/// </summary>
public sealed class Anchored : VisualNode
{
    public override string NodeKind => "anchored";

    /// <summary>Default distance (dp) between the anchor's edge and the panel.</summary>
    public const float DefaultGap = 4;

    /// <summary>
    /// The distance (dp) a panel keeps from the viewport's edges: one its placement would put past the start or the end
    /// edge is moved back inside, and one wider than the room between them starts at the start edge's inset (#1933). The
    /// room a panel has over or under its anchor ends at the same distance from the edge (#2696).
    /// A date picker's calendar, hung under a field that spans its column, left the viewport at every width.
    /// </summary>
    public const float ViewportInset = 8;

    /// <summary>
    /// Every knob is a parameter the <c>Anchored</c> factory mirrors, so a screen writes
    /// <c>Anchored(anchor, panel, open: isOpen, onDismiss: Close)</c> and never an initializer (#2140).
    /// </summary>
    public Anchored(VisualNode anchor, VisualNode panel, AnchorPlacement placement = AnchorPlacement.BottomStart,
        Point? at = null, float gap = DefaultGap, bool open = false, Action? onDismiss = null,
        bool matchAnchorWidth = false, bool openOnHover = false, AnchorPanelRole panelRole = AnchorPanelRole.None,
        int activeIndex = -1, bool describesAnchor = false, BoxStyle? scrimStyle = null, TransitionSpec? motion = null)
    {
        Anchor = anchor;
        Panel = panel;
        Placement = placement;
        At = at;
        Gap = gap;
        Open = open;
        OnDismiss = onDismiss;
        MatchAnchorWidth = matchAnchorWidth;
        OpenOnHover = openOnHover;
        PanelRole = panelRole;
        ActiveIndex = activeIndex;
        DescribesAnchor = describesAnchor;
        ScrimStyle = scrimStyle;
        Motion = motion;
    }

    public VisualNode Anchor { get; init; }

    /// <summary>The floating content. Built unconditionally so the tree shape is stable across
    /// open/close (reconciler identity); realizers emit it only while <see cref="Open"/>.</summary>
    public VisualNode Panel { get; init; }

    public AnchorPlacement Placement { get; }

    /// <summary>
    /// A point of the anchor's box, relative to its top-left corner, where the panel's top-left corner stands
    /// (plus <see cref="Gap"/> on both axes) instead of along the edge <see cref="Placement"/> names: a menu
    /// opened where the pointer asked for it (#1531, <see cref="ContextRequest.At"/>). Null keeps the placement.
    /// </summary>
    public Point? At { get; }

    /// <summary>Distance (dp) between anchor and panel on the placement axis.</summary>
    public float Gap { get; }

    /// <summary>Controlled visibility — components own the state (Menu/Select internally,
    /// Popover through its caller).</summary>
    public bool Open { get; }

    /// <summary>Fired by the invisible outside-tap scrim; null = no scrim (panel only closes
    /// through its own actions).</summary>
    public Action? OnDismiss { get; }

    /// <summary>The panel refuses to be narrower than the anchor (the Select contract) —
    /// CSS <c>min-width:100%</c> of the host; native wraps the panel in a MinWidth box.</summary>
    public bool MatchAnchorWidth { get; }

    /// <summary>Wave 3b (the Tooltip mechanism): the panel shows while the POINTER hovers the
    /// anchor — pure CSS on web (the generated .eq-hoverreveal rules, zero JS), the host's hover
    /// pipeline on native. Keyboard focus reveals it the same way (:has(:focus-visible) — focus
    /// only, because a tooltip popping on every mouse CLICK is in the way). No scrim (hover
    /// leaves = closed); never fires on touch. Composes with <see cref="Open"/> (either shows
    /// the panel).</summary>
    public bool OpenOnHover { get; }

    /// <summary>
    /// What the floating panel IS to assistive tech. <see cref="AnchorPanelRole.Menu"/> and
    /// <see cref="AnchorPanelRole.Listbox"/> make the panel a real <c>role="menu"</c> /
    /// <c>role="listbox"</c> with a deterministic id, number its item rows (the descendants whose
    /// <see cref="PressableRole"/> says MenuItem/Option), and teach the ANCHOR its side of the
    /// pattern: <c>aria-haspopup</c>, <c>aria-controls</c> while open — and for a Listbox the
    /// anchor becomes the <c>combobox</c>, which is what a Select's field is.
    /// </summary>
    public AnchorPanelRole PanelRole { get; }

    /// <summary>
    /// Which item row the KEYBOARD is on, counted over the panel's item rows in tree order —
    /// <c>-1</c> = none. Lowered as <c>aria-activedescendant</c> on the anchor: the highlight the
    /// arrows move is otherwise only PAINT, and a screen reader following the keyboard hears
    /// nothing move. The focus itself stays on the trigger, which is the combobox pattern's own
    /// arrangement.
    /// </summary>
    public int ActiveIndex { get; }

    /// <summary>
    /// The panel DESCRIBES the anchor — the Tooltip contract. The web panel becomes
    /// <c>role="tooltip"</c> with a deterministic id (FNV of its text, the `.eq-desc` rule, so SSR
    /// and hydration agree), and the anchor's root carries <c>aria-describedby</c> pointing at it:
    /// a screen reader reads the hint after the control's own name, whether or not the panel is
    /// visually revealed. Only meaningful with <see cref="OpenOnHover"/>; a menu's panel is not a
    /// description of its trigger.
    /// </summary>
    public bool DescribesAnchor { get; }

    /// <summary>
    /// Visual style for the outside-tap scrim (mega-menu page dimming): when set (and
    /// <see cref="OnDismiss"/> is wired), the viewport-covering scrim PAINTS instead of being
    /// invisible — background/gradient/backdrop-blur compose exactly like a Box. Ignored for
    /// hover-open panels (they have no scrim). <c>null</c> = the historical invisible scrim.
    /// </summary>
    public BoxStyle? ScrimStyle { get; }

    /// <summary>The open/close lift distance (dp) when <see cref="Motion"/> is set — a nudge
    /// toward the anchor, not a journey (spec §06's Presence rule, halved).</summary>
    public const float MotionLiftDp = 8;

    /// <summary>
    /// OPEN/CLOSE motion (the mega-menu contract): when set, the panel and the scrim stay MOUNTED
    /// across open/close — the tree keeps its shape, so both states share element identity — and
    /// visibility glides per this spec: the panel fades while lifting <see cref="MotionLiftDp"/>
    /// toward the anchor, the scrim cross-fades alongside. A closed panel ends
    /// <c>visibility:hidden</c> — outside hit-testing and the focus order (pure CSS: opacity/
    /// transform/visibility transitions; no JS). Photon fence: the overlay animator (panels keep
    /// snapping until it lands). <c>null</c> = mount/unmount (the historical snap). Keep building
    /// the LAST panel content while closed — an emptied panel would collapse mid-fade.
    /// </summary>
    public TransitionSpec? Motion { get; }

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
