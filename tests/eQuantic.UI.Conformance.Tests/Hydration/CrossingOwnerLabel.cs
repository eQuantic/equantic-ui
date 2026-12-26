namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>An object made over another.</summary>
public sealed class CrossingOwnerLabel(CrossingOwned owned)
{
    public string Said() => "of " + owned.Owner;
}
