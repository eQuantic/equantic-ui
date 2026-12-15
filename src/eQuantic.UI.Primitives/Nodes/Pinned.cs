namespace eQuantic.UI.Primitives;

/// <summary>
/// Spec S7 — scroll-anchored chrome (section headers): the child renders in flow, but PINS to the
/// start of the scroll viewport once scrolling would push it out, offset by <see cref="Offset"/>.
/// Vertical scrolling: CSS <c>position: sticky; top</c> on the web, the scroll view's pinning pass on
/// Photon. A <see cref="Float"/> header is fixed chrome instead, out of the flow.
/// </summary>
public sealed class Pinned : SingleChildNode
{
    public override string NodeKind => "pinned";

    public Pinned(VisualNode child, float offset = 0)
        : base(child)
    {
        Offset = offset;
    }


    /// <summary>Distance from the viewport's start edge while pinned (dp).</summary>
    public float Offset { get; init; }

    /// <summary>
    /// FLOATING chrome (the fixed header): the bar paints ABOVE the page at <see cref="Offset"/> from the
    /// window's top, spans the window, and takes no room and no gap in its parent, so the content slides
    /// underneath (give the first section its own top padding). It does not scroll, and the scroller it is
    /// written in does not clip it. The web writes <c>position: fixed; left: 0; right: 0</c>, and Photon lays
    /// it out against the window the same way (#2161).
    /// </summary>
    public bool Float { get; init; }

    /// <summary>
    /// SCROLL-LINKED style (the handoff's transparent-until-scrolled header, Flutter's
    /// <c>scrolledUnderElevation</c>): every member of this diff applies, over
    /// <see cref="ScrolledBase"/>, while the surface the header pins to has scrolled past
    /// <see cref="ScrolledThreshold"/>. That surface is the nearest <see cref="ScrollView"/> around
    /// the header, or the page when it is in none. <c>null</c> = none.
    /// </summary>
    public StyleDiff? ScrolledStyle { get; init; }

    /// <summary>How far, in dp, a header's surface scrolls before <see cref="ScrolledStyle"/> applies.</summary>
    public const float ScrolledThreshold = 8;

    /// <summary>
    /// What <see cref="ScrolledStyle"/> is laid over. A header draws nothing of its own, and its
    /// border is the hairline along its BOTTOM edge, the edge the content scrolls under.
    /// </summary>
    public static BoxStyle ScrolledBase { get; } = new() { BorderSides = BorderSides.Bottom };

    /// <summary>Spec S6: animates the swap INTO and out of <see cref="ScrolledStyle"/> — without it
    /// the bar flips from transparent to veiled in one frame. <c>null</c> = snap.</summary>
    public TransitionSpec? Transition { get; init; }

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
