namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>An object made over one held as its base.</summary>
public sealed class CrossingAssetLabel(CrossingAsset asset)
{
    public string Said() => "at " + asset.Place;
}
