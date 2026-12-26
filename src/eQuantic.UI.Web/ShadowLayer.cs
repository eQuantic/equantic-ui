using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// One layer of a box's <c>box-shadow</c> list, its colour already CSS (#2482). A box's list is, the first on top, its own
/// <see cref="BoxStyle.Shadows"/> and then the shadows of its elevation; the web writes the outer layers before the inner
/// ones, which changes no pixel (an inner layer is inside the box over its fill, an outer one outside it under it) and lets
/// CSS glide a change of the list layer by layer. The TypeScript twin is <c>layersOf</c>.
/// </summary>
internal readonly record struct ShadowLayer(
    bool Inner, float OffsetX, float OffsetY, float Blur, float Spread, string Color, bool Mirrors = false)
{
    /// <summary>The layers of a box's list, the outer ones first and each kind in the list's order, a shadow with nothing
    /// to draw left out.</summary>
    internal static List<ShadowLayer> Of(IAppTheme theme, int elevation, IReadOnlyList<ShadowSpec>? shadows)
    {
        var outer = new List<ShadowLayer>();
        var inner = new List<ShadowLayer>();
        Add(shadows, outer, inner);
        if (elevation > 0) Add(theme.Elevation(elevation), outer, inner);
        outer.AddRange(inner);
        return outer;
    }

    /// <summary>A layer of no size and no colour, of the same kind as <paramref name="like"/>: what CSS pads a shorter list with.</summary>
    internal static ShadowLayer Nothing(ShadowLayer like) => Blank(like.Inner);

    /// <summary>A layer of no size and no colour, outer or inner.</summary>
    internal static ShadowLayer Blank(bool inner) => new(inner, 0, 0, 0, 0, "transparent");

    /// <summary>The layer as CSS writes it: <c>x y blur spread colour</c>, after <c>inset</c> for an inner one, an offset
    /// that <see cref="Mirrors"/> (a border's start or end side, #712) read toward the end under either direction.</summary>
    internal string Css() =>
        $"{(Inner ? "inset " : "")}{(Mirrors && OffsetX != 0 ? TokenCss.TowardEnd(TokenCss.Px(OffsetX)) : TokenCss.Px(OffsetX))} "
        + $"{TokenCss.Px(OffsetY)} {TokenCss.Px(Blur)} {TokenCss.Px(Spread)} {Color}";

    private static void Add(IReadOnlyList<ShadowSpec>? shadows, List<ShadowLayer> outer, List<ShadowLayer> inner)
    {
        if (shadows is null) return;
        for (var i = 0; i < shadows.Count; i++)
        {
            var spec = shadows[i];
            if (spec.IsNone) continue;
            (spec.Inner ? inner : outer).Add(new ShadowLayer(spec.Inner, spec.OffsetX, spec.OffsetY, spec.Blur,
                spec.Spread, TokenCss.Value(spec.Color)));
        }
    }
}
