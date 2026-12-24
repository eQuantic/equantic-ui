namespace eQuantic.UI.Native.Framework;

/// <summary>
/// What a <see cref="Primitives.ScrollView"/>'s position keeps: where the host scrolled it, and where
/// a wheel or a fling sent it while it glides there. Moved through the host's
/// <see cref="ScrollClock"/>; read off the position by the layout and the paint walk.
/// </summary>
internal sealed class ScrollState : IDisposable
{
    /// <summary>The offset the host scrolled to, or null while nothing has: the node's own
    /// <c>Offset</c> stands until then.</summary>
    public float? Offset;

    /// <summary>Where the view glides to, or null when it does not. A view that glides has an
    /// <see cref="Offset"/>: where it glides from.</summary>
    public float? Target;

    /// <summary>The version of the last <see cref="Primitives.ScrollRequest"/> the view went to, or null
    /// while it has honoured none: the same request built again moves nothing.</summary>
    public int? Requested;

    /// <summary>The total of <see cref="Primitives.ScrollView.OffsetCorrection"/> last acted on, or null before the
    /// view stated one.</summary>
    public float? CorrectionSeen;

    /// <summary>What the content has moved the view by: the changes of that total, without what an end refused, and what
    /// an end that came nearer took. A finger's scroll, counted from its press, goes on from there.</summary>
    public float Corrected;

    /// <summary>What was added to <see cref="Corrected"/> since the view was last painted, which the range of the
    /// frame's final layout may still refuse.</summary>
    public float CorrectionPending;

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
    /// Moves the view by the change of its correction, and a glide's destination by the same amount, so the scroll in
    /// flight goes on over content that moved under it. The first total a view states moves nothing, and the
    /// same total moves nothing again, however often a frame measures the view.
    /// <para>
    /// What an end refuses is let go, as Flutter corrects an offset, then clamps it, and owes nothing: by the next change
    /// the content has moved and the reader may have scrolled, and what was refused then would be a jump.
    /// </para>
    /// </summary>
    /// <param name="total">The running total the view is built with.</param>
    /// <param name="standing">Where the view stands while the host has not scrolled it: the node's own offset.</param>
    public void Correct(float total, float standing)
    {
        var change = total - (CorrectionSeen ?? total);
        CorrectionSeen = total;
        if (change == 0) return;
        var was = Offset ?? standing;
        // Kept as asked past the far end and clamped where it is read, as a request is: the frame's measures may be
        // provisional. Before the start there is nothing to wait for.
        var to = MathF.Max(0, was + GivenBack(Cut, was, change) + change);
        Offset = to;
        Corrected += to - was;
        CorrectionPending += to - was;
        if (Target is { } target) Target = MathF.Max(0, target + GivenBack(TargetCut, target, change) + change);
        Cut = TargetCut = 0;
    }

    /// <summary>
    /// Leaves the view at <paramref name="standing"/>, where the frame's final layout puts it, and a glide's destination
    /// inside <paramref name="range"/>. What the range refused of a correction moved nothing, no more than the correction
    /// put there, and what a range that shrank took from the view is kept as its <see cref="Cut"/>.
    /// </summary>
    public void Settle(float standing, float range)
    {
        var asked = Offset ?? standing;
        var refused = CorrectionPending > 0 ? Math.Clamp(asked - standing, 0, CorrectionPending) : 0;
        Corrected -= refused;
        CorrectionPending = 0;
        Cut = CutFrom(asked - refused, standing);
        Corrected -= Cut;
        if (Offset is not null) Offset = standing;

        TargetCut = 0;
        if (Target is { } target)
        {
            var landing = Math.Clamp(target, 0, range);
            TargetCut = CutFrom(target, landing);
            Target = landing;
        }

        Range = range;
    }

    /// <summary>How much of the way from <paramref name="asked"/> back to <paramref name="standing"/> is the content's
    /// doing: past the end it had before, the app asked for more than there was, and nothing was cut.</summary>
    private float CutFrom(float asked, float standing) => MathF.Max(0, MathF.Min(asked, Range) - standing);

    /// <summary>
    /// How much of a <paramref name="cut"/> the next correction starts from, for a view or a destination now at
    /// <paramref name="at"/>. All of it while that is still the end, whose content may have grown again since. Once a
    /// finger, a wheel or a key took it from there, it stands where they put it over content that has already moved, so
    /// the cut only makes up for the shrink it came with.
    /// </summary>
    private float GivenBack(float cut, float at, float change) => at < Range ? Math.Clamp(-change, 0, cut) : cut;

    /// <summary>The position left the tree.</summary>
    public void Dispose() => Released = true;
}
