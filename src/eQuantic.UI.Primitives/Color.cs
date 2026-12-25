namespace eQuantic.UI.Primitives;

/// <summary>
/// An sRGB color with straight (non-premultiplied) alpha — the authoring-facing color value type of
/// the SHARED design language: tokens, typed styles and components hold these. Realizers convert:
/// the web realizer formats CSS values; the Photon engine decodes to linear premultiplied for
/// blending (its color model mirrors GPU behavior with an sRGB render target).
/// </summary>
[TwinIsData("The browser makes a colour as { r, g, b, a } in the runtime's styles and themes, in the generated design system and in a hydration payload, and none of them constructs one.")]
public readonly record struct Color(byte R, byte G, byte B, byte A)
{
    public static Color FromRgb(byte r, byte g, byte b) => new(r, g, b, 255);
    public static Color FromRgba(byte r, byte g, byte b, byte a) => new(r, g, b, a);

    /// <summary>This color with alpha scaled by <paramref name="opacity"/> (0..1).</summary>
    public Color WithOpacity(float opacity) =>
        this with { A = (byte)Math.Clamp((int)MathF.Round(A * opacity), 0, 255) };

    /// <summary>
    /// This colour laid over <paramref name="under"/>: source-over compositing of straight alpha in sRGB, the way a
    /// translucent layer paints over what is beneath it (a state layer over a container, #2568). Over nothing
    /// (<paramref name="under"/> fully transparent) it is the colour itself, and a fully opaque colour hides what is
    /// under it. Each channel is the layer's and the under colour's, weighted by their alphas, and the result's alpha is
    /// <c>a + b (1 - a)</c>; the result is rounded to a byte with .5 going to the even one, as
    /// <see cref="WithOpacity"/> is.
    /// </summary>
    public Color Over(Color under)
    {
        if (A == 255 || under.A == 0) return this;
        if (A == 0) return under;
        var layer = A / 255.0;
        var beneath = under.A / 255.0;
        var alpha = layer + beneath * (1 - layer);
        return new Color(
            Blend(R, under.R, layer, beneath, alpha),
            Blend(G, under.G, layer, beneath, alpha),
            Blend(B, under.B, layer, beneath, alpha),
            (byte)Math.Clamp((int)Math.Round(alpha * 255), 0, 255));
    }

    private static byte Blend(byte layer, byte under, double layerAlpha, double underAlpha, double alpha) =>
        (byte)Math.Clamp((int)Math.Round((layer * layerAlpha + under * underAlpha * (1 - layerAlpha)) / alpha), 0, 255);

    /// <summary>Per-channel midpoint with <paramref name="other"/>, alpha included — what
    /// <c>color-mix(in srgb, this 50%, other)</c> lands on, with .5 rounding up. The §10 hover
    /// derivation's primitive.</summary>
    public Color MidpointWith(Color other) => new(
        (byte)((R + other.R + 1) >> 1),
        (byte)((G + other.G + 1) >> 1),
        (byte)((B + other.B + 1) >> 1),
        (byte)((A + other.A + 1) >> 1));

    /// <summary>WCAG 2's contrast ratio between this colour and <paramref name="other"/>, from 1 to 21, both taken as
    /// painted (alpha ignored): what <see cref="ReferenceTones"/> holds a text's tone to against its ground.</summary>
    internal double ContrastWith(Color other)
    {
        var mine = RelativeLuminance;
        var theirs = other.RelativeLuminance;
        return (Math.Max(mine, theirs) + 0.05) / (Math.Min(mine, theirs) + 0.05);
    }

    /// <summary>WCAG 2's relative luminance, 0 for black to 1 for white.</summary>
    internal double RelativeLuminance => 0.2126 * Linear(R) + 0.7152 * Linear(G) + 0.0722 * Linear(B);

    /// <summary>The colour's lightness in OKLCH, Björn Ottosson's perceptual space: 0 for black to 1 for white.</summary>
    internal double OklchLightness => Oklab().L;

    /// <summary>
    /// This colour at OKLCH <paramref name="lightness"/>, its OKLCH hue kept and its chroma its own, or the largest sRGB
    /// holds at that lightness where its own leaves the gamut, written in 8 bits, its alpha kept. The one perceptual
    /// operation the vocabulary performs (<see cref="ReferenceTones"/>): a lightness moves in OKLCH and the hue reads
    /// the same.
    /// </summary>
    internal Color WithOklchLightness(double lightness)
    {
        var (_, a, b) = Oklab();
        var chroma = Math.Sqrt(a * a + b * b);
        var angle = Math.Atan2(b, a);
        if (!InGamut(lightness, chroma, angle))
        {
            // The largest chroma inside the gamut, halved toward it: forty halvings leave less than a trillionth.
            var inside = 0.0;
            var outside = chroma;
            for (var i = 0; i < 40; i++)
            {
                var middle = (inside + outside) / 2;
                if (InGamut(lightness, middle, angle)) inside = middle;
                else outside = middle;
            }
            chroma = inside;
        }
        var (red, green, blue) = LinearOf(lightness, chroma * Math.Cos(angle), chroma * Math.Sin(angle));
        return new Color(Byte(red), Byte(green), Byte(blue), A);
    }

    private (double L, double A, double B) Oklab()
    {
        var r = Linear(R);
        var g = Linear(G);
        var b = Linear(B);
        var l = Math.Cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b);
        var m = Math.Cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b);
        var s = Math.Cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b);
        return (
            0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s,
            1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s,
            0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s);
    }

    /// <summary>The linear sRGB channels of an OKLab colour, unclamped: a channel outside 0..1 is outside the gamut.</summary>
    private static (double R, double G, double B) LinearOf(double lightness, double a, double b)
    {
        var l = lightness + 0.3963377774 * a + 0.2158037573 * b;
        var m = lightness - 0.1055613458 * a - 0.0638541728 * b;
        var s = lightness - 0.0894841775 * a - 1.2914855480 * b;
        l = l * l * l;
        m = m * m * m;
        s = s * s * s;
        return (
            4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s,
            -1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s,
            -0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s);
    }

    private static bool InGamut(double lightness, double chroma, double angle)
    {
        const double Slack = 1e-7;
        var (r, g, b) = LinearOf(lightness, chroma * Math.Cos(angle), chroma * Math.Sin(angle));
        return r >= -Slack && r <= 1 + Slack && g >= -Slack && g <= 1 + Slack && b >= -Slack && b <= 1 + Slack;
    }

    private static double Linear(byte channel)
    {
        var c = channel / 255.0;
        return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
    }

    /// <summary>A linear channel as an 8-bit sRGB one, clamped into the gamut.</summary>
    private static byte Byte(double linear)
    {
        var c = Math.Clamp(linear, 0, 1);
        var encoded = c <= 0.0031308 ? 12.92 * c : 1.055 * Math.Pow(c, 1 / 2.4) - 0.055;
        return (byte)Math.Round(encoded * 255);
    }

    public static readonly Color Transparent = new(0, 0, 0, 0);
    public static readonly Color Black = new(0, 0, 0, 255);
    public static readonly Color White = new(255, 255, 255, 255);
}
