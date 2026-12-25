using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// One layer of a box's shadow as Photon paints it (#2482), its colour resolved. A box's list is, the first on top, its own
/// <see cref="BoxStyle.Shadows"/> and then the shadows of its elevation, as the web's <c>box-shadow</c> writes it; each kind
/// is painted from its last to its first, the outer ones under the fill and the inner ones over it.
/// </summary>
internal readonly record struct ShadowLayer(bool Inner, float OffsetX, float OffsetY, float Blur, float Spread, Color Color)
{
    /// <summary>A box's list, the first on top, a shadow with nothing to draw left out; empty, without an allocation, for a
    /// box with none.</summary>
    internal static IReadOnlyList<ShadowLayer> Of(IAppTheme theme, int elevation, IReadOnlyList<ShadowSpec>? shadows,
        ThemeMode mode, ContrastLevel contrast)
    {
        if (elevation <= 0 && shadows is not { Count: > 0 }) return [];
        var layers = new List<ShadowLayer>();
        Add(layers, shadows, mode, contrast);
        if (elevation > 0) Add(layers, theme.Elevation(elevation), mode, contrast);
        return layers;
    }

    /// <summary>The layers of one kind of <paramref name="layers"/>, painted from the last to the first, so the first is on
    /// top: outer ones around <paramref name="box"/>, inner ones inside it, which is then the padding box.</summary>
    internal static void Paint(DisplayListBuilder builder, in RRect box, IReadOnlyList<ShadowLayer> layers, bool inner)
    {
        for (var i = layers.Count - 1; i >= 0; i--)
        {
            var layer = layers[i];
            if (layer.Inner != inner) continue;
            builder.ShadowRRect(box, layer.OffsetX, layer.OffsetY, layer.Blur, layer.Spread, layer.Color, inner);
        }
    }

    private static void Add(List<ShadowLayer> layers, IReadOnlyList<ShadowSpec>? shadows, ThemeMode mode,
        ContrastLevel contrast)
    {
        if (shadows is null) return;
        for (var i = 0; i < shadows.Count; i++)
        {
            var spec = shadows[i];
            if (spec.IsNone) continue;
            layers.Add(new ShadowLayer(spec.Inner, spec.OffsetX, spec.OffsetY, spec.Blur, spec.Spread,
                spec.Color.Resolve(mode, contrast)));
        }
    }
}
