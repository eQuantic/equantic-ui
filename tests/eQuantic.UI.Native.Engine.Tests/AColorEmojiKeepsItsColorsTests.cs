using System.Runtime.Versioning;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Metal;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Engine.Vulkan;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Native.Shell.Apple;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A color emoji is drawn in its own colours and the letters around it in the text's ink (#1073), with the platform's own
/// emoji font, on the Reference backend, on Metal and on Vulkan. It used to be a one-colour shape in the ink: a raster
/// held coverage alone.
/// </summary>
public class AColorEmojiKeepsItsColorsTests
{
    public enum Target { Reference, Metal, Vulkan }

    private const int Width = 480;
    private const int Height = 120;
    private const float Scale = 2;

    private static readonly TypeStyle Body = TypeStyle.OfSize(20, FontWeight.Regular, 0f, TypeScaling.Platform);

    private static TextRaster Raster(string content, float maxWidth = float.PositiveInfinity, int maxLines = 0) =>
        new CoreTextService().Rasterize(content, Body, TypeScale.None, maxWidth, maxLines, Scale, TextAlignment.Start)!;

    // ---- the raster ------------------------------------------------------------------------------------

    /// <summary>One cluster is one glyph as wide as any other, whatever it is made of, and all of it is colour.</summary>
    [MacTheory]
    [InlineData("😀")]
    [InlineData("👍🏽")]
    [InlineData("👩‍🎤")]
    [InlineData("🇧🇷")]
    [InlineData("❤️")]
    [InlineData("☀️")]
    public void AnEmoji_IsOneGlyphOfColour(string emoji)
    {
        var raster = Raster(emoji);

        var page = raster.ColorPages.Should().ContainSingle().Subject;
        page.Width.Should().BeInRange(30, 60, "one glyph at 20dp and 2x, never the parts of a sequence side by side");
        Colours(page).Should().BeGreaterThan(10, "it is drawn in its colours, not in one");
        raster.Alpha.Should().OnlyContain(value => value == 0, "none of it is left in the ink");
        // Whole: the glyph's ink ends inside the raster.
        (page.X + page.Width).Should().BeLessThanOrEqualTo(raster.Width);
        page.Y.Should().BeGreaterThan(0);
        (page.Y + page.Height).Should().BeLessThan(raster.Height);
    }

    /// <summary>The skin tone reaches the drawing: the same hand in two tones is two pictures of one shape.</summary>
    [MacFact]
    public void ASkinTone_IsDrawn()
    {
        var (plain, toned) = (Raster("👍").ColorPages!.Single(), Raster("👍🏽").ColorPages!.Single());

        toned.Width.Should().BeCloseTo(plain.Width, 2);
        var (yellow, brown) = (Average(plain), Average(toned));
        (yellow.R - brown.R).Should().BeGreaterThan(30, "a medium skin tone is darker than the plain yellow");
    }

    [MacTheory]
    [InlineData("The quick brown fox, 1234 → ½ €")]
    [InlineData("漢字かな")]
    public void ATextWithNoEmoji_CostsWhatItDid(string content)
    {
        var raster = Raster(content);

        raster.ColorPages.Should().BeNull();
        raster.Alpha.Should().HaveCount(raster.Width * raster.Height).And.Contain(value => value > 200);
    }

    /// <summary>A letter weighs the same with an emoji on its line as without one: the Mac draws one 15% lighter through a
    /// colour bitmap than through the coverage's own. The weight is what is compared, since the emoji's font moves the line's
    /// baseline by part of a pixel.</summary>
    [MacFact]
    public void TheLettersBesideAnEmoji_WeighWhatTheyWeighAlone()
    {
        var (alone, beside) = (Raster("Handgloves "), Raster("Handgloves 😀"));

        beside.ColorPages.Should().ContainSingle();
        var weight = Weight(alone);
        Weight(beside).Should().BeInRange(weight * 0.995, weight * 1.005);

        static double Weight(TextRaster raster) => raster.Alpha.Sum(value => (double)value);
    }

    [MacFact]
    public void AWrappedText_KeepsAnEmojiOnItsLine()
    {
        const string content = "one two three four 😀 five six seven eight nine ten ❤️ end";
        var measured = new CoreTextService().Measure(content, Body, TypeScale.None, 120, 0);
        var raster = Raster(content, maxWidth: 120);

        measured.Lines.Count.Should().BeGreaterThan(3);
        raster.ColorPages.Should().HaveCount(2, "one for each emoji, and none for the lines between");
        raster.ColorPages!.Should().OnlyContain(page => page.Height <= Body.LineHeight * Scale + 4 && page.Width < 60);
        raster.ColorPages![1].Y.Should().BeGreaterThan(raster.ColorPages[0].Y + (int)(Body.LineHeight * Scale));
    }

    /// <summary>A field being typed in has no width to wrap at, so its raster is as wide as its text. An emoji at each end of a
    /// long one costs two small pages beside its coverage, each the picture it has alone.</summary>
    [MacFact]
    public void ALongLine_HoldsItsEmojiAndNotTheRoomBetweenThem()
    {
        var alone = Raster("😀").ColorPages!.Single();
        var content = "😀" + new string('n', 5_000) + "😀";
        var service = new CoreTextService();
        service.Rasterize(content, Body, TypeScale.None, float.PositiveInfinity, 1, Scale, TextAlignment.Start);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var raster = service.Rasterize(content, Body, TypeScale.None, float.PositiveInfinity, 1, Scale, TextAlignment.Start)!;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        raster.ColorPages.Should().HaveCount(2).And.OnlyContain(page => page.Width <= alone.Width + 1 && page.Height == alone.Height);
        raster.ColorPages![0].Rgba.Should().Equal(alone.Rgba, "the first stands where it stands alone");
        raster.ColorPages[1].X.Should().BeGreaterThan(raster.Width - 80);
        allocated.Should().BeLessThan(raster.Alpha.Length + 200_000, "beside its coverage it holds two small pages");
    }

    [MacFact]
    public void ACutText_KeepsTheEmojiItShows_AndItsEllipsisInTheInk()
    {
        var raster = Raster("😀 a sentence that does not fit in here ❤️", maxWidth: 140, maxLines: 1);

        var page = raster.ColorPages.Should().ContainSingle("the heart is past the cut").Subject;
        page.X.Should().BeLessThan(10);
        // The ellipsis is the last ink of the line, and it is ink: coverage right of every page.
        Enumerable.Range(raster.Width * 3 / 4, raster.Width / 4)
            .Any(x => Enumerable.Range(0, raster.Height).Any(y => raster.Alpha[y * raster.Width + x] > 128))
            .Should().BeTrue();
    }

    // ---- the drawn pixels ------------------------------------------------------------------------------

    /// <summary>
    /// On both themes: the emoji's pixels are the same colours over each ground, while the letters turn from dark to light.
    /// </summary>
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    [InlineData(Target.Vulkan)]
    public void OnBothThemes_TheEmojiIsItself_AndTheLettersAreTheInk(Target target)
    {
        var light = Draw(target, new Text("HH 😀", TypeRole.Heading), TestSettings.Light);
        var dark = Draw(target, new Text("HH 😀", TypeRole.Heading), TestSettings.Dark);

        Yellow(light).Should().BeGreaterThan(300, "a grinning face is yellow");
        // The solid pixels of the face are the same colours on either ground; its soft edge takes some of the ground.
        var solid = Enumerable.Range(0, light.Length).Count(i => IsYellow(light[i]) && Near(light[i], dark[i], 4));
        solid.Should().BeGreaterThan(Yellow(light) * 9 / 10);
        light.Count(pixel => pixel is { R: < 60, G: < 60, B: < 60 }).Should().BeGreaterThan(100, "the letters are dark on the light theme");
        dark.Count(pixel => pixel is { R: > 200, G: > 200, B: > 200 }).Should().BeGreaterThan(100, "and light on the dark one");
    }

    /// <summary>
    /// A red ink reaches the letters and not the emoji, and half an ink is half of both, as a browser draws `color` with
    /// an alpha.
    /// </summary>
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    [InlineData(Target.Vulkan)]
    public void TheInk_GivesAnEmojiItsOpacity_AndNoColour(Target target)
    {
        var raster = Service(target).Rasterize("😀", Body, TypeScale.None, float.PositiveInfinity, 1, Scale, TextAlignment.Start)!;
        var page = raster.ColorPages!.Single();
        var texture = TextureData.Rgba(page.Width, page.Height, page.Rgba);
        Color[] In(Color ink) => Render(target, page.Width, page.Height, builder =>
        {
            builder.Clear(Color.White);
            builder.Glyphs(new Rect(0, 0, page.Width, page.Height), ink, texture);
        });

        var (black, red, half, none) = (In(Color.Black), In(new Color(255, 0, 0, 255)), In(new Color(0, 0, 0, 128)), In(new Color(0, 0, 0, 0)));

        red.Should().Equal(black, "an ink's colour is nothing to an emoji");
        none.Should().OnlyContain(pixel => pixel == Color.White);
        var centre = page.Height / 2 * page.Width + page.Width / 2;
        black[centre].Should().NotBe(Color.White);
        // Over white, half of the colour stands half way to it.
        foreach (var (whole, faded) in black.Zip(half))
            Near(faded, new Color(Half(whole.R), Half(whole.G), Half(whole.B), 255), 2).Should().BeTrue($"{faded} is half of {whole} over white");

        static byte Half(byte channel) => (byte)((channel * 128 + 255 * 127) / 255);
    }

    /// <summary>A field draws what is typed into it as a text does, an emoji's colours included.</summary>
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    [InlineData(Target.Vulkan)]
    public void AField_DrawsAnEmojiAsATextDoes(Target target)
    {
        var field = Draw(target, new TextEntry("Hi 👍🏽 ☀️", _ => { }), TestSettings.Light);
        var text = Draw(target, new Text("Hi 👍🏽 ☀️", TypeRole.BodyL), TestSettings.Light);

        text.Count(IsColourful).Should().BeGreaterThan(300);
        field.Should().Equal(text);
    }

    /// <summary>A group's opacity fades the letters and the emoji together.</summary>
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    [InlineData(Target.Vulkan)]
    public void AGroupsOpacity_FadesAnEmoji(Target target)
    {
        var whole = Draw(target, new Text("😀", TypeRole.Heading), TestSettings.Light);
        var faded = Draw(target, new Box(new BoxStyle { Opacity = 0.5f }, new Text("😀", TypeRole.Heading)), TestSettings.Light);

        var ground = whole[0];
        foreach (var (before, after) in whole.Zip(faded))
        {
            var expected = new Color(Mix(before.R, ground.R), Mix(before.G, ground.G), Mix(before.B, ground.B), 255);
            Near(after, expected, 3).Should().BeTrue($"{after} is half of {before} over {ground}");
        }

        static byte Mix(byte from, byte to) => (byte)((from + to) / 2);
    }

    /// <summary>A gradient is painted through every glyph, an emoji's outline too, as `background-clip: text` does it.</summary>
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    [InlineData(Target.Vulkan)]
    public void AGradient_IsPaintedThroughAnEmojisOutline(Target target)
    {
        var blue = new ColorToken(new Color(0, 0, 255, 255));
        var text = new Text("😀", TypeRole.Heading, gradient: Brush.Linear(GradientDirection.ToRight, blue, blue));
        var drawn = Draw(target, text, TestSettings.Light);

        drawn.Count(pixel => pixel is { R: < 40, G: < 40, B: > 200 }).Should().BeGreaterThan(300, "the outline is the gradient's");
        Yellow(drawn).Should().Be(0);
    }

    // ---- Windows ---------------------------------------------------------------------------------------

    [WindowsFact]
    [SupportedOSPlatform("windows")]
    public void OnWindows_AnEmojiKeepsItsColours_AndTheLettersTheirInk()
    {
        using var service = new eQuantic.UI.Native.Shell.Windows.Graphics.DirectWriteTextService();
        TextRaster Draw(string content) =>
            service.Rasterize(content, Body, TypeScale.None, float.PositiveInfinity, 1, Scale, TextAlignment.Start)!;

        Draw("Handgloves").ColorPages.Should().BeNull();
        foreach (var emoji in (string[])["😀", "👍🏽", "👩‍🎤", "❤️", "☀️"])
        {
            var raster = Draw(emoji);
            raster.ColorPages.Should().ContainSingle($"{emoji} is one glyph of colour");
            Colours(raster.ColorPages!.Single()).Should().BeGreaterThan(3, $"{emoji} is drawn in its colours");
            raster.Alpha.Should().OnlyContain(value => value == 0, $"none of {emoji} is left in the ink");
        }

        var (alone, beside) = (Draw("Handgloves "), Draw("Handgloves 😀"));
        beside.ColorPages.Should().ContainSingle();
        alone.Alpha.Sum(value => (long)value).Should().Be(beside.Alpha.Sum(value => (long)value), "the letters weigh what they weigh alone");
    }

    // ---- the harness -----------------------------------------------------------------------------------

    private static CoreTextService Service(Target target)
    {
        Skip.IfNot(OperatingSystem.IsMacOS(), "Core Text draws the emoji.");
        switch (target)
        {
            case Target.Metal: Skip.IfNot(MetalBackend.IsSupported, "No Metal device on this host."); break;
            case Target.Vulkan: Skip.IfNot(VulkanBackend.IsSupported, "No Vulkan loader/device on this host."); break;
        }
        return new CoreTextService();
    }

    private static Color[] Draw(Target target, VisualNode shown, SystemSettings settings)
    {
        var service = Service(target);
        var page = new Column(gap: 0) { Width = SizeValue.Fill, Height = SizeValue.Fill };
        page.Add(new Box(new BoxStyle { Padding = EdgeInsets.All(8) }, shown));
        var host = new PhotonHost(page, PhotonTheme.Instance, settings, Width / Scale, Height / Scale, service)
        {
            TextRasterizer = service,
            RenderScale = Scale,
        };
        return Render(target, Width, Height, builder => host.RenderFrame(builder));
    }

    private static Color[] Render(Target target, int width, int height, Action<DisplayListBuilder> draw)
    {
        var builder = new DisplayListBuilder();
        draw(builder);
        using IRenderBackend backend = target switch
        {
            Target.Metal => new MetalBackend(),
            Target.Vulkan => new VulkanBackend(),
            _ => new ReferenceBackend(),
        };
        using var surface = backend.CreateSurface(width, height);
        backend.Render(builder.Build(), surface);
        var bytes = new byte[width * height * 4];
        surface.ReadPixelsSrgb(bytes);
        return Enumerable.Range(0, width * height)
            .Select(i => new Color(bytes[i * 4], bytes[i * 4 + 1], bytes[i * 4 + 2], bytes[i * 4 + 3])).ToArray();
    }

    private static bool IsYellow(Color pixel) => pixel is { R: > 200, G: > 140, B: < 110 };

    private static int Yellow(Color[] pixels) => pixels.Count(IsYellow);

    private static bool IsColourful(Color pixel) =>
        Math.Max(pixel.R, Math.Max(pixel.G, pixel.B)) - Math.Min(pixel.R, Math.Min(pixel.G, pixel.B)) > 60;

    private static bool Near(Color a, Color b, int by) =>
        Math.Abs(a.R - b.R) <= by && Math.Abs(a.G - b.G) <= by && Math.Abs(a.B - b.B) <= by;

    /// <summary>How many colours the page's solid pixels are, a channel read to its top four bits.</summary>
    private static int Colours(ColorGlyphPage page) => Solid(page).Select(pixel => (pixel.R >> 4, pixel.G >> 4, pixel.B >> 4)).Distinct().Count();

    private static (int R, int G, int B) Average(ColorGlyphPage page)
    {
        var solid = Solid(page);
        return ((int)solid.Average(pixel => pixel.R), (int)solid.Average(pixel => pixel.G), (int)solid.Average(pixel => pixel.B));
    }

    private static List<Color> Solid(ColorGlyphPage page) => Enumerable.Range(0, page.Width * page.Height)
        .Where(i => page.Rgba[i * 4 + 3] > 250)
        .Select(i => new Color(page.Rgba[i * 4], page.Rgba[i * 4 + 1], page.Rgba[i * 4 + 2], 255)).ToList();
}
