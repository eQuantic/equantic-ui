using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>One layer of a box's shadow as Photon paints it (#2482), its colour resolved (<see cref="BoxShadows"/>).</summary>
internal readonly record struct ShadowLayer(bool Inner, float OffsetX, float OffsetY, float Blur, float Spread, Color Color)
{
    /// <summary>Paints the layer: an outer one around <paramref name="box"/>, an inner one inside it.
    /// <paramref name="covered"/> is the alpha of what the box paints over its own edge (<see cref="Sdf.OuterCut"/>).</summary>
    internal void Paint(DisplayListBuilder builder, in RRect box, float covered = 0) =>
        builder.ShadowRRect(box, OffsetX, OffsetY, Blur, Spread, Color, Inner, covered);
}
