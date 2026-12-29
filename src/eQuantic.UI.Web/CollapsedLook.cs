using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// A box's <see cref="BoxStyle.Collapsed"/> look as the declarations that draw it (#1558).
/// <para>
/// The look a box blends into as the header around it collapses, written so the BROWSER blends it: each member the diff
/// names is a declaration of the box's own that interpolates, from the box's RESTING value, on the one number the
/// collapsing header publishes, <c>--eq-collapse</c> (0 to 1, written by the runtime's per-frame pass beside the one that
/// marks a header scrolled). Nothing is built again and nothing is scrubbed: these are ordinary rules, so a control's
/// hover, focus and press on the same member still win by their weight.
/// </para>
/// <list type="bullet">
/// <item>a number or a length is <c>calc(from + (to - from) * var(--eq-collapse, 0))</c>;</item>
/// <item>a colour is <c>color-mix(in srgb, to &lt;fraction&gt;%, from)</c>, which blends premultiplied, as Photon does;</item>
/// <item>a transform is its components, translate then rotate then scale, as the web already lowers them;</item>
/// <item>a shadow list is paired by kind (outer, inner) and position and padded with transparent shadows of no size, as
/// CSS pads two it interpolates, the focus ring's slot leading both.</item>
/// </list>
/// <para>
/// It starts at the RESTING value and not at the header's scrolled one, because the lowering cannot know whether the
/// scrolled rule applies: Photon does the same, so the two agree. A member the diff does not name is not written, and a
/// member a SIMULATED state sets is the state's: the state is already written into the resting declarations, and a real
/// one beats the collapse member by member.
/// </para>
/// <para>
/// The TypeScript twin is <c>collapsedDeclarations</c> and writes the same strings, because the class a declaration
/// hashes to is how hydration recognises the server's markup.
/// </para>
/// </summary>
internal sealed class CollapsedLook
{
    /// <summary>The header's published fraction; 0 where no collapsing header publishes one, which is the resting look.</summary>
    private const string Fraction = "var(--eq-collapse, 0)";

    private readonly BoxStyle _resting;
    private readonly StyleDiff _collapsed;
    private readonly IReadOnlyList<StyleDiff> _shown;
    private readonly IAppTheme _theme;
    private readonly IAppTheme _section;

    /// <param name="resting">The box's own style, whose values the blend starts from.</param>
    /// <param name="collapsed">The look the box blends into.</param>
    /// <param name="shown">The diffs of the states a picture shows (a simulated hover, focus, press): a member one of
    /// them sets is left to it, and the box's elevation and shadows, one declaration, leave together.</param>
    /// <param name="theme">The theme whose elevations the box's shadow reads.</param>
    /// <param name="section">The theme of the section the box stands in, whose ink a drawing tile of the fill is drawn
    /// in (#2310).</param>
    internal CollapsedLook(in BoxStyle resting, StyleDiff collapsed, IReadOnlyList<StyleDiff> shown, IAppTheme theme,
        IAppTheme section)
    {
        _resting = resting;
        _collapsed = collapsed;
        _shown = shown;
        _theme = theme;
        _section = section;
    }

    /// <summary>The CSS properties the look writes, which the box's own transition leaves out so each frame's value
    /// follows the scroll instead of gliding behind it. Every member the diff names, shown states or not.</summary>
    internal IReadOnlySet<string> Properties
    {
        get
        {
            var properties = new HashSet<string>(StringComparer.Ordinal);
            if (_collapsed.Background is not null) properties.Add("background-color");
            if (_collapsed.Foreground is not null) properties.Add("color");
            if (_collapsed.Border is not null)
            {
                properties.Add("border-color");
                properties.Add("outline-color");
            }
            if (_collapsed.Elevation is not null || _collapsed.Shadows is not null) properties.Add("box-shadow");
            if (_collapsed.Opacity is not null) properties.Add("opacity");
            if (_collapsed.BackdropBlur is not null) properties.Add("backdrop-filter");
            if (_collapsed.Transform is not null) properties.Add("transform");
            if (_collapsed.CornerRadius is not null) properties.Add("border-radius");
            return properties;
        }
    }

    /// <summary>
    /// <paramref name="color"/>, the colour a look of this kind wrote, starting from <paramref name="ink"/> where it started
    /// from the one the box inherits. A section's own root says its ink at rest (#2310), and there <c>currentcolor</c> is
    /// the colour from outside the section, at every fraction of the header (TS twin: <c>collapsedFrom</c>).
    /// </summary>
    internal static string From(string color, string ink) =>
        color.EndsWith(Inherited, StringComparison.Ordinal) ? $"{color[..^Inherited.Length]}, {ink})" : color;

    /// <summary>How a blend that starts from the inherited colour ends.</summary>
    private const string Inherited = ", currentcolor)";

    /// <summary>The declarations, in the order a state's diff writes its own (<c>DiffDeclarations</c>).</summary>
    internal IEnumerable<(string Property, string Value)> Declarations()
    {
        // A collapsed look's fill is one colour, blended where the resting fill's own colour is, under whatever it lays
        // over that colour.
        if (_collapsed.Background is SolidBrush background && !Shown(s => s.Background is not null))
        {
            var to = TokenCss.Value(background.Color);
            yield return new BackgroundLayers(_resting.Background, _section, bordered: false)
                .Blending(from => Mix(to, from));
        }
        // No foreground of its own is the one the box inherits, which only `currentcolor` can name.
        if (_collapsed.Foreground is { } foreground && !Shown(s => s.Foreground is not null))
            yield return ("color", Mix(TokenCss.Value(foreground),
                _resting.Foreground is { } ink ? TokenCss.Value(ink) : "currentcolor"));
        // Only the colours of a border blend: its widths and lines are the box's own, or the box is refused (#712).
        // A cut-out box draws none of CSS's: its pieces read the colours from its custom properties (#3011).
        if (_collapsed.Border is { } border && !Shown(s => s.Border is not null))
            foreach (var declaration in _resting.StatesCutout
                         ? new CssCutout(_resting.Border).Blending(border, Mix)
                         : new CssBorder(_resting.Border).Blending(border, Mix))
                yield return declaration;
        if ((_collapsed.Elevation is not null || _collapsed.Shadows is not null)
            && !Shown(s => s.Elevation is not null || s.Shadows is not null)
            && ShadowBlend() is { } shadows)
            yield return ("box-shadow", shadows);
        if (_collapsed.Opacity is { } opacity && !Shown(s => s.Opacity is not null))
            yield return ("opacity", Blend(_resting.Opacity is { } alpha && alpha < 1f ? alpha : 1f, opacity, "", TokenCss.Number));
        if (_collapsed.BackdropBlur is { } blur && !Shown(s => s.BackdropBlur is not null))
        {
            var resting = _resting.BackdropBlur > 0 ? _resting.BackdropBlur : 0f;
            var filter = resting == blur
                ? resting > 0 ? $"blur({TokenCss.Px(resting)})" : "none"
                : $"blur({Blend(resting, blur, "px", TokenCss.Px)})";
            yield return ("backdrop-filter", filter);
            yield return ("-webkit-backdrop-filter", filter);
        }
        if (_collapsed.Transform is { } transform && !Shown(s => s.Transform is not null))
            yield return ("transform", TransformBlend(_resting.Transform ?? Transform2D.Scale(1), transform));
        if (_collapsed.CornerRadius is not null && !Shown(s => s.CornerRadius is not null))
        {
            var corners = new StateCorners(_resting);
            var (from, to) = (corners.Resting, corners.Of(_collapsed)!.Value);
            yield return ("border-radius", CornerBlend(from, to));
            if (_resting.StatesCutout)
                foreach (var declaration in CssCutout.Corners(from, to,
                             (start, end) => Blend(start, end, "px", TokenCss.Px)))
                    yield return declaration;
        }
    }

    /// <summary>Each corner on its way from the box's own to the collapsed one, one value where the four travel alike, in
    /// CSS's order (#2569).</summary>
    private static string CornerBlend(CornerRadii from, CornerRadii to)
    {
        var topLeft = Blend(from.TopLeft, to.TopLeft, "px", TokenCss.Px);
        var topRight = Blend(from.TopRight, to.TopRight, "px", TokenCss.Px);
        var bottomRight = Blend(from.BottomRight, to.BottomRight, "px", TokenCss.Px);
        var bottomLeft = Blend(from.BottomLeft, to.BottomLeft, "px", TokenCss.Px);
        return topLeft == topRight && topRight == bottomRight && bottomRight == bottomLeft
            ? topLeft
            : $"{topLeft} {topRight} {bottomRight} {bottomLeft}";
    }

    private bool Shown(Func<StyleDiff, bool> sets) => _shown.Any(sets);

    /// <summary><c>from + (to - from) * fraction</c>: one calc, or the value itself where the two agree and nothing moves.</summary>
    private static string Blend(float from, float to, string unit, Func<float, string> constant) =>
        from == to ? constant(to) : $"calc({Term(from, to, unit)})";

    /// <summary>The terms of a blend, to sit inside a calc: the resting value and the way it travels.</summary>
    private static string Term(float from, float to, string unit) =>
        $"{TokenCss.Number(from)}{unit} + {TokenCss.Number(to - from)}{unit} * {Fraction}";

    /// <summary>A colour on its way from <paramref name="from"/> to <paramref name="to"/>: sRGB, premultiplied, the
    /// fraction of the header as the percentage.</summary>
    private static string Mix(string to, string from) =>
        to == from ? to : $"color-mix(in srgb, {to} calc({Fraction} * 100%), {from})";

    /// <summary>
    /// The transform from the box's own to the collapsed one, component by component, in the one order the web lowers
    /// them (translate, rotate, scale): a component neither side has is left out, and a transform the two share is
    /// written as the resting one is. An identity one is <c>none</c>, which is how a state undoes the base's transform.
    /// </summary>
    private static string TransformBlend(Transform2D from, Transform2D to)
    {
        if (from == to) return TokenCss.Transform(to) ?? "none";

        var parts = new List<string>(3);
        if (!(from.TranslateX == 0 && from.TranslateY == 0 && from.TranslateFractionX == 0 && from.TranslateFractionY == 0
              && to.TranslateX == 0 && to.TranslateY == 0 && to.TranslateFractionX == 0 && to.TranslateFractionY == 0))
            parts.Add($"translate({Axis(from.TranslateX, to.TranslateX, from.TranslateFractionX, to.TranslateFractionX)}, "
                + $"{Axis(from.TranslateY, to.TranslateY, from.TranslateFractionY, to.TranslateFractionY)})");
        if (from.RotationDegrees != 0 || to.RotationDegrees != 0)
            parts.Add($"rotate({Blend(from.RotationDegrees, to.RotationDegrees, "deg", v => $"{TokenCss.Number(v)}deg")})");
        if (from.ScaleX != 1 || from.ScaleY != 1 || to.ScaleX != 1 || to.ScaleY != 1)
            parts.Add($"scale({Blend(from.ScaleX, to.ScaleX, "", TokenCss.Number)}, {Blend(from.ScaleY, to.ScaleY, "", TokenCss.Number)})");
        return parts.Count > 0 ? string.Join(" ", parts) : "none";
    }

    /// <summary>
    /// One axis of a translation: units, a percentage of the box's own size (CSS reads a translate percentage against
    /// the element itself, which is what a fraction means), or their sum; each part travelling when its two ends differ.
    /// </summary>
    private static string Axis(float fromUnits, float toUnits, float fromFraction, float toFraction)
    {
        if (fromFraction == 0 && toFraction == 0) return Blend(fromUnits, toUnits, "px", TokenCss.Px);
        var fromPercent = fromFraction * 100;
        var toPercent = toFraction * 100;
        static string Percent(float value) => $"{TokenCss.Number(value)}%";
        if (fromUnits == 0 && toUnits == 0) return Blend(fromPercent, toPercent, "%", Percent);
        if (fromUnits == toUnits && fromPercent == toPercent) return $"calc({Percent(toPercent)} + {TokenCss.Px(toUnits)})";
        var units = fromUnits == toUnits ? TokenCss.Px(toUnits) : Term(fromUnits, toUnits, "px");
        var fraction = fromPercent == toPercent ? Percent(toPercent) : Term(fromPercent, toPercent, "%");
        return $"calc({units} + {fraction})";
    }

    /// <summary>
    /// The box's shadow list on its way to the collapsed one, paired by kind and then by position and padded as CSS pads two
    /// lists it interpolates: the shorter gets transparent shadows of no size, the outer layers written before the inner
    /// ones (#2482). The collapsed list is what the diff makes of the box's own, as a state's is (<c>StateShadowList</c>).
    /// Null where neither list has a shadow: the ring's slot alone is not a look to blend.
    /// </summary>
    private string? ShadowBlend()
    {
        var elevation = _collapsed.Elevation ?? _resting.Elevation;
        var resting = ShadowLayer.Of(_theme, _resting.Elevation, _resting.Shadows);
        var collapsed = ShadowLayer.Of(_theme, elevation, _collapsed.Shadows ?? _resting.Shadows);
        if (resting.Count == 0 && collapsed.Count == 0) return null;

        var slots = ShadowSlots.Of(_theme, _resting);
        var parts = new List<string> { slots.HasInner ? TokenCss.WideRingSlot : TokenCss.RingSlot };
        foreach (var inner in (ReadOnlySpan<bool>)[false, true])
        {
            // The border's slot leads the inner layers, as in every list of the box.
            if (inner && slots.BorderSlot) parts.Add(TokenCss.BorderSlot);
            var from = resting.Where(layer => layer.Inner == inner).ToList();
            var to = collapsed.Where(layer => layer.Inner == inner).ToList();
            // The outer layers of a box with an inner one are as many as the most of its lists, so the blend lines up
            // with the list a state writes over it.
            var count = Math.Max(from.Count, to.Count);
            if (!inner && slots.HasInner) count = slots.Outer;
            for (var index = 0; index < count; index++)
            {
                var target = index < to.Count ? to[index]
                    : index < from.Count ? ShadowLayer.Nothing(from[index]) : ShadowLayer.Blank(inner);
                var start = index < from.Count ? from[index] : ShadowLayer.Nothing(target);
                parts.Add(string.Join(" ",
                    (inner ? "inset " : "") + Blend(start.OffsetX, target.OffsetX, "px", TokenCss.Px),
                    Blend(start.OffsetY, target.OffsetY, "px", TokenCss.Px),
                    Blend(start.Blur, target.Blur, "px", TokenCss.Px),
                    Blend(start.Spread, target.Spread, "px", TokenCss.Px),
                    Mix(target.Color, start.Color)));
            }
        }
        return string.Join(", ", parts);
    }
}
