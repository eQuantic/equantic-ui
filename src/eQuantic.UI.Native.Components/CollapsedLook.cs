using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// A box's <see cref="BoxStyle.Collapsed"/> look at one fraction of its header's collapse (#1558): the style the box paints
/// with when each member the diff names has travelled <c>fraction</c> of the way from its RESTING value to the diff's.
/// The web writes the same blend as declarations that interpolate on <c>--eq-collapse</c> (<c>CollapsedLook</c> in the web
/// realizer), and the two agree member by member.
/// <list type="bullet">
/// <item>a number is <c>from + (to - from) * fraction</c>; a transform is its seven components, each one, which is the
/// function list the web lowers (translate, rotate, scale) as CSS blends it;</item>
/// <item>a colour blends in sRGB, premultiplied by its alpha, as <c>color-mix(in srgb)</c> does: white at half toward nothing is
/// white at half alpha, not the grey a straight blend from transparent black makes;</item>
/// <item>a shadow list is paired by kind (outer, inner) and then by position and padded with transparent shadows of no
/// size, as CSS pads two it interpolates;</item>
/// <item>what the box does not state blends from what the web calls <c>currentcolor</c> and <c>transparent</c>: a foreground
/// from the one the box inherits, a border from the foreground the box is drawn in, a fill from nothing.</item>
/// </list>
/// It starts at the RESTING value, never the scrolled one: the web's lowering cannot know whether the scrolled rule
/// applies, and Photon does the same so the two agree. A member a state the box is in sets is that state's and is left
/// alone, and the elevation and the shadows, which are one declaration, leave together.
/// </summary>
internal readonly struct CollapsedLook
{
    private readonly BoxStyle _resting;
    private readonly StyleDiff _collapsed;
    private readonly float _fraction;
    private readonly StyleDiff? _populated;
    private readonly StyleDiff? _hover;
    private readonly StyleDiff? _focus;
    private readonly StyleDiff? _pressed;
    private readonly ColorToken _inherited;
    private readonly IAppTheme _theme;
    private readonly ThemeMode _mode;
    private readonly ContrastLevel _contrast;

    /// <param name="resting">The box's own style, whose values the blend starts from.</param>
    /// <param name="collapsed">The look the box blends into.</param>
    /// <param name="fraction">How far its nearest collapsing header has collapsed, 0 to 1.</param>
    /// <param name="populated">The box's populated diff while it is in force, else null.</param>
    /// <param name="hover">The box's hover diff while it is in force, else null.</param>
    /// <param name="focus">The box's focus diff while it is in force, else null.</param>
    /// <param name="pressed">The box's press diff while it is in force, else null.</param>
    /// <param name="inherited">The foreground the box inherits: what it is drawn in when it states none.</param>
    /// <param name="theme">The theme whose elevations the box's shadow reads.</param>
    /// <param name="mode">The mode its colours resolve in.</param>
    /// <param name="contrast">The contrast its colours resolve at.</param>
    internal CollapsedLook(in BoxStyle resting, StyleDiff collapsed, float fraction, StyleDiff? populated, StyleDiff? hover,
        StyleDiff? focus, StyleDiff? pressed, ColorToken inherited, IAppTheme theme, ThemeMode mode, ContrastLevel contrast)
    {
        // A collapsed look's border keeps the box's widths, lines, alignment and overlay, refused otherwise (#712).
        resting.RequireCollapsedBorder();
        _resting = resting;
        _collapsed = collapsed;
        _fraction = fraction;
        _populated = populated;
        _hover = hover;
        _focus = focus;
        _pressed = pressed;
        _inherited = inherited;
        _theme = theme;
        _mode = mode;
        _contrast = contrast;
    }

    /// <summary>
    /// The channels of a box's <see cref="BoxStyle.Transition"/> that a collapsed look follows the scroll through: each
    /// member it names is left out, or every frame's value would glide behind the finger. The colours are one channel,
    /// and the box's chrome leaves out the fill and the border by member, so a collapse that names only one of them keeps
    /// the other's glide. The trade-off, the web's as well: a hover on a member the collapse names snaps.
    /// </summary>
    internal static StyleChannels Follows(StyleDiff collapsed)
    {
        var channels = StyleChannels.None;
        if (collapsed.Opacity is not null) channels |= StyleChannels.Opacity;
        if (collapsed.Transform is not null) channels |= StyleChannels.Transform;
        if (collapsed.Elevation is not null || collapsed.Shadows is not null) channels |= StyleChannels.Shadow;
        if (collapsed.BackdropBlur is not null) channels |= StyleChannels.Filters;
        return channels;
    }

    /// <summary>The style the box paints with: <paramref name="style"/>, the box's own under its header's scrolled look,
    /// with each member the collapse names blended in.</summary>
    internal BoxStyle Over(in BoxStyle style)
    {
        var result = style;
        if (_collapsed.Background is SolidBrush background && !Taken(s => s.Background is not null))
            result = result with { Background = Collapse(background.Color, _resting.Background) };
        if (_collapsed.Foreground is { } foreground && !Taken(s => s.Foreground is not null))
            result = result with { Foreground = Mix(foreground, _resting.Foreground ?? _inherited) };
        if (_collapsed.Border is { } border && !Taken(s => s.Border is not null))
            result = result with { Border = Blend(_resting.Border, border) };
        if ((_collapsed.Elevation is not null || _collapsed.Shadows is not null)
            && !Taken(s => s.Elevation is not null || s.Shadows is not null))
            result = Shadows(result);
        if (_collapsed.Opacity is { } opacity && !Taken(s => s.Opacity is not null))
            result = result with { Opacity = Blend(_resting.Opacity is { } alpha && alpha < 1f ? alpha : 1f, opacity) };
        if (_collapsed.BackdropBlur is { } blur && !Taken(s => s.BackdropBlur is not null))
            result = result with { BackdropBlur = Blend(_resting.BackdropBlur > 0 ? _resting.BackdropBlur : 0f, blur) };
        if (_collapsed.Transform is { } transform && !Taken(s => s.Transform is not null))
            result = result with { Transform = Blend(_resting.Transform ?? new Transform2D(ScaleX: 1, ScaleY: 1), transform) };
        if (_collapsed.CornerRadius is not null && !Taken(s => s.CornerRadius is not null))
        {
            var corners = new StateCorners(_resting);
            result = result with { CornerRadius = Blend(corners.Resting, corners.Of(_collapsed)!.Value) };
        }
        return result;
    }

    /// <summary>The border on its way to <paramref name="to"/>, side by side, the colours alone: the widths, the lines,
    /// the alignment and the overlay are the box's, which a collapsed look's border keeps.</summary>
    private Border Blend(in Border from, in Border to)
    {
        var blended = new Border(Blend(from.Start, to.Start), Blend(from.Top, to.Top), Blend(from.End, to.End),
            Blend(from.Bottom, to.Bottom));
        return blended with { Align = to.Align, Overlay = to.Overlay };
    }

    private BorderSide Blend(BorderSide from, BorderSide to) =>
        to.IsNone ? to : to with { Color = Mix(to.Color, from.Color) };

    private bool Taken(Func<StyleDiff, bool> sets) =>
        _populated is { } populated && sets(populated) || _hover is { } hover && sets(hover)
        || _focus is { } focus && sets(focus) || _pressed is { } pressed && sets(pressed);

    private float Blend(float from, float to) => from == to ? to : from + (to - from) * _fraction;

    private CornerRadii Blend(CornerRadii from, CornerRadii to) => new(
        Blend(from.TopLeft, to.TopLeft),
        Blend(from.TopRight, to.TopRight),
        Blend(from.BottomRight, to.BottomRight),
        Blend(from.BottomLeft, to.BottomLeft));

    private Transform2D Blend(in Transform2D from, in Transform2D to) => new(
        Blend(from.TranslateX, to.TranslateX),
        Blend(from.TranslateY, to.TranslateY),
        Blend(from.RotationDegrees, to.RotationDegrees),
        Blend(from.ScaleX, to.ScaleX),
        Blend(from.ScaleY, to.ScaleY),
        Blend(from.TranslateFractionX, to.TranslateFractionX),
        Blend(from.TranslateFractionY, to.TranslateFractionY));

    /// <summary>
    /// The fill on its way to <paramref name="to"/>: the resting fill's bottom colour blended where it is, under the
    /// gradients and artwork it rests with, which stay, as the web writes the blend (#2528). A resting fill with no colour
    /// of its own blends from nothing, under its bottom layer and clipped as that layer is, as CSS clips
    /// <c>background-color</c>.
    /// </summary>
    private Brush Collapse(ColorToken to, Brush? resting) => resting switch
    {
        null => Mix(to, null),
        SolidBrush solid => Blended(to, solid),
        LayeredBrush { Layers: var layers } when layers[0] is SolidBrush bottom =>
            Brush.Layered([Blended(to, bottom), .. layers.Skip(1)]),
        LayeredBrush { Layers: var layers } => Brush.Layered([Under(to, layers[0].ClipTo), .. layers]),
        _ => Brush.Layered(Under(to, resting.ClipTo), resting),
    };

    /// <summary>A resting colour on its way to <paramref name="to"/>, placed and clipped as it was.</summary>
    private SolidBrush Blended(ColorToken to, SolidBrush from) =>
        new(Mix(to, from.Color)) { Area = from.Area, ClipTo = from.ClipTo };

    private SolidBrush Under(ColorToken to, BoxArea clip) => new(Mix(to, null)) { ClipTo = clip };

    /// <summary>A colour on its way from <paramref name="from"/> (transparent where there is none) to
    /// <paramref name="to"/>, resolved in the frame's mode and wrapped back into a token that resolves the same in both.</summary>
    private ColorToken Mix(ColorToken to, ColorToken? from) =>
        new(Mix(to.Resolve(_mode, _contrast), from?.Resolve(_mode, _contrast) ?? Color.Transparent));

    /// <summary>sRGB, premultiplied: each colour weighs by its own alpha and the mix is divided by the mixed alpha.</summary>
    private Color Mix(Color to, Color from)
    {
        if (to == from) return to;
        var fromAlpha = from.A / 255f;
        var toAlpha = to.A / 255f;
        var alpha = Blend(fromAlpha, toAlpha);
        if (alpha <= 0f) return Color.Transparent;
        return new Color(
            Channel(from.R * fromAlpha, to.R * toAlpha, alpha),
            Channel(from.G * fromAlpha, to.G * toAlpha, alpha),
            Channel(from.B * fromAlpha, to.B * toAlpha, alpha),
            (byte)Math.Clamp(MathF.Round(alpha * 255f), 0f, 255f));
    }

    private byte Channel(float from, float to, float alpha) =>
        (byte)Math.Clamp(MathF.Round(Blend(from, to) / alpha), 0f, 255f);

    // ---- the shadows ----------------------------------------------------------------------------

    /// <summary>
    /// The box's shadow on its way from its own list to the collapsed one, paired by kind and then by position, the shorter
    /// padded with transparent shadows of no size. The collapsed list is what the diff makes of the box's own, as a state's
    /// is: the diff's elevation over the box's, its shadows REPLACING the box's own. The result is written as the box's own
    /// list, with no elevation. A box with no shadow on either side is left as it is: nothing to blend.
    /// </summary>
    private BoxStyle Shadows(in BoxStyle style)
    {
        var elevation = _collapsed.Elevation ?? _resting.Elevation;
        var resting = BoxShadows.Of(_theme, _resting.Elevation, _resting.Shadows, _mode, _contrast).Layers();
        var collapsed = BoxShadows.Of(_theme, elevation, _collapsed.Shadows ?? _resting.Shadows, _mode, _contrast).Layers();
        if (resting.Count == 0 && collapsed.Count == 0) return style;

        var shadows = new List<ShadowSpec>(Math.Max(resting.Count, collapsed.Count));
        foreach (var inner in (ReadOnlySpan<bool>)[false, true])
        {
            var from = resting.Where(layer => layer.Inner == inner).ToList();
            var to = collapsed.Where(layer => layer.Inner == inner).ToList();
            for (var index = 0; index < Math.Max(from.Count, to.Count); index++)
            {
                var target = index < to.Count ? to[index] : Nothing(from[index]);
                var start = index < from.Count ? from[index] : Nothing(target);
                shadows.Add(new ShadowSpec(Blend(start.OffsetX, target.OffsetX), Blend(start.OffsetY, target.OffsetY),
                    Blend(start.Blur, target.Blur), Blend(start.Spread, target.Spread),
                    new ColorToken(Mix(target.Color, start.Color))) { Inner = inner });
            }
        }
        return style with { Elevation = 0, Shadows = shadows };
    }

    /// <summary>A layer of no size and no colour, of the same kind as <paramref name="like"/>: what CSS pads a shorter list
    /// with.</summary>
    private static ShadowLayer Nothing(ShadowLayer like) => new(like.Inner, 0, 0, 0, 0, Color.Transparent);
}
