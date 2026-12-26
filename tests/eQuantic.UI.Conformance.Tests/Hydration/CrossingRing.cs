namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>Computes its kind, so its base's keeps what its initializer says, on <see cref="CrossingOverridesPage"/>.</summary>
public sealed record CrossingRing(string Name) : CrossingMark(Name)
{
    public override string Kind => "circle";
}
