namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A record with no constructor of its own, over a property its base keeps a value of.</summary>
public sealed record CrossingSquare : CrossingShape
{
    public override string Kind { get; init; } = "square";
}
