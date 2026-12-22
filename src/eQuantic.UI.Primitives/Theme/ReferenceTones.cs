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

    /// <summary>How many derivations are kept (<c>reference-tones.ts</c> keeps the same): a page's sheets stand under a few
    /// themes.</summary>
    private const int Kept = 8;

    /// <summary>The derivations kept, by the hues' and the surface's values. A native frame builds every view of a sheet, and
    /// each asks for the tones of the same series over the same surface; a theme whose series is built anew for each
    /// question, or two sheets under two themes on one page, would otherwise walk the lightness again in every frame. The
    /// array is replaced whole when a derivation joins it, so a reader on another thread sees one or the other.</summary>
    private static Derived[] _derived = [];

    /// <summary>The count of answers given, which stamps each one's use.</summary>
    private static long _clock;

    /// <summary>
    /// A tone for each of <paramref name="hues"/>, in their order, each leg (light, dark, and the two at
    /// each of <see cref="ContrastLevel.More"/> and <see cref="ContrastLevel.Medium"/>) derived against the same leg of <paramref name="surface"/>.
    /// </summary>
    public static IReadOnlyList<ColorToken> Derive(IReadOnlyList<ColorToken> hues, ColorToken surface)
    {
        var kept = _derived;
        foreach (var known in kept)
        {
            if (!known.Answers(hues, surface)) continue;
            known.Used = Interlocked.Increment(ref _clock);
            return known.Tones;
        }
        var tones = new List<ColorToken>(hues.Count);
        foreach (var hue in hues)
        {
            tones.Add(new ColorToken(
                Tone(hue.Light, surface.Light), Tone(hue.Dark, surface.Dark),
                Tone(hue.MoreLight, surface.MoreLight), Tone(hue.MoreDark, surface.MoreDark),
                Tone(hue.MediumLight, surface.MediumLight), Tone(hue.MediumDark, surface.MediumDark)));
        }
        var derived = new Derived([.. hues], surface, tones) { Used = Interlocked.Increment(ref _clock) };
        // A full cache gives up the derivation that answered longest ago.
        var dropped = kept.Length < Kept ? null : kept.MinBy(known => known.Used);
        _derived = [.. kept.Where(known => known != dropped), derived];
        return tones;
    }

    /// <summary>A derivation's question and its answer: the hues are a copy, so a list the caller changes later cannot change
    /// it. <see cref="Used"/> is when it last answered, which decides the one a full cache gives up.</summary>
    private sealed class Derived(ColorToken[] hues, ColorToken surface, IReadOnlyList<ColorToken> tones)
    {
        public IReadOnlyList<ColorToken> Tones { get; } = tones;

        public long Used { get; set; }

        /// <summary>Whether this answers the question: the same surface and the same hues, by value.</summary>
        public bool Answers(IReadOnlyList<ColorToken> asked, ColorToken askedSurface)
        {
            if (hues.Length != asked.Count || surface != askedSurface) return false;
            for (var i = 0; i < hues.Length; i++)
                if (hues[i] != asked[i]) return false;
            return true;
        }
    }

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
