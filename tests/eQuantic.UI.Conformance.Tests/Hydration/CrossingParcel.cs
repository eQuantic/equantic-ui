namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A class whose code only an override calls.</summary>
public sealed class CrossingParcel
{
    public int Weight { get; set; }

    public string Told() => $"{Weight - 1}";
}
