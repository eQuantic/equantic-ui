namespace eQuantic.UI.Primitives;

/// <summary>
/// The tones a formula's references are drawn in when a theme names none (#989; the design of
/// <c>a-formula-is-written-with-help</c>, decision 4): each a hue of the theme's data series made to read as text
/// against the cell. A series hue is a chart's colour, chosen to tell marks apart, and many of them read at under 3:1
/// on white; a reference's text needs 4.5:1. So each hue keeps its OKLCH hue and only its lightness moves, toward black
/// on a surface whose relative luminance is above 0.18 and toward white on one below it (the side where 4.5:1 always
/// exists), until the 8-bit colour reaches <see cref="MinimumTextContrast"/>; where the hue's chroma leaves sRGB at
/// that lightness, the chroma is the largest that fits. A hue that already reads is kept as it is. These are the
/// sheet's own tones, never series colours, so a series colour never colours text.
/// <para>
/// Derived on every target that draws a sheet, by the same arithmetic: the browser's twin (<c>reference-tones.ts</c>) is
/// held to the 8-bit colour of every leg this answers, over the shipped themes and a sweep of hues
/// (<c>ReferenceTonesTwinTests</c>). A theme built in the browser, a <c>Theme</c> section's, carries no list a server
/// resolved, and Photon derives the tones for the same theme, so each target derives them for itself.
/// </para>
/// </summary>
public static class ReferenceTones
{
    /// <summary>The contrast a reference's text reaches against its cell: WCAG 2's AA for body text.</summary>
    public const double MinimumTextContrast = 4.5;

    /// <summary>The relative luminance above which a surface reads dark text: black passes 4.5:1 against every surface
    /// from 0.175 up, and white against every one up to 0.183, so the walk always ends.</summary>
    private const double DarkTextAbove = 0.18;

    /// <summary>How far the lightness moves at each step of the walk: the steps that reproduce the design's measured
    /// table to the 8-bit colour.</summary>
    private const double LightnessStep = 0.001;

    /// <summary>The last derivation, kept: a native frame builds every view of a sheet, and each asks for the tones of
    /// the same series over the same surface.</summary>
    private static Derived? _last;

    /// <summary>
    /// A tone for each of <paramref name="hues"/>, in their order, each leg (light, dark, and the two at
    /// <see cref="ContrastLevel.More"/>) derived against the same leg of <paramref name="surface"/>.
    /// </summary>
    public static IReadOnlyList<ColorToken> Derive(IReadOnlyList<ColorToken> hues, ColorToken surface)
    {
        if (_last is { } last && ReferenceEquals(last.Hues, hues) && last.Surface == surface) return last.Tones;
        var tones = new List<ColorToken>(hues.Count);
        foreach (var hue in hues)
        {
            var tone = new ColorToken(Tone(hue.Light, surface.Light), Tone(hue.Dark, surface.Dark));
            tones.Add(tone.WithMore(Tone(hue.MoreLight, surface.MoreLight), Tone(hue.MoreDark, surface.MoreDark)));
        }
        _last = new Derived(hues, surface, tones);
        return tones;
    }

    /// <summary>A derivation's question and its answer.</summary>
    private sealed record Derived(IReadOnlyList<ColorToken> Hues, ColorToken Surface, IReadOnlyList<ColorToken> Tones);

    /// <summary>The tone of one leg: <paramref name="hue"/> when it reads against <paramref name="surface"/>, else the
    /// first lightness walked from its own that does.</summary>
    private static Color Tone(Color hue, Color surface)
    {
        if (hue.ContrastWith(surface) >= MinimumTextContrast) return hue;
        var step = surface.RelativeLuminance > DarkTextAbove ? -LightnessStep : LightnessStep;
        for (var lightness = hue.OklchLightness; lightness >= 0 && lightness <= 1; lightness += step)
        {
            var tone = hue.WithOklchLightness(lightness);
            if (tone.ContrastWith(surface) >= MinimumTextContrast) return tone;
        }
        return step < 0 ? Color.Black with { A = hue.A } : Color.White with { A = hue.A };
    }
}
