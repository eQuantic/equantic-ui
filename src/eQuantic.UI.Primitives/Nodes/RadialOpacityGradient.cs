namespace eQuantic.UI.Primitives;

/// <summary>
/// A mask whose opacity runs outward from a point along an ellipse (#1938): the offset of a stop is the
/// fraction of the ellipse's radius, so 0 is the centre and 1 is the ellipse's edge. The centre is a
/// fraction of the box on each axis, the rule <see cref="ArtworkPattern.Anchor"/> and <see cref="Image.FocalPoint"/>
/// follow, and the ellipse is sized by a <see cref="RadialExtent"/>.
/// </summary>
public sealed record RadialOpacityGradient : OpacityGradient
{
    public RadialOpacityGradient(Point center, RadialExtent extent, IReadOnlyList<OpacityStop> stops)
        : base(stops)
    {
        if (!Holds(center.X) || !Holds(center.Y))
            throw new ArgumentOutOfRangeException(nameof(center), center,
                "A radial mask's centre is a finite fraction of the box on each axis, at most a million either way: (0.5, 0.5) is its middle.");
        Center = center;
        Extent = extent;
    }

    /// <inheritdoc/>
    public override OpacityGradientKind GradientKind => OpacityGradientKind.Radial;

    /// <summary>The ellipse's centre as fractions of the box on each axis: (0.5, 0.5) is the middle.</summary>
    public Point Center { get; }

    /// <summary>How large the ellipse is.</summary>
    public RadialExtent Extent { get; }

    private protected override TResult Dispatch<TState, TResult>(IOpacityGradientVisitor<TState, TResult> visitor, TState state) =>
        visitor.Visit(this, state);
}
