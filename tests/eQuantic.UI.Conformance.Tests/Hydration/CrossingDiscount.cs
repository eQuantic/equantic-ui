namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A class whose constructor works on what it is given, on <see cref="CrossingKeptPage"/>.</summary>
public sealed class CrossingDiscount(double percent)
{
    public double Percent { get; } = percent / 100;

    public string Said() => $"{Percent}";
}
