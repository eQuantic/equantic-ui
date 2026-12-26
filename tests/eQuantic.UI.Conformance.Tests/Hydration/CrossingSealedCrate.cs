namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A crate with a number of its own past what a JavaScript number holds, which the crate it is held as has not got.</summary>
public sealed class CrossingSealedCrate : CrossingCrate
{
    public long Seal { get; set; }

    public override string Told() => $"{Owner} {Seal + 1}";
}
