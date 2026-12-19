using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// One layer of a box's <c>box-shadow</c> list, its colour already CSS, in the order the box writes them: the
/// elevation's, the custom shadow, the custom list, then the inset highlight. The inset layer is the highlight's alone,
/// which has no spread. The TypeScript twin is <c>layersOf</c>.
/// </summary>
internal readonly record struct ShadowLayer(bool Inset, float OffsetY, float Blur, float Spread, string Color)
{
    /// <summary>The layers a box's shadow properties make, a shadow with nothing to draw left out as <c>ShadowList</c> leaves it.</summary>
    internal static List<ShadowLayer> Of(IAppTheme theme, int elevation, ShadowSpec? shadow,
        IReadOnlyList<ShadowSpec>? shadows, ColorToken? inset)
    {
        var layers = new List<ShadowLayer>();
        if (elevation > 0 && theme.Elevation(elevation) is { IsNone: false } depth) layers.Add(From(depth));
        if (shadow is { IsNone: false } one) layers.Add(From(one));
        if (shadows is not null)
            foreach (var entry in shadows)
                if (!entry.IsNone) layers.Add(From(entry));
        if (inset is { } highlight) layers.Add(new ShadowLayer(true, 1, 0, 0, TokenCss.Value(highlight)));
        return layers;
    }

    /// <summary>A layer of no size and no colour, of the same kind as <paramref name="like"/>: what CSS pads a shorter list with.</summary>
    internal static ShadowLayer Nothing(ShadowLayer like) => new(like.Inset, 0, 0, 0, "transparent");

    private static ShadowLayer From(ShadowSpec spec) =>
        new(false, spec.OffsetY, spec.Blur, spec.Spread, TokenCss.Value(spec.Color));
}
