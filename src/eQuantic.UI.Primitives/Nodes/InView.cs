namespace eQuantic.UI.Primitives;

/// <summary>
/// Tells you when its child is ON SCREEN, and when it leaves.
/// <para>
/// The question a table of contents actually asks is "which heading is the reader looking at", and
/// the only way to answer it was the page's scroll position — which lives on a
/// <see cref="ScrollView"/>, so an article had to be wrapped in one. That changes the scroll model
/// of the whole page: the sticky header stops sticking to the window, the browser's own scroll
/// restoration stops working, and the address bar stops hiding on a phone.
/// </para>
/// <para>
/// A raw offset would not have helped much either. It is a number in the page's coordinates, and
/// answering "is this heading past it" needs every heading's position — measurement a write-once
/// component has no business doing, and cannot do the same way on both targets. Presence is the
/// question; presence is what this reports.
/// </para>
/// <para>
/// Layout-transparent: it takes no space and draws nothing. The web attaches an
/// <c>IntersectionObserver</c> (no scroll listener, so no work on frames where nothing crosses);
/// Photon compares what it draws with the surface once a frame, which it is already walking.
/// </para>
/// </summary>
public sealed class InView : SingleChildNode
{
    public override string NodeKind => "inView";

    public InView(VisualNode child, Action<bool> onChanged)
        : base(child)
    {
        OnChanged = onChanged;
    }

    /// <summary>
    /// Fires on the TRANSITIONS only — true when the child comes into view, false when it goes.
    /// Not once a frame while it is there: a callback that fires sixty times a second is a callback
    /// every caller has to debounce, and the framework can just not do that.
    /// <para>
    /// Not on screen is what a child is taken for until this says otherwise, so one that mounts off screen says nothing. What
    /// it said last stands while its child becomes another node (#3353).
    /// </para>
    /// </summary>
    public Action<bool> OnChanged { get; init; }

    /// <summary>
    /// How much of the child has to be showing before it counts, 0–1. The default is any sliver of
    /// it; a table of contents usually wants a heading to count only once it is properly on screen.
    /// <para>
    /// A child larger than what it scrolls in, the window or a scroll view, never shows whole, so it counts
    /// when it fills that part of the height and of the width it can take there: at 0.5, a post three windows
    /// tall counts once it fills half the height of the window (<see cref="InViewThreshold"/>). A child that
    /// fits is asked for that part of itself.
    /// </para>
    /// <para>
    /// A child with no area, as an empty mark at the end of a list, has no part to ask for: it is on screen when the place it
    /// stands at is.
    /// </para>
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A number that is no part of the child: under 0, over 1 or NaN. A
    /// percentage is written as a fraction, 0.5 and not 50.</exception>
    public float Threshold
    {
        get => _threshold;
        init
        {
            // NaN is neither, and fails both.
            if (!(value >= 0 && value <= 1))
                throw new ArgumentOutOfRangeException(nameof(Threshold), value,
                    "A threshold is the part of the child that has to show, from 0, any sliver of it, to 1, all of it.");
            _threshold = value;
        }
    }

    private readonly float _threshold;

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
