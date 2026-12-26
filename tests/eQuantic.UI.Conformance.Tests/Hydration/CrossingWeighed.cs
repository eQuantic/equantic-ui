namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A class .NET's own code asks the equality of, by the method that takes two objects.</summary>
public sealed class CrossingWeighed
{
    public int Weight { get; set; }

    public override bool Equals(object? other) => other is CrossingWeighed weighed && weighed.Weight == Weight;

    public override int GetHashCode() => Weight;
}
