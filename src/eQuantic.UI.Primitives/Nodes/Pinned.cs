namespace eQuantic.UI.Primitives;

/// <summary>
/// Spec S7 — scroll-anchored chrome (section headers): the child renders in flow, but PINS to the
/// start of the scroll viewport once scrolling would push it out, offset by <see cref="Offset"/>, and is
/// let go at the end of its parent. Vertical scrolling, CSS <c>position: sticky; top</c> on the web and the
/// layout's own pin on Photon, which draws it where the web does at every scroll offset. A <see cref="Float"/>
/// header is fixed chrome instead, out of the flow.
/// <para>
/// It is as tall as its child whatever holds it: a rail in a <see cref="Flexible"/>'s share, or in a row that stretches,
/// travels inside the height it was given instead of filling it (#2590).
/// </para>
/// </summary>
public sealed class Pinned : SingleChildNode
{
    public override string NodeKind => "pinned";

    public Pinned(VisualNode child, Space offset = default)
        : base(child)
    {
        Offset = offset;
    }


    /// <summary>Distance from the viewport's start edge while pinned, a step of the theme's scale or a literal.</summary>
    public Space Offset { get; init; }

    /// <summary>
    /// How much of this header scrolls away before it pins (dp), Flutter's <c>maxExtent - minExtent</c>: the header
    /// pins at <see cref="Offset"/> less this, so a header 200 tall that pins its last 56 points collapses 144.
    /// The realizer twin of that difference, which keeps <see cref="Pinned"/> the one node every header lowers to.
    /// <para>
    /// The header is drawn at <c>max(flow, min(Offset - CollapseExtent, end - extent))</c> from the viewport's start,
    /// <c>flow</c> being where it stands in flow and <c>end</c> the end of its parent's content box: it is released
    /// there, and pushed off with its section, and it never moves above its place in flow.
    /// </para>
    /// <para>
    /// A header that collapses also publishes how far it has: <c>clamp((Offset - top) / CollapseExtent, 0, 1)</c>,
    /// <c>top</c> being where it is drawn, which the boxes inside it blend into their <see cref="BoxStyle.Collapsed"/>
    /// look by. A header that collapses nothing (zero, the default) passes the fraction of the one around it through.
    /// </para>
    /// <para>A <see cref="Float"/> header is fixed to the window and collapses nothing, whatever this says.</para>
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A negative extent, which would pin the header below where it
    /// stands in flow.</exception>
    public float CollapseExtent
    {
        get => _collapseExtent;
        init
        {
            // NaN passes a plain "< 0" and infinity too, and neither is a distance a header can collapse by.
            if (!float.IsFinite(value) || value < 0)
                throw new ArgumentOutOfRangeException(nameof(CollapseExtent), value,
                    "A header collapses by a distance of zero or more, and never by less than none.");
            _collapseExtent = value;
        }
    }

    private readonly float _collapseExtent;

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
    /// <c>scrolledUnderElevation</c>): every member of this diff applies, over a header that draws
    /// nothing of its own, while the surface the header pins to has scrolled past
    /// <see cref="ScrolledThreshold"/>. That surface is the nearest <see cref="ScrollView"/> around
    /// the header, or the page when it is in none. <c>null</c> = none.
    /// </summary>
    /// <exception cref="ArgumentException">A diff that sets <see cref="StyleDiff.Type"/>: a header hands no type down, so
    /// it would change no text. A box inside the header states it in its own <see cref="BoxStyle.Scrolled"/>.</exception>
    public StyleDiff? ScrolledStyle
    {
        get;
        init => field = value?.Type is null
            ? value
            : throw new ArgumentException(
                "A header's scrolled style cannot set Type: a header hands no type down. "
                + "A box inside it sets one in its own Scrolled look.", nameof(ScrolledStyle));
    }

    /// <summary>How far, in dp, a header's surface scrolls before <see cref="ScrolledStyle"/> applies.</summary>
    public const float ScrolledThreshold = 8;

    /// <summary>Spec S6: animates the swap INTO and out of <see cref="ScrolledStyle"/> — without it
    /// the bar flips from transparent to veiled in one frame. <c>null</c> = snap.</summary>
    public TransitionSpec? Transition { get; init; }

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
