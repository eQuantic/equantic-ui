namespace eQuantic.UI.Primitives;

/// <summary>
/// A CONTINUOUS gesture (spec S9): the child follows the finger along one axis between
/// <see cref="Min"/> and <see cref="Max"/>, and on release the caller is told where it ended so it
/// can decide what that meant. Swipe-to-reveal, pull-to-refresh and a sheet's own detents are all
/// this node plus a decision.
/// <para>
/// CONTROLLED like everything else: the node does not remember where it was left. The host tracks
/// the LIVE finger, and <see cref="RestOffset"/> — which the caller owns — is where the child glides
/// when the finger lifts. A row that stays open after a swipe is a caller that set RestOffset to
/// -96 in <see cref="OnReleased"/>; one that springs back is a caller that left it at 0.
/// </para>
/// </summary>
public sealed class Draggable : SingleChildNode
{
    public override string NodeKind => "draggable";

    /// <summary>Every knob is a constructor argument, which the factory mirrors (#2149).</summary>
    public Draggable(VisualNode child, Action<float>? onReleased = null, DragAxis axis = DragAxis.Vertical,
        float min = 0, float max = 0, float restOffset = 0, Action<float>? onMoved = null, bool normalized = false,
        bool follows = true)
        : base(child)
    {
        OnReleased = onReleased;
        Axis = axis;
        Min = min;
        Max = max;
        RestOffset = restOffset;
        OnMoved = onMoved;
        Normalized = normalized;
        Follows = follows;
    }

    public DragAxis Axis { get; }

    /// <summary>
    /// Travel limits along the axis. Negative is up, or toward the START of the reading on a horizontal
    /// axis: horizontal travel is toward the END in every direction, so a row that opens toward its start
    /// has a negative <see cref="Min"/> under left to right and under right to left alike. The web
    /// reads the direction where the surface sits and does the negation; Photon lays out left to right
    /// for 1.0, where toward the end is toward the right.
    /// </summary>
    public float Min { get; }
    public float Max { get; }

    /// <summary>Where the child sits when no finger is on it — the CALLER's state, not the node's. On a
    /// horizontal axis it is measured toward the end, as the limits are.</summary>
    public float RestOffset { get; }

    /// <summary>The offset at the moment of release. The caller decides what it meant.</summary>
    public Action<float>? OnReleased { get; init; }

    /// <summary>
    /// Reported on EVERY move while the gesture is live — a slider's value has to follow the thumb,
    /// not wait for the finger to lift. Opt-in, because it costs a re-render per frame: leave it
    /// null and the offset paints without rebuilding anything, which is what a sheet wants.
    /// </summary>
    public Action<float>? OnMoved { get; }

    /// <summary>
    /// Report the offset as a FRACTION of the surface's own extent along the axis, rather than in
    /// dp. A slider's track is fluid — the component cannot know its pixel width, and the host can,
    /// so it converts. <see cref="Min"/> and <see cref="Max"/> are then fractions too.
    /// </summary>
    public bool Normalized { get; }

    /// <summary>
    /// Whether the subtree follows the finger. True for anything that IS the thing being moved — a
    /// sheet, a swiped row. False when the caller repaints the position itself from
    /// <see cref="OnMoved"/>: a slider's thumb is placed by its value, and translating it as well
    /// would move it twice.
    /// </summary>
    public bool Follows { get; }

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
