namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A computed member that reads what is outside its object, on <see cref="CrossingGivenPage"/>.</summary>
public sealed class CrossingLine
{
    public int Quantity { get; set; }

    public int Total => Quantity * CrossingRates.Current;
}
