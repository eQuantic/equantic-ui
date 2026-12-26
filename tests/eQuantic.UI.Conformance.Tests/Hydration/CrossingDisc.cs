namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>The figure <see cref="CrossingKeptPage"/> holds, which nothing on the wire names.</summary>
public sealed class CrossingDisc : CrossingFigure
{
    public double Radius { get; set; } = 2;

    public override double Area() => 3 * Radius * Radius;
}
