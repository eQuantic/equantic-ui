using System.Globalization;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// What a <see cref="TypeStyle"/> is written as in CSS, in ONE description that the server's role classes
/// (<see cref="TokenCss.FontSize"/>, <see cref="TokenCss.LineHeight"/>, <see cref="TokenCss.LetterSpacing"/>)
/// and the runtime's lowering (<c>shared/type-css.ts</c>, its twin) both follow, so the two write the same text
/// byte for byte.
/// <para>
/// Every size is a function of <c>var(--eq-rem)</c>, the length 16dp of type becomes at the person's text size,
/// which the theme's stylesheet declares as <c>1rem</c>; the browser resolves it, with no script. With <c>B</c>
/// the style's size, each scaling lowers to the size <see cref="TypeStyle.ScaledSize(TypeScale)"/> answers at a
/// factor of the root's font size over 16px:
/// </para>
/// <list type="bullet">
/// <item><see cref="TypeScaling.Platform"/>: <c>calc(B/16 * var(--eq-rem))</c>, since <c>rem</c> is linear.</item>
/// <item><see cref="TypeScaling.Linear"/>: <c>clamp(B(1 − g/2), calc(B(1 − g) + Bg/16 * var(--eq-rem)), Bc)</c>. The
/// floor is the size at a factor of 0.5, the resolution's own floor, so the <c>clamp()</c> says both ends; no ceiling
/// is <c>max(floor, calc(…))</c>. A growth of 0 is today's <c>px</c>, and a growth of 1 has no <c>px</c> term.</item>
/// <item><see cref="TypeScaling.Stops"/>: the first stop's size plus one <c>clamp(0px, calc((var(--eq-rem) − start) * slope), rise)</c>
/// for each stretch of the table, stretches on one line written as one and flat ones left out. No length is
/// divided by a length.</item>
/// </list>
/// A size that follows the window grows at its two ends: <c>clamp(grown(min), Nvw, grown(max))</c>. The numbers are
/// floats in single precision, written to six decimals, as the runtime's twin computes them.
/// </summary>
internal readonly struct TypeCss(TypeStyle style)
{
    private const string Rem = "var(--eq-rem)";

    /// <summary>The font size: <c>px</c> for a style that does not grow, and the style's expression otherwise.</summary>
    public string FontSize() => style.Fluid is { } fluid
        ? $"clamp({Size(fluid.Min)}, {TokenCss.Number(fluid.PercentOfWindow)}vw, {Size(fluid.Max)})"
        : Size(style.Size);

    /// <summary>
    /// The line box: its ratio to the size, unitless, for a style that grows by the platform or linearly (and for
    /// any whose size follows the window), the same sum of ramps over the stops' line boxes for a table, and
    /// <c>px</c> for a style that does not grow.
    /// </summary>
    public string LineHeight()
    {
        if (style.Size <= 0) return TokenCss.Px(style.LineHeight);
        if (style.Scaling.Kind == TypeScalingKind.Stops)
            return Ramps(style.Scaling.Table.Select(stop => (stop.Scale, stop.LineHeight)).ToList());
        return style.Fluid is not null || Grows ? Ratio(style.LineHeight, style.Size) : TokenCss.Px(style.LineHeight);
    }

    /// <summary>
    /// The letter spacing: <c>px</c> for a style that grows linearly (the handoff's tracking does not change), and
    /// <c>em</c> at the style's ratio to the size otherwise, so the tracking follows the glyphs. A size that follows
    /// the window takes the <c>em</c> whatever the scaling, as it always has.
    /// </summary>
    public string LetterSpacing()
    {
        if (style.Size <= 0) return TokenCss.Px(style.Tracking);
        if (style.Fluid is not null) return $"{Ratio(style.Tracking, style.Size)}em";
        if (style.Scaling.Kind == TypeScalingKind.Linear || style.Tracking == 0) return TokenCss.Px(style.Tracking);
        return $"{Ratio(style.Tracking, style.Size)}em";
    }

    /// <summary>Whether the style's size and line box move with the person's text size.</summary>
    private bool Grows => style.Scaling.Kind != TypeScalingKind.Linear || style.Scaling.Growth > 0;

    /// <summary>The size of a text of <paramref name="size"/> dp that grows as this style does.</summary>
    private string Size(float size)
    {
        var scaling = style.Scaling;
        switch (scaling.Kind)
        {
            case TypeScalingKind.Linear when scaling.Growth == 0:
                return TokenCss.Px(size);
            case TypeScalingKind.Linear:
            {
                var growth = scaling.Growth;
                var floor = size * (1f - growth / 2f);
                var fixedPart = size * (1f - growth);
                var slope = size * growth / 16f;
                var grown = fixedPart == 0f
                    ? $"calc({Number(slope)} * {Rem})"
                    : $"calc({Length(fixedPart)} + {Number(slope)} * {Rem})";
                return float.IsPositiveInfinity(scaling.Ceiling)
                    ? $"max({Length(floor)}, {grown})"
                    : $"clamp({Length(floor)}, {grown}, {Length(size * scaling.Ceiling)})";
            }
            case TypeScalingKind.Stops:
                return Ramps(scaling.Table.Select(stop => (stop.Scale, stop.Size)).ToList());
            default:
                return $"calc({Number(size / 16f)} * {Rem})";
        }
    }

    /// <summary>
    /// A value that is a line through a table of <c>(factor, value)</c>: the first value plus a ramp for each
    /// stretch, <c>clamp(0px, calc((var(--eq-rem) − 16 × start) * slope), rise)</c>, which is the value's rise
    /// over the stretch once the root is at its end. Stretches whose slopes write the same are one, and a flat
    /// one is left out.
    /// </summary>
    private static string Ramps(IReadOnlyList<(float Scale, float Value)> stops)
    {
        var ramps = new List<string>();
        var from = 0;
        while (from < stops.Count - 1)
        {
            var rise = stops[from + 1].Value - stops[from].Value;
            if (rise == 0f)
            {
                from++;
                continue;
            }

            var first = Slope(stops[from], stops[from + 1]);
            var to = from + 1;
            while (to < stops.Count - 1
                   && stops[to + 1].Value != stops[to].Value
                   && OnTheLine(first, Slope(stops[to], stops[to + 1])))
                to++;
            var run = (Start: stops[from], End: stops[to]);
            ramps.Add($"clamp(0px, calc(({Rem} - {Length(16f * run.Start.Scale)}) * {Number(Slope(run.Start, run.End))}), "
                      + $"{Length(run.End.Value - run.Start.Value)})");
            from = to;
        }

        return ramps.Count == 0
            ? Length(stops[0].Value)
            : $"calc({Length(stops[0].Value)} + {string.Join(" + ", ramps)})";
    }

    /// <summary>Whether two slopes are one line: equal to a millionth of themselves, which is what the singles they were
    /// divided in leave of two stretches that are one, and a thousandth of a pixel at the largest size.</summary>
    private static bool OnTheLine(float first, float other) => MathF.Abs(other - first) <= 1e-5f * MathF.Max(1f, MathF.Abs(first));

    private static float Slope((float Scale, float Value) from, (float Scale, float Value) to) =>
        (to.Value - from.Value) / (16f * (to.Scale - from.Scale));

    /// <summary>A number to six decimals: a float's seven significant digits, no trailing zero.</summary>
    private static string Number(float value) => value.ToString("0.######", CultureInfo.InvariantCulture);

    /// <summary>A length in <c>px</c> to six decimals, the unit always written: inside <c>clamp()</c> and
    /// <c>calc()</c> a bare <c>0</c> is not a length.</summary>
    private static string Length(float value) => $"{Number(value)}px";

    /// <summary>A ratio divided in single precision, as the runtime's twin divides.</summary>
    private static string Ratio(float part, float whole) => Number(part / whole);
}
