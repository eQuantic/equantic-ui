namespace eQuantic.UI.Web;

/// <summary>What a box whose border states a cutout learns from the <see cref="Primitives.BorderCutout"/>s under it
/// (#3011): whether it claimed one, and how far the last one's gap reaches past it. The TypeScript twin is
/// <c>CutoutClaim</c> in lowering/registry.ts.</summary>
internal sealed class CutoutClaim
{
    public bool Claimed { get; set; }

    public float Padding { get; set; }
}
