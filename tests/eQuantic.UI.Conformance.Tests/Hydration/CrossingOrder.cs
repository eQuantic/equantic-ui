namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A class whose total follows what the page writes into it, on <see cref="CrossingKeptPage"/>.</summary>
public sealed class CrossingOrder
{
    public int Quantity { get; set; } = 1;

    public decimal Price { get; set; }

    public decimal Total => Quantity * Price;
}
