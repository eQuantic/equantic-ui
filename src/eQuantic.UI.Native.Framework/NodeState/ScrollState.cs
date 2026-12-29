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

    /// <summary>The total of <see cref="ScrollView.OffsetCorrection"/> last acted on, or null before the
    /// view stated one.</summary>
    public float? CorrectionSeen;

    /// <summary>What the content has moved the view by: the changes of that total, without what an end refused, and what
    /// an end that came nearer took. A finger's scroll, counted from its press, goes on from there.</summary>
    public float Corrected;

    /// <summary>How far the end of content that shrank pulled the view back in the last frame drawn. A box that shrank
    /// above the view did both: it brought the end nearer, and its correction comes with the next build. Flutter corrects
    /// an offset before it clamps it, so the correction is counted from where the view stood before the cut, or one
    /// shrink would move it twice.</summary>
    public float Cut;

    /// <summary>What the same end took from <see cref="Target"/>.</summary>
    public float TargetCut;

    /// <summary>How far the content scrolled in the last frame drawn, 0 before the first.</summary>
    public float Range;

    /// <summary>Whether the clock holds it among the gliding views, so it is listed once.</summary>
    public bool Listed;

    /// <summary>Whether its position left the tree: a glide in flight ends there, where the path's
    /// would have gone on moving whatever node took the path next.</summary>
    public bool Released;

    /// <summary>
    /// Where <paramref name="scroll"/> stands, as asked: where its request says while the view has not honoured it, where
    /// the view stood on this axis, moved by what its content grew by since (<see cref="Moved"/>), or the node's own
    /// <c>Offset</c> for a view that opens. Clamped by whoever measures it, who alone knows the range, and written by nobody
    /// until <see cref="Settle(ScrollView, float, float)"/>.
    /// </summary>
    public float Standing(ScrollView scroll) =>
        Pending(scroll) is { } request ? Asked(request.Offset)
        : Horizontal == Across(scroll) ? Moved(Offset, Cut, Growth(scroll))
        : Asked(scroll.Offset);

    /// <summary>
    /// Writes where the frame's layout put <paramref name="scroll"/>: an offset asked past the end settles at the end that
    /// layout gives it, so content that arrives later does not move the view again, and a glide toward the place it left,
    /// by a request or by turning, ends. A glide's target settles inside <paramref name="range"/> too: a range that shrank
    /// under a glide left it out of reach, and the glide chased it, never landing and asking for frames for ever.
    /// <para>
    /// The change of the view's correction is spent here, once, on the view and on the destination of its glide, so the
    /// scroll in flight goes on over content that moved under it. What the end refuses of it is let go, as Flutter corrects
    /// an offset, then clamps it, and owes nothing: by the next change the content has moved and the reader may have
    /// scrolled, and what was refused then would be a jump. What a range that shrank takes from the view is kept as its
    /// <see cref="Cut"/> until the next frame.
    /// </para>
    /// </summary>
    public void Settle(ScrollView scroll, float standing, float range)
    {
        var end = MathF.Max(0, range);
        var request = Pending(scroll);
        if (Horizontal != Across(scroll)) Open(scroll);
        else Correct(request is { } to ? Asked(to.Offset) : null, Growth(scroll), standing, end);

        if (request is { } honoured)
        {
            Requested = honoured.Version;
            Target = null;
            TargetCut = 0;
        }

        CorrectionSeen = scroll.OffsetCorrection ?? CorrectionSeen;
        Settle(standing, range);
    }

    /// <summary>Writes where the frame's layout put what scrolls here and is no <see cref="ScrollView"/>, which nothing
    /// asks to go anywhere: a panel cut to its room.</summary>
    public void Settle(float standing, float range)
    {
        Offset = standing;
        Range = MathF.Max(0, range);
        if (Target is { } target) Target = Math.Clamp(target, 0, Range);
    }

    /// <summary>Starts the view on the axis <paramref name="scroll"/> has: nothing of where it stood on another is of any
    /// use there, and its content's growth is counted from the total it states now.</summary>
    private void Open(ScrollView scroll)
    {
        Horizontal = Across(scroll);
        CorrectionSeen = null;
        Target = null;
        Cut = TargetCut = 0;
    }

    /// <summary>
    /// Counts what the content moved the view by in this frame, and moves a glide's destination with it.
    /// </summary>
    /// <param name="requested">Where the app asked the view to go in this frame, or null when it did not. The view stands by
    /// it, and not by its correction, so nothing past the end is the correction's.</param>
    /// <param name="growth">What the content before the offset grew by since the last frame.</param>
    /// <param name="standing">Where the frame's final layout put the view.</param>
    /// <param name="end">How far the content scrolls in that layout.</param>
    private void Correct(float? requested, float growth, float standing, float end)
    {
        var moved = Moved(Offset, Cut, growth);
        var refused = requested is null ? Math.Clamp(moved - standing, 0, MathF.Max(0, moved - Offset)) : 0;
        Corrected += moved - Offset - refused;
        var cut = CutFrom(requested ?? moved - refused, standing);
        Corrected -= cut;

        if (Target is { } target)
        {
            var aimed = Moved(target, TargetCut, growth);
            Target = Math.Clamp(aimed, 0, end);
            TargetCut = CutFrom(aimed, Target.Value);
        }
        else TargetCut = 0;

        Cut = cut;
    }

    /// <summary>What the content before the offset grew by since the view was last drawn: the change of its running total.
    /// The first total a view states moves nothing, and the same total moves nothing again, however often it is built.</summary>
    private float Growth(ScrollView scroll) =>
        scroll.OffsetCorrection is { } total && CorrectionSeen is { } seen ? total - seen : 0;

    /// <summary>Where a view, or a glide's destination, at <paramref name="at"/> goes when the content before it grew by
    /// <paramref name="growth"/>. Past the far end it is clamped by whoever reads it, and before the start there is nothing
    /// to wait for.</summary>
    private float Moved(float at, float cut, float growth) =>
        growth == 0 ? at : MathF.Max(0, at + GivenBack(cut, at, growth) + growth);

    /// <summary>How much of the way from <paramref name="asked"/> back to <paramref name="standing"/> is the content's
    /// doing: past the end it had before, the app asked for more than there was, and nothing was cut.</summary>
    private float CutFrom(float asked, float standing) => MathF.Max(0, MathF.Min(asked, Range) - standing);

    /// <summary>
    /// How much of a <paramref name="cut"/> the next correction starts from, for a view or a destination now at
    /// <paramref name="at"/>. All of it while that is still the end, whose content may have grown again since. Once a
    /// finger, a wheel or a key took it from there, it stands where they put it over content that has already moved, so
    /// the cut only makes up for the shrink it came with.
    /// </summary>
    private float GivenBack(float cut, float at, float growth) => at < Range ? Math.Clamp(-growth, 0, cut) : cut;

    /// <summary>An offset as an app writes one: nothing under 0, and 0 for one that is no finite number, as a browser
    /// reads it. A fraction of a range that was still 0 is that, and kept here it would leave the view nowhere.</summary>
    public static float Asked(float offset) => float.IsFinite(offset) && offset > 0 ? offset : 0;

    private ScrollRequest? Pending(ScrollView scroll) =>
        scroll.Request is { } request && request.Version != Requested ? request : null;

    private static bool Across(ScrollView scroll) => scroll.Axis == ScrollAxis.Horizontal;

    /// <summary>The position left the tree.</summary>
    public void Dispose() => Released = true;
}
