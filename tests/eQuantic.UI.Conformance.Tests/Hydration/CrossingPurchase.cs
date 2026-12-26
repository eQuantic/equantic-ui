namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A class whose code only an implementation of an interface calls.</summary>
public sealed class CrossingPurchase
{
    public int Total { get; set; }

    public string Discount() => $"{Total - 1}";
}
