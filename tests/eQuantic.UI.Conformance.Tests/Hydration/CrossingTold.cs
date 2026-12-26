namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A class .NET's own code asks the text and the equality of, by methods that take an <c>object</c>.</summary>
public sealed class CrossingTold
{
    public string Owner { get; set; } = "";

    public override string ToString() => "cart " + Owner;

    public override bool Equals(object? other) => other is CrossingTold told && told.Owner == Owner;

    public override int GetHashCode() => Owner.Length;
}
