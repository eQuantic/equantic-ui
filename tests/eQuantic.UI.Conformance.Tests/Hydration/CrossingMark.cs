namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A record whose kind a derived one computes, on <see cref="CrossingOverridesPage"/>.</summary>
public record CrossingMark(string Name)
{
    public virtual string Kind { get; init; } = "shape";
}
