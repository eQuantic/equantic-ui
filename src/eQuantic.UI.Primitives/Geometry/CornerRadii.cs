namespace eQuantic.UI.Primitives;

/// <summary>
/// Per-corner radii for a rounded rectangle, stated from the start, as <see cref="EdgeInsets"/> is: top start, top
/// end, bottom end and bottom start. Where the text runs right to left the start is on the right, so the web
/// realizer mirrors a corner that differs from the one across (#814). Photon draws left to right, where the start is
/// the left. A SHARED style value: components author with it, the web realizer formats border-radius, the Photon
/// engine normalizes and rasterizes it (overflowing radii clamp CSS-style at render time, so <c>Radius.Full</c> is
/// safe everywhere).
/// </summary>
public readonly record struct CornerRadii(float TopStart, float TopEnd, float BottomEnd, float BottomStart)
{
    public static readonly CornerRadii Zero = new(0, 0, 0, 0);

    /// <summary>Uniform radius on all four corners.</summary>
    public CornerRadii(float uniform) : this(uniform, uniform, uniform, uniform) { }

    public bool IsZero => TopStart == 0 && TopEnd == 0 && BottomEnd == 0 && BottomStart == 0;

    /// <summary>All four radii reduced by <paramref name="amount"/> (floored at 0) — used when insetting
    /// a shape (e.g. drawing an inside border as a centered stroke on the deflated rect).</summary>
    public CornerRadii Deflate(float amount) => new(
        MathF.Max(0, TopStart - amount),
        MathF.Max(0, TopEnd - amount),
        MathF.Max(0, BottomEnd - amount),
        MathF.Max(0, BottomStart - amount));
}
