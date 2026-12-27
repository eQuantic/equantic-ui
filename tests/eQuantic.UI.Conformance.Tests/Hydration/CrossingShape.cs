namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A record whose property a derived one overrides, so a value of that one holds two and the wire carries one, on
/// <see cref="CrossingPrivateStatePage"/>.</summary>
public abstract record CrossingShape
{
    public virtual string Kind { get; init; } = "shape";
}
