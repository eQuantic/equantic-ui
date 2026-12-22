namespace eQuantic.UI.Primitives;

/// <summary>
/// A gradient out from a centre along an ellipse (#2528): CSS's <c>radial-gradient()</c>. A stop's offset is the
/// fraction of the ellipse's radius, the centre is a fraction of the box on each axis, and the ellipse is sized by a
/// <see cref="RadialExtent"/>, as a <see cref="RadialOpacityGradient"/>'s is. Written
/// <c>Brush.Radial(new Point(0.5f, 0), RadialExtent.Dp(400, 300), glow, transparent)</c>.
/// </summary>
public sealed record RadialGradient : Gradient
{
    public RadialGradient(Point center, RadialExtent extent, IReadOnlyList<GradientStop> stops) : base(stops)
    {
        if (!OpacityGradient.Holds(center.X) || !OpacityGradient.Holds(center.Y))
            throw new ArgumentOutOfRangeException(nameof(center), center,
                "A radial gradient's centre is a finite fraction of the box on each axis, at most a million either way: (0.5, 0.5) is its middle.");
        Center = center;
        Extent = extent;
    }

    /// <summary>The centre as fractions of the box on each axis: (0.5, 0.5) is the middle.</summary>
    public Point Center { get; }

    /// <summary>How large the ellipse is.</summary>
    public RadialExtent Extent { get; }

    /// <inheritdoc/>
    public override BrushKind BrushKind => BrushKind.Radial;

    private protected override TResult Dispatch<TState, TResult>(IBrushVisitor<TState, TResult> visitor, TState state) =>
        visitor.Visit(this, state);
}
