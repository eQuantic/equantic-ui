using eQuantic.UI.Native.Engine.Metal;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Engine.Vulkan;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Text keeps the weight it had when Photon blended in linear light, while every other paint blends in the encoded
/// values the web blends in (#1953). A ramp of glyph coverage, every level from 0 to 255, is drawn as text over a ground
/// and read back, and each pixel is held to the linear blend of the same coverage: exact for black on white and white
/// on black, where Skia's guess at the ground (<see cref="GlyphCoverage"/>) is the ground, and within a measured bound
/// for a theme's grey on its own ground. The same ramp drawn as an icon blends in encoded values, as an SVG does.
/// Each case runs on the Reference backend, and on Metal and Vulkan where the host has them.
/// </summary>
public class AGlyphKeepsItsWeightTests(ITestOutputHelper output)
{
    public enum Target { Reference, Metal, Vulkan }

    private const int Levels = 256;

    /// <summary>Text on the ground its luminance's inverse guesses: dark on light, light on dark.</summary>
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    [InlineData(Target.Vulkan)]
    public void Text_OnTheGroundItsLuminanceGuesses_KeepsTheLinearBlendsWeight(Target target)
    {
        HeldToTheLinearBlend(target, Color.Black, Color.White, 1, "black text on white");
        HeldToTheLinearBlend(target, Color.White, Color.Black, 1, "white text on black");
    }

    /// <summary>
    /// A theme's text on its own ground, which the guess does not know: Material's on-surface grey on its light surface,
    /// and its light grey on its dark surface. Each bound is the worst measured on the Reference backend and Metal:
    /// 2/255 on the light surface (at coverage 147) and 1/255 on the dark one, and Vulkan adds the one level its blend
    /// unit's rounding may (<see cref="BlendPrecision"/>, #2189). A blend in encoded values without the correction misses
    /// by far more (<see cref="AnIcon_BlendsAsTheWebBlendsAnSvg"/>).
    /// </summary>
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    [InlineData(Target.Vulkan)]
    public void Text_OnAThemesGround_StaysCloseToTheLinearBlendsWeight(Target target)
    {
        HeldToTheLinearBlend(target, new Color(0x1C, 0x1B, 0x1F, 255), new Color(0xFE, 0xF7, 0xFF, 255), 2,
            "Material's on-surface over its light surface");
        HeldToTheLinearBlend(target, new Color(0xE6, 0xE1, 0xE5, 255), new Color(0x1C, 0x1B, 0x1F, 255), 1,
            "Material's on-surface over its dark surface");
    }

    /// <summary>An icon's coverage is not text's: half of it, black over white, is the encoded blend's 128, as the
    /// browser blends an SVG, where the text's correction would give the linear blend's 188.</summary>
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    [InlineData(Target.Vulkan)]
    public void AnIcon_BlendsAsTheWebBlendsAnSvg(Target target)
    {
        var pixels = Draw(target, Color.Black, Color.White, glyphs: false);
        ((int)pixels[128].R).Should().BeInRange(126, 128, "half of an icon's coverage, black over white");
        var text = Draw(target, Color.Black, Color.White, glyphs: true);
        ((int)text[128].R).Should().BeInRange(187, 189, "half of a glyph's coverage keeps the linear blend's weight");
    }

    /// <summary>
    /// Gradient text takes the correction at each pixel's own colour, alike on every backend: the shader corrects
    /// against its float mix of the stops, the Reference backend against the paint's byte colour. A ramp of coverage
    /// under a black-to-white run, over white, is held to the Reference within 1 at every level, and the Reference's
    /// text is not the same run drawn as an icon: the correction moves it by about 17/255 near coverage 59.
    /// </summary>
    [SkippableTheory]
    [InlineData(Target.Metal)]
    [InlineData(Target.Vulkan)]
    public void GradientText_IsCorrectedAlike_OnEveryBackend(Target target)
    {
        var run = Paint.Linear(new Point(0, 0), new Point(Levels, 0), Color.Black, Color.White,
            GradientInterpolation.Premultiplied);
        var ground = Color.White;
        var gpu = Draw(target, run, ground, glyphs: true);
        var reference = Draw(Target.Reference, run, ground, glyphs: true);
        var icon = Draw(Target.Reference, run, ground, glyphs: false);
        var moved = Enumerable.Range(0, Levels).Max(level => Math.Abs(reference[level].R - icon[level].R));
        moved.Should().BeGreaterThan(10, "gradient text takes the correction, and the same run as an icon does not");
        var worst = 0;
        var at = 0;
        for (var level = 0; level < Levels; level++)
        {
            var miss = Math.Max(Math.Abs(gpu[level].R - reference[level].R),
                Math.Max(Math.Abs(gpu[level].G - reference[level].G), Math.Abs(gpu[level].B - reference[level].B)));
            if (miss > worst) (worst, at) = (miss, level);
        }
        output.WriteLine($"{target}: gradient text, worst {worst}/255 from the Reference at coverage {at}/255");
        worst.Should().BeLessThanOrEqualTo(1, $"gradient text is corrected alike on {target} (worst at coverage {at}/255)");
    }

    private void HeldToTheLinearBlend(Target target, Color ink, Color ground, int bound, string what)
    {
        var pixels = Draw(target, ink, ground, glyphs: true);
        var worst = 0;
        var at = 0;
        for (var level = 0; level < Levels; level++)
        {
            var expected = LinearBlend(ink, ground, level / 255f);
            var actual = pixels[level];
            var miss = Math.Max(Math.Abs(actual.R - expected.R), Math.Max(Math.Abs(actual.G - expected.G), Math.Abs(actual.B - expected.B)));
            if (miss > worst) (worst, at) = (miss, level);
        }
        output.WriteLine($"{target}: {what}: worst {worst}/255 at coverage {at}/255");
        worst.Should().BeLessThanOrEqualTo(bound + BlendPrecision(target),
            $"{what} keeps the linear blend's weight (worst at coverage {at}/255)");
    }

    /// <summary>
    /// What the target's blend unit may add to the bound. Vulkan blends a fixed-point attachment at the attachment's own
    /// precision, and an NVIDIA GeForce GTX 1070 (driver 560.94, Windows 11) rounds the shader's premultiplied colour
    /// and alpha to 8 bits before it blends, a pixel then landing one level further from the linear blend (#2189).
    /// Measured there, on-surface over the light surface: the 256 levels equal that rounding's prediction at 224 of
    /// them, against 94 for an exact blend, and the levels past the bound are exactly the five it predicts (162, 172,
    /// 173, 223 and 224); over the dark surface the same rounding reaches 2 where the exact blend reaches 1. No shader
    /// can undo a rounding the blend unit makes after it. The Reference blends in float, and Metal holds the bound.
    /// </summary>
    private static int BlendPrecision(Target target) => target == Target.Vulkan ? 1 : 0;

    /// <summary>The pixel a blend in linear light gave: each channel decoded, mixed by the coverage, encoded.</summary>
    private static Color LinearBlend(Color ink, Color ground, float coverage)
    {
        byte Channel(byte i, byte g) => ColorSpace.LinearToSrgb(
            ColorSpace.SrgbToLinear(i) * coverage + ColorSpace.SrgbToLinear(g) * (1 - coverage));
        return new Color(Channel(ink.R, ground.R), Channel(ink.G, ground.G), Channel(ink.B, ground.B), 255);
    }

    /// <summary>A one-row ramp of coverage, a level a pixel, drawn in an ink over
    /// a ground, as text or as an icon; the row read back, one colour a level.</summary>
    private static Color[] Draw(Target target, Color ink, Color ground, bool glyphs) =>
        Draw(target, Paint.Solid(ink), ground, glyphs);

    private static Color[] Draw(Target target, Paint ink, Color ground, bool glyphs)
    {
        switch (target)
        {
            case Target.Metal: Skip.IfNot(MetalBackend.IsSupported, "No Metal device on this host."); break;
            case Target.Vulkan: Skip.IfNot(VulkanBackend.IsSupported, "No Vulkan loader/device on this host."); break;
        }
        var ramp = new byte[Levels];
        for (var level = 0; level < Levels; level++) ramp[level] = (byte)level;
        var coverage = new TextureData(Levels, 1, ramp);

        var builder = new DisplayListBuilder();
        builder.Clear(ground);
        var rect = new Rect(0, 0, Levels, 1);
        if (glyphs) builder.Glyphs(rect, ink, coverage);
        else builder.Texture(rect, ink, coverage);

        using IRenderBackend backend = target switch
        {
            Target.Metal => new MetalBackend(),
            Target.Vulkan => new VulkanBackend(),
            _ => new ReferenceBackend(),
        };
        using var surface = backend.CreateSurface(Levels, 1);
        backend.Render(builder.Build(), surface);
        var bytes = new byte[Levels * 4];
        surface.ReadPixelsSrgb(bytes);
        var pixels = new Color[Levels];
        for (var level = 0; level < Levels; level++)
            pixels[level] = new Color(bytes[level * 4], bytes[level * 4 + 1], bytes[level * 4 + 2], bytes[level * 4 + 3]);
        return pixels;
    }
}
