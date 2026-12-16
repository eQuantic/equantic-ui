using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Metal;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Shell.Apple;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A text under a scale is as sharp as the same text set at the scaled size (#2342). Photon rasterizes a text into a
/// coverage texture and draws it as a quad sampled <c>Nearest</c>, which is right while a texel maps to one device pixel.
/// A scale around the text grows the quad, so a raster made at the device scale was magnified, and a title scaled 1.5,
/// as a collapsing header's is at rest, was drawn with stepped edges. Skia rasterizes a glyph at the scale it is drawn
/// at, and so does the browser. Each case draws the text both ways on a backend and compares the two pictures.
/// </summary>
public class AScaledTextIsRasterizedAtItsDrawnScaleTests(ITestOutputHelper output)
{
    public enum Target { Reference, Metal }

    private const float DeviceScale = 2f;
    private const int Width = 800;
    private const int Height = 240;

    /// <summary>A face with curves and no optical sizes, so a size and a scale of the same pixels set the same shapes.</summary>
    private static readonly FontFamily Georgia = new("Georgia");

    private static TypeStyle Style(float size) => new(size, size * 1.3f, FontWeight.Regular, 0, 1f) { Family = Georgia };

    private const string Words = "Field guide";

    private static Text Shown(float size) =>
        new(Words, color: new ColorToken(Color.FromRgb(0, 0, 0))) { StyleOverride = Style(size) };

    /// <summary>The same words as a rich text, the first run bold: each run is a raster of its own.</summary>
    private static Text ShownRich(float size) =>
        new(Words, color: new ColorToken(Color.FromRgb(0, 0, 0)))
        {
            StyleOverride = Style(size),
            Spans = [new TextRun("Field ") { Weight = FontWeight.Bold }, new TextRun("guide")],
        };

    /// <summary>The coverage of the ink the tree draws on the page, cropped to it: 0 where the page shows, 255 where black
    /// is.</summary>
    private static byte[,] Ink(Target target, VisualNode tree)
    {
        Skip.IfNot(OperatingSystem.IsMacOS(), "Core Text sets the words.");
        if (target == Target.Metal) Skip.IfNot(MetalBackend.IsSupported, "No Metal device on this host.");
        var host = new PhotonHost(tree, PhotonTheme.Instance, ThemeMode.Light, Width / DeviceScale, Height / DeviceScale,
            new CoreTextService())
        {
            TextRasterizer = new CoreTextService(),
            RenderScale = DeviceScale,
        };
        host.RenderFrame(new DisplayListBuilder());
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);

        using IRenderBackend backend = target == Target.Metal ? new MetalBackend() : new ReferenceBackend();
        using var surface = backend.CreateSurface(Width, Height);
        backend.Render(builder.Build(), surface);
        var bytes = new byte[Width * Height * 4];
        surface.ReadPixelsSrgb(bytes);

        // The ground is the page's own colour, read at a corner the words never reach; the words are black on it.
        var ground = bytes[(Width * (Height - 1)) * 4 + 1];
        var coverage = new byte[Width, Height];
        int left = Width, top = Height, right = -1, bottom = -1;
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                var g = bytes[(y * Width + x) * 4 + 1];
                var c = (byte)Math.Clamp((ground - g) * 255 / Math.Max(1, (int)ground), 0, 255);
                coverage[x, y] = c;
                if (c <= 8) continue;
                left = Math.Min(left, x);
                top = Math.Min(top, y);
                right = Math.Max(right, x);
                bottom = Math.Max(bottom, y);
            }
        }
        right.Should().BeGreaterThan(left, "the text draws ink");
        var crop = new byte[right - left + 1, bottom - top + 1];
        for (var y = top; y <= bottom; y++)
            for (var x = left; x <= right; x++)
                crop[x - left, y - top] = coverage[x, y];
        return crop;
    }

    /// <summary>The words scaled 1.5 by a transform around them, from 20dp, with room around them to grow into: a scale
    /// grows a box about its middle.</summary>
    private static VisualNode Scaled(Func<float, Text> shown)
    {
        var page = new Column(gap: 0) { Width = SizeValue.Fill, Height = SizeValue.Fill };
        // In a row, so the scaled box hugs its words: stretched across the page, it would grow about the page's middle.
        var row = new Row(gap: 0);
        row.Add(new Box(new BoxStyle { Transform = Transform2D.Scale(1.5f) }, shown(20)));
        page.Add(new Box(new BoxStyle { Padding = EdgeInsets.All(60) }, row));
        return page;
    }

    /// <summary>The same words set at 30dp, with nothing around them.</summary>
    private static VisualNode Set(Func<float, Text> shown)
    {
        var page = new Column(gap: 0) { Width = SizeValue.Fill, Height = SizeValue.Fill };
        page.Add(new Box(new BoxStyle { Padding = EdgeInsets.All(60) }, shown(30)));
        return page;
    }

    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    public void ATextUnderAScale_IsDrawnAsTheSameTextSetAtTheScaledSize(Target target) =>
        DrawnAlike(target, Shown, closeTo: 2);

    /// <summary>
    /// A rich text's runs, each a raster of its own, are rasterized at the scale they are drawn at too. Each run stands
    /// where the advances before it, measured at its own size, put it, and layout rounds an advance: the runs set at 30dp
    /// and those set at 20dp and scaled 1.5 sit up to a device pixel apart, measured at a mean of 7.8 of 255. Their edges
    /// are what a magnified raster changes, half again as many partly covered pixels, and that is what tells the two.
    /// </summary>
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    public void ARichTextUnderAScale_IsDrawnAsTheSameRunsSetAtTheScaledSize(Target target) =>
        DrawnAlike(target, ShownRich, closeTo: 12);

    /// <summary>Draws the words <paramref name="shown"/> builds scaled and set, and holds the two pictures to a mean
    /// difference under <paramref name="closeTo"/> and to edges as wide.</summary>
    private void DrawnAlike(Target target, Func<float, Text> shown, double closeTo)
    {
        var scaled = Ink(target, Scaled(shown));
        var set = Ink(target, Set(shown));

        var width = Math.Min(scaled.GetLength(0), set.GetLength(0));
        var height = Math.Min(scaled.GetLength(1), set.GetLength(1));
        Math.Abs(scaled.GetLength(0) - set.GetLength(0)).Should().BeLessThanOrEqualTo(2, "the two set the words as wide");
        Math.Abs(scaled.GetLength(1) - set.GetLength(1)).Should().BeLessThanOrEqualTo(2, "and as tall");

        // Over the ink both draw, how far the scaled picture's coverage is from the set one's, on average, and how many
        // of its pixels are partly covered: a magnified raster repeats its edge pixels, half again as many on main.
        long difference = 0;
        int partly = 0, partlySet = 0;
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                difference += Math.Abs(scaled[x, y] - set[x, y]);
                if (scaled[x, y] is > 16 and < 240) partly++;
                if (set[x, y] is > 16 and < 240) partlySet++;
            }
        }
        var mean = (double)difference / (width * height);
        output.WriteLine($"{target}: {scaled.GetLength(0)}x{scaled.GetLength(1)} against {set.GetLength(0)}x{set.GetLength(1)}, "
            + $"mean difference {mean:F2}/255, partly covered {partly} against {partlySet}");

        // Measured: 0.00 for a plain text with the raster made at the drawn scale and 7.8 for the rich one, and about 21
        // on both backends with it magnified, whose edges are half again as many: 1.56 times the set words' for the runs.
        mean.Should().BeLessThan(closeTo, "the scaled words are rasterized at the scale they are drawn at, as the set ones are");
        ((double)partly / partlySet).Should().BeInRange(0.9, 1.1, "their edges are as wide as the set words' edges");
    }
}
