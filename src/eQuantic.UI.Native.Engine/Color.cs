using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine;

/// <summary>
/// A PREMULTIPLIED color in the space the engine blends in: sRGB-encoded values, each channel a 0..1 fraction of its
/// byte, weighed by alpha. That is the space the browsers, Flutter and Skia composite in, so a translucent paint over
/// another reads what it reads on the web: white at half alpha over black is 128 (#1953), where a blend in linear
/// light gave 188. Only rasterizers touch this; the authoring-facing type is the shared <see cref="Primitives.Color"/>.
/// </summary>
public readonly record struct PremultipliedColor(float R, float G, float B, float A)
{
    public static readonly PremultipliedColor Transparent = new(0, 0, 0, 0);

    /// <summary>Source-over: <c>dst' = src + dst · (1 − src.A)</c> (premultiplied).</summary>
    public PremultipliedColor Over(PremultipliedColor dst)
    {
        var inv = 1f - A;
        return new PremultipliedColor(R + dst.R * inv, G + dst.G * inv, B + dst.B * inv, A + dst.A * inv);
    }

    /// <summary>
    /// The color of a premultiplied LINEAR-light value, encoded. An image's samples are filtered in linear light, as
    /// the GPU's sRGB view hands them over, so its look does not move with the blend; the filtered value is encoded
    /// here before it blends.
    /// </summary>
    public static PremultipliedColor FromLinear(float r, float g, float b, float a)
    {
        if (a <= 0f) return Transparent;
        return new PremultipliedColor(
            ColorSpace.LinearToEncoded(r / a) * a,
            ColorSpace.LinearToEncoded(g / a) * a,
            ColorSpace.LinearToEncoded(b / a) * a,
            a);
    }
}

/// <summary>
/// sRGB ⇄ linear conversions — the piecewise IEC 61966-2-1 curves, the same math GPU hardware applies on sRGB texture
/// reads. Decode uses a 256-entry LUT (hot path). The engine blends in the encoded space (<see cref="PremultipliedColor"/>);
/// linear light is where an image is filtered.
/// </summary>
public static class ColorSpace
{
    private static readonly float[] SrgbToLinearLut = BuildDecodeLut();

    private static float[] BuildDecodeLut()
    {
        var lut = new float[256];
        for (var i = 0; i < 256; i++)
        {
            var c = i / 255f;
            lut[i] = c <= 0.04045f ? c / 12.92f : MathF.Pow((c + 0.055f) / 1.055f, 2.4f);
        }
        return lut;
    }

    public static float SrgbToLinear(byte value) => SrgbToLinearLut[value];

    /// <summary>An encoded sRGB fraction, decoded to linear light.</summary>
    public static float EncodedToLinear(float value)
    {
        value = Math.Clamp(value, 0f, 1f);
        return value <= 0.04045f ? value / 12.92f : MathF.Pow((value + 0.055f) / 1.055f, 2.4f);
    }

    /// <summary>A linear-light fraction, encoded to an sRGB fraction.</summary>
    public static float LinearToEncoded(float value)
    {
        value = Math.Clamp(value, 0f, 1f);
        return value <= 0.0031308f ? value * 12.92f : 1.055f * MathF.Pow(value, 1f / 2.4f) - 0.055f;
    }

    public static byte LinearToSrgb(float value) => ToByte(LinearToEncoded(value));

    /// <summary>An encoded fraction as the byte that stores it.</summary>
    public static byte ToByte(float value) => (byte)MathF.Round(Math.Clamp(value, 0f, 1f) * 255f);

    /// <summary>A color premultiplied by its alpha (optionally scaled by coverage), in the space the engine blends in.</summary>
    public static PremultipliedColor ToPremultiplied(Color color, float alphaScale = 1f)
    {
        var a = color.A / 255f * alphaScale;
        return new PremultipliedColor(color.R / 255f * a, color.G / 255f * a, color.B / 255f * a, a);
    }
}
