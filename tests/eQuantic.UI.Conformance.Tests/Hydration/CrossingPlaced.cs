using System.Collections.Generic;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A record that holds a tuple and a pair, each with something the wire writes as text (#3110).</summary>
public sealed record CrossingPlaced((long Row, string Shelf) Spot, KeyValuePair<string, decimal> Cost)
{
    public string Told() => $"{Spot.Row + 1} {Spot.Shelf} {Cost.Key} {Cost.Value * 2}";
}
