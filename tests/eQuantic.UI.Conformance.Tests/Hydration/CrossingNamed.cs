namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A class whose name a derived type overrides, on <see cref="CrossingOverridesPage"/>.</summary>
public class CrossingNamed
{
    public virtual string Name { get; set; } = "p";
}
