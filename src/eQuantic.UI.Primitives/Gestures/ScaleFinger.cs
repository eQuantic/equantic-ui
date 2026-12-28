namespace eQuantic.UI.Primitives;

/// <summary>A finger a <see cref="ScaleGestureRecognizer"/> follows.</summary>
[TwinIsTranspiled]
internal sealed class ScaleFinger
{
    public ScaleFinger(int pointer, Point at)
    {
        Pointer = pointer;
        At = at;
        From = at;
    }

    public int Pointer { get; }

    /// <summary>Where it is.</summary>
    public Point At { get; set; }

    /// <summary>Where it was as the latest finger landed or the latest gesture ended: its travel to the slop counts from
    /// there.</summary>
    public Point From { get; set; }

    /// <summary>Whether what it does counts: it went past the slop, or it joined a gesture that was going.</summary>
    public bool Counts { get; set; }
}
