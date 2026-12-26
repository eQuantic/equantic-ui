namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>What a page holds one of a class below this as.</summary>
public class CrossingCrate
{
    public string Owner { get; set; } = "";

    public virtual string Told() => Owner;
}
