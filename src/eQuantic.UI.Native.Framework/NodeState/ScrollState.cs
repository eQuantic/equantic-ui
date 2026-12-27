using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Framework;

/// <summary>
/// What a <see cref="ScrollView"/>'s position keeps: where the host scrolled it, and where
/// a wheel or a fling sent it while it glides there. Moved through the host's
/// <see cref="ScrollClock"/>; read by the layout and written by the paint walk, off the node the frame keeps.
/// </summary>
internal sealed class ScrollState : IDisposable
{
    /// <summary>Where the view stands: the node's own <c>Offset</c> from the first frame that drew it
    /// (<see cref="Horizontal"/>), and then where the host scrolled it or the app asked it to go.</summary>
    public float Offset;

    /// <summary>The axis the view was opened on, or null before the first frame that drew it, which starts it at the
    /// node's own <c>Offset</c>, and nothing reads that again (#2641). A view that turns to the other axis is opened
    /// again, since where it stood on one says nothing of the other.</summary>
    public bool? Horizontal;

    /// <summary>Where the view glides to, or null when it does not.</summary>
    public float? Target;

    /// <summary>Whether an ask sent it to <see cref="Target"/> (<see cref="ScrollClock.GlideTo"/>), and not the person.</summary>
    public bool Sent;

    /// <summary>The version of the last <see cref="ScrollRequest"/> the view went to, or null
    /// while it has honoured none: the same request built again moves nothing.</summary>
    public int? Requested;

    /// <summary>Whether the clock holds it among the gliding views, so it is listed once.</summary>
    public bool Listed;

    /// <summary>Whether its position left the tree: a glide in flight ends there, where the path's
    /// would have gone on moving whatever node took the path next.</summary>
    public bool Released;

    /// <summary>
    /// Where <paramref name="scroll"/> stands, as asked: where its request says while the view has not honoured it, where
    /// the view stood on this axis, or the node's own <c>Offset</c> for a view that opens. Clamped by whoever measures it,
    /// who alone knows the range, and written by nobody until <see cref="Settle(ScrollView, float, float)"/>.
    /// </summary>
    public float Standing(ScrollView scroll) =>
        Pending(scroll) is { } request ? Asked(request.Offset)
        : Horizontal == Across(scroll) ? Offset
        : Asked(scroll.Offset);

    /// <summary>
    /// Writes where the frame's layout put <paramref name="scroll"/>: an offset asked past the end settles at the end that
    /// layout gives it, so content that arrives later does not move the view again, and a glide toward the place it left,
    /// by a request or by turning, ends. A glide's target settles inside <paramref name="range"/> too: a range that shrank
    /// under a glide left it out of reach, and the glide chased it, never landing and asking for frames for ever.
    /// </summary>
    public void Settle(ScrollView scroll, float standing, float range)
    {
        var asked = Pending(scroll);
        if (asked is not null || Horizontal != Across(scroll)) Target = null;
        if (asked is { } request) Requested = request.Version;
        Horizontal = Across(scroll);
        Settle(standing, range);
    }

    /// <summary>Writes where the frame's layout put what scrolls here and is no <see cref="ScrollView"/>, which nothing
    /// asks to go anywhere: a panel cut to its room.</summary>
    public void Settle(float standing, float range)
    {
        Offset = standing;
        if (Target is { } target) Target = Math.Clamp(target, 0, MathF.Max(0, range));
    }

    /// <summary>An offset as an app writes one: nothing under 0, and 0 for one that is no finite number, as a browser
    /// reads it. A fraction of a range that was still 0 is that, and kept here it would leave the view nowhere.</summary>
    public static float Asked(float offset) => float.IsFinite(offset) && offset > 0 ? offset : 0;

    private ScrollRequest? Pending(ScrollView scroll) =>
        scroll.Request is { } request && request.Version != Requested ? request : null;

    private static bool Across(ScrollView scroll) => scroll.Axis == ScrollAxis.Horizontal;

    /// <summary>The position left the tree.</summary>
    public void Dispose() => Released = true;
}
