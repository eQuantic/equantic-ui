using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine;

/// <summary>
/// The coverage a glyph's edge blends with, so text keeps the weight it had when the engine blended in linear light,
/// while every other paint blends in the sRGB-encoded values the web blends in (#1953). The NORMATIVE rule: the
/// Reference backend calls it, and <c>glyphCoverage</c> in Sdf.slang transliterates it for Metal and Vulkan.
/// <para>
/// It is Skia's mask gamma, <c>SkTMaskGamma_build_correcting_lut</c> in <c>src/core/SkMaskGamma.cpp</c>, with the
/// contrast at zero, since the target here is the linear blend's own weight and not a heavier one. The background is
/// not known where a glyph is drawn, so it is guessed as Skia guesses it, the perceptual inverse of the text's
/// luminance (<c>dst = 1 − src</c>). The coverage is the one that, blended over that background in encoded values,
/// lands where a blend in linear light lands: exact for dark text on a light ground and light text on a dark one,
/// close for colours between. Where the text's luminance is within 1/256 of the background's, Skia's guard, the
/// coverage is left as it is.
/// </para>
/// <para>
/// Only text takes it, as only glyphs take Skia's: an icon's or an artwork's coverage blends as the browser blends an
/// SVG, as it is.
/// </para>
/// </summary>
public static class GlyphCoverage
{
    /// <summary>Skia's guard (<c>SkTMaskGamma_build_correcting_lut</c>): the text's luminance this close to the
    /// background's leaves the correction unstable, so the coverage stays as it is.</summary>
    private const float Instability = 1f / 256f;

    // ITU-R BT.709's luminance weights for linear R, G and B, the primaries sRGB shares (IEC 61966-2-1).
    private const float WeightR = 0.2126f;
    private const float WeightG = 0.7152f;
    private const float WeightB = 0.0722f;

    /// <summary><paramref name="coverage"/>, a glyph's raster value, corrected for text of <paramref name="color"/>.</summary>
    public static float Correct(float coverage, Color color)
    {
        var src = Luminance(color);
        var dst = 1f - src;
        if (MathF.Abs(src - dst) < Instability) return coverage;
        var linear = ColorSpace.EncodedToLinear(src) * coverage + ColorSpace.EncodedToLinear(dst) * (1f - coverage);
        return Math.Clamp((ColorSpace.LinearToEncoded(linear) - dst) / (src - dst), 0f, 1f);
    }

    /// <summary>The luminance of <paramref name="color"/>, encoded: each channel decoded, weighed by BT.709, and
    /// encoded again, as Skia's <c>computeLuminance</c> does with its own weights.</summary>
    public static float Luminance(Color color) => ColorSpace.LinearToEncoded(
        ColorSpace.SrgbToLinear(color.R) * WeightR
        + ColorSpace.SrgbToLinear(color.G) * WeightG
        + ColorSpace.SrgbToLinear(color.B) * WeightB);
}
