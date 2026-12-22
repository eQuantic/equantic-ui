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

    /// <summary>Where the view glides to, or null when it does not.</summary>
    public float? Target;

    /// <summary>The version of the last <see cref="Primitives.ScrollRequest"/> the view went to, or null
    /// while it has honoured none: the same request built again moves nothing.</summary>
    public int? Requested;

    /// <summary>The total of <see cref="Primitives.ScrollView.OffsetCorrection"/> last acted on, or null before the
    /// view was first drawn.</summary>
    public float? CorrectionSeen;

    /// <summary>How much of that total the view has taken: what it could not take stays owed, and goes with the next
    /// change.</summary>
    public float CorrectionTaken;

    /// <summary>What was added to <see cref="CorrectionTaken"/> since the view was last painted, which the range of the
    /// frame's final layout may still refuse.</summary>
    public float CorrectionPending;

    /// <summary>Whether the clock holds it among the gliding views, so it is listed once.</summary>
    public bool Listed;

    /// <summary>Whether its position left the tree: a glide in flight ends there, where the path's
    /// would have gone on moving whatever node took the path next.</summary>
    public bool Released;

    /// <summary>
    /// Moves the view by the change of its correction, and a glide's destination by the same amount, so the scroll in
    /// flight goes on over content that moved under it. The first total a view is drawn with moves nothing, and the
    /// same total moves nothing again, however often a frame measures the view.
    /// </summary>
    /// <param name="total">The running total the view is built with.</param>
    /// <param name="standing">Where the view stands while the host has not scrolled it: the node's own offset.</param>
    public void Correct(float total, float standing)
    {
        if (CorrectionSeen is null)
        {
            CorrectionSeen = CorrectionTaken = total;
            return;
        }

        if (CorrectionSeen == total) return;
        CorrectionSeen = total;
        var owed = total - CorrectionTaken;
        var from = Offset ?? standing;
        // Kept as asked past the far end and clamped where it is read, as a request is: the frame's measures may be
        // provisional. Before the start there is nothing to wait for.
        var to = MathF.Max(0, from + owed);
        Offset = to;
        CorrectionTaken += to - from;
        CorrectionPending += to - from;
        if (Target is { } target) Target = MathF.Max(0, target + owed);
    }

    /// <summary>
    /// Takes back from the correction what the frame's final range refused: <paramref name="past"/> is how far beyond
    /// the content's end the offset was left, and no more than the correction put there is given back.
    /// </summary>
    public void SettleCorrection(float past)
    {
        if (past > 0 && CorrectionPending > 0) CorrectionTaken -= MathF.Min(past, CorrectionPending);
        CorrectionPending = 0;
    }

    /// <summary>The position left the tree.</summary>
    public void Dispose() => Released = true;
}
