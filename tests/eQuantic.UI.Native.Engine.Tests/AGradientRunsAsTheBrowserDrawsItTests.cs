using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Metal;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Engine.Vulkan;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A box's gradient on Photon, against the browser's own pixels for the CSS the web realizer writes for
/// the same box (#1955, #1956). The oracle was measured in Chromium 156: each CSS gradient drawn into a
/// canvas through an SVG image and read back with <c>getImageData</c>: over white for the opaque corner
/// gradients, and over nothing for the translucent stops, whose colour and alpha a blend would change.
/// <list type="bullet">
/// <item>A corner's gradient line runs through the other two corners at its middle (CSS's "magic
/// corners"), where Photon ran it corner to corner: on a box that is not square, the top-right corner sat
/// 73.5% of the way along.</item>
/// <item>The stops mix premultiplied, where Photon mixed them straight: red into transparent read
/// (128, 0, 0, 128) at its middle, where the browser keeps red, (255, 0, 0, 127).</item>
/// <item>A line at an angle, with any number of stops, which the handoff's A1 Box asks for and only the
/// four sides and corners could say before #2528.</item>
/// </list>
/// Each case runs on the Reference backend, and on Metal and Vulkan where the host has them, so the
/// shader and the CPU are held to the same pixels.
/// </summary>
public class AGradientRunsAsTheBrowserDrawsItTests
{
    private const int Tolerance = 2;

    private static readonly ColorToken Black = new(Color.Black);
    private static readonly ColorToken White = new(Color.White);

    public enum Target { Reference, Metal, Vulkan }

    // `linear-gradient(to bottom right, black, white)`, measured in Chromium 156.
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    [InlineData(Target.Vulkan)]
    public void ToBottomRight_OnAWideBox_PutsItsMiddleThroughTheOtherTwoCorners(Target target)
    {
        var pixels = Draw(target, 400, 240, Brush.Linear(GradientDirection.ToBottomRight, Black, White));

        Gray(pixels, 400, 0, 0).Should().BeInRange(0, Tolerance, "the top-left corner is the first stop");
        Gray(pixels, 400, 399, 0).Should().BeInRange(127 - Tolerance, 127 + Tolerance,
            "the browser reads 127 at the top-right corner: the middle of the line runs through it");
        Gray(pixels, 400, 0, 239).Should().BeInRange(128 - Tolerance, 128 + Tolerance, "and 128 at the bottom-left one");
        Gray(pixels, 400, 200, 120).Should().BeInRange(127 - Tolerance, 127 + Tolerance, "and 127 at the centre");
        Gray(pixels, 400, 300, 0).Should().BeInRange(96 - Tolerance, 96 + Tolerance, "and 96 at (300, 0)");
        Gray(pixels, 400, 399, 239).Should().BeInRange(255 - Tolerance, 255, "the bottom-right corner is the last stop");
    }

    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    [InlineData(Target.Vulkan)]
    public void ToBottomRight_OnATallBox_PutsItsMiddleThroughTheOtherTwoCorners(Target target)
    {
        var pixels = Draw(target, 240, 400, Brush.Linear(GradientDirection.ToBottomRight, Black, White));

        Gray(pixels, 240, 239, 0).Should().BeInRange(127 - Tolerance, 127 + Tolerance, "the browser reads 127 at the top-right corner");
        Gray(pixels, 240, 0, 399).Should().BeInRange(128 - Tolerance, 128 + Tolerance, "and 128 at the bottom-left one");
        Gray(pixels, 240, 0, 300).Should().BeInRange(96 - Tolerance, 96 + Tolerance, "and 96 at (0, 300)");
    }

    // `linear-gradient(to bottom left, black, white)`, measured in Chromium 156.
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    [InlineData(Target.Vulkan)]
    public void ToBottomLeft_OnAWideBox_IsTheSameLineMirrored(Target target)
    {
        var pixels = Draw(target, 400, 240, Brush.Linear(GradientDirection.ToBottomLeft, Black, White));

        Gray(pixels, 400, 399, 0).Should().BeInRange(0, Tolerance, "the top-right corner is the first stop");
        Gray(pixels, 400, 0, 0).Should().BeInRange(127 - Tolerance, 127 + Tolerance, "the browser reads 127 at the top-left corner");
        Gray(pixels, 400, 399, 239).Should().BeInRange(128 - Tolerance, 128 + Tolerance, "and 128 at the bottom-right one");
        Gray(pixels, 400, 100, 0).Should().BeInRange(95 - Tolerance, 95 + Tolerance, "and 95 at (100, 0)");
        Gray(pixels, 400, 0, 239).Should().BeInRange(255 - Tolerance, 255, "the bottom-left corner is the last stop");
    }

    // `linear-gradient(to right, red, transparent)` over nothing, measured in Chromium 156. Over nothing, so
    // the readback is the gradient's own straight colour and alpha.
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    [InlineData(Target.Vulkan)]
    public void AColourIntoTransparent_KeepsItsColour_AsTheBrowserMixesIt(Target target)
    {
        var pixels = DrawAlone(target, 201, 4, Brush.Linear(GradientDirection.ToRight,
            new ColorToken(Color.FromRgb(255, 0, 0)), new ColorToken(Color.Transparent)));

        Near(Straight(pixels, 201, 50, 1), (255, 0, 0, 191), "red at three quarters of its alpha");
        Near(Straight(pixels, 201, 100, 1), (255, 0, 0, 127),
            "red at half its alpha, where a straight mix towards transparent black reads (128, 0, 0, 128)");
        Near(Straight(pixels, 201, 150, 1), (255, 0, 0, 64), "red at a quarter of its alpha");
    }

    // `linear-gradient(to right, rgba(0, 0, 255, 0.5), rgb(255, 0, 0))` over nothing, measured in Chromium 156.
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    [InlineData(Target.Vulkan)]
    public void AHalfTransparentStopBesideAnOpaqueOne_WeighsByItsAlpha(Target target)
    {
        var pixels = DrawAlone(target, 201, 4, Brush.Linear(GradientDirection.ToRight,
            new ColorToken(new Color(0, 0, 255, 128)), new ColorToken(Color.FromRgb(255, 0, 0))));

        Near(Straight(pixels, 201, 100, 1), (170, 0, 85, 192),
            "the browser weighs blue by its half alpha, where a straight mix reads (128, 0, 128, 191)");
    }

    /// <summary>
    /// A box's glow is a CSS <c>radial-gradient</c> on the web, which mixes its stops as a linear one does, so
    /// red fading into transparent keeps its colour along the radius over nothing: half its alpha halfway out, a
    /// quarter of it three quarters out. The radial path reads the paint's mix as the linear one does, on the
    /// CPU and in the shader.
    /// </summary>
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    [InlineData(Target.Vulkan)]
    public void ABoxGlowIntoTransparent_KeepsItsColour(Target target)
    {
        var glow = Brush.Radial(new Point(0, 0.5f), RadialExtent.Dp(200, 200),
            new ColorToken(Color.FromRgb(255, 0, 0)), new ColorToken(Color.Transparent));
        var pixels = DrawAlone(target, 200, 20, new BoxStyle { Background = glow }, PaintKind.RadialGradient);

        Near(Straight(pixels, 200, 50, 10), (255, 0, 0, 191), "red at three quarters of its alpha, a quarter out");
        Near(Straight(pixels, 200, 100, 10), (255, 0, 0, 127),
            "red at half its alpha halfway out, where a straight mix towards transparent black reads (128, 0, 0, 128)");
        Near(Straight(pixels, 200, 150, 10), (255, 0, 0, 64), "red at a quarter of its alpha, three quarters out");
    }

    // `linear-gradient(30deg, #f00, #ff0 20%, #0f0 50%, #00f 80%, #000)` on 400 by 240, measured in Chromium 159
    // (#2528): a list of stops the paint does not hold, read from the stop table.
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    [InlineData(Target.Vulkan)]
    public void FiveStopsOnAnAngle_AreEachDrawnWhereTheBrowserDrawsThem(Target target)
    {
        var pixels = Draw(target, 400, 240, Brush.Linear(GradientLine.Angle(30), Rgb(255, 0, 0),
            new GradientStop(Rgb(255, 255, 0), 0.2f), new GradientStop(Rgb(0, 255, 0), 0.5f),
            new GradientStop(Rgb(0, 0, 255), 0.8f), Black));

        Reads(pixels, 400, 0, 239, (255, 2, 0), "the bottom-left corner");
        Reads(pixels, 400, 200, 120, (0, 255, 0), "the centre");
        Reads(pixels, 400, 100, 200, (249, 255, 0), "near the second stop");
        Reads(pixels, 400, 300, 40, (0, 7, 248), "near the fourth");
    }

    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    [InlineData(Target.Vulkan)]
    public void TwoStopsAtOneOffset_AreAHardStep(Target target)
    {
        var pixels = Draw(target, 400, 8, Brush.Linear(GradientDirection.ToRight,
            new GradientStop(Rgb(255, 0, 0), 0), new GradientStop(Rgb(255, 0, 0), 0.5f),
            new GradientStop(Rgb(0, 0, 255), 0.5f), new GradientStop(Rgb(0, 0, 255), 1)));

        Reads(pixels, 400, 199, 4, (255, 0, 0), "the pixel before the middle is still the first colour");
        Reads(pixels, 400, 200, 4, (0, 0, 255), "and the pixel at it the second, with nothing between");
    }

    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    [InlineData(Target.Vulkan)]
    public void AThousandHardSteps_AreAThousandBandsInOneFill(Target target)
    {
        var stops = Enumerable.Range(0, 1000).SelectMany(band =>
        {
            var colour = band % 2 == 0 ? Black : White;
            return new[] { new GradientStop(colour, band / 1000f), new GradientStop(colour, (band + 1) / 1000f) };
        }).ToArray();

        var pixels = Draw(target, 2000, 4, Brush.Linear(GradientDirection.ToRight, stops));

        var wrong = Enumerable.Range(0, 2000)
            .Where(x => Math.Abs(Gray(pixels, 2000, x, 2) - (x / 2 % 2 == 0 ? 0 : 255)) > Tolerance)
            .ToList();
        wrong.Should().BeEmpty("each band is two pixels of its own colour");
    }

    // `linear-gradient(to right, #f00, transparent, #00f)` over white, measured in Chromium 159.
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    [InlineData(Target.Vulkan)]
    public void ThreeStopsThroughTransparent_KeepEachColour(Target target)
    {
        var pixels = Draw(target, 400, 4, Brush.Linear(GradientDirection.ToRight,
            Rgb(255, 0, 0), new ColorToken(Color.Transparent), Rgb(0, 0, 255)));

        Reads(pixels, 400, 100, 2, (255, 128, 128), "a quarter of the way: red at half its alpha");
        Reads(pixels, 400, 300, 2, (127, 127, 255), "three quarters: blue at half its alpha");
    }

    // 50% red over black to white, two CSS background layers, measured in Chromium 159.
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    [InlineData(Target.Vulkan)]
    public void AColourOverAGradient_IsPaintedOverIt(Target target)
    {
        var pixels = Draw(target, 400, 4, Brush.Layered(Brush.Linear(GradientDirection.ToRight, Black, White),
            new ColorToken(new Color(255, 0, 0, 128))));

        Reads(pixels, 400, 0, 2, (128, 0, 0), "half red over the first stop");
        Reads(pixels, 400, 399, 2, (255, 127, 127), "and over the last");
    }

    // A transparent 20 dp border over `linear-gradient(to right, #000, #fff)` with `background-origin: border-box`,
    // measured in Chrome 159: with CSS's default origin the gradient started again under the border.
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    [InlineData(Target.Vulkan)]
    public void AGradientUnderABorder_RunsFromEdgeToEdge(Target target)
    {
        var pixels = Render(target, 200, 60, Frame(200, 60, new BoxStyle
        {
            Background = Brush.Linear(GradientDirection.ToRight, Black, White),
            BorderWidth = 20,
            BorderColor = new ColorToken(Color.Transparent),
        }));

        Gray(pixels, 200, 5, 30).Should().BeInRange(7 - Tolerance, 7 + Tolerance, "under the left border");
        Gray(pixels, 200, 195, 30).Should().BeInRange(250 - Tolerance, 250 + Tolerance, "under the right one");
    }

    // A half-black 4 dp border over a red fill: under the border lies the page or the fill, as the fill's clip says.
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    [InlineData(Target.Vulkan)]
    public void AFillStopsWhereItsClipSays_UnderATranslucentBorder(Target target)
    {
        byte[] Bordered(BoxArea clip) => Render(target, 40, 40, Frame(40, 40, new BoxStyle
        {
            Background = new SolidBrush(Rgb(255, 0, 0)) { ClipTo = clip },
            BorderWidth = 4,
            BorderColor = new ColorToken(new Color(0, 0, 0, 128)),
        }));

        Reads(Bordered(BoxArea.Padding), 40, 1, 20, (127, 127, 127), "the border over the page");
        Reads(Bordered(BoxArea.Border), 40, 1, 20, (127, 0, 0), "the border over the fill");
    }

    // `radial-gradient(circle closest-side at 25% 50%, #000, #fff)` on 400 by 240, measured in Chromium 159.
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    [InlineData(Target.Vulkan)]
    public void ACircleToTheClosestSide_HasTheRadiusOfThatDistance(Target target)
    {
        var pixels = Draw(target, 400, 240,
            Brush.Radial(new Point(0.25f, 0.5f), RadialExtent.ClosestSideCircle, Black, White));

        Gray(pixels, 400, 150, 120).Should().BeInRange(128 - Tolerance, 128 + Tolerance, "50 dp to its right");
        Gray(pixels, 400, 100, 170).Should().BeInRange(128 - Tolerance, 128 + Tolerance, "and 50 dp below it");
        Gray(pixels, 400, 199, 120).Should().BeInRange(254 - Tolerance, 255, "and at 100 dp the last stop");
    }

    // A line between two corners keeps a colour constant ACROSS it, which a side or corner keyword does not
    // (CSS's `to bottom right` reads 127 at these corners). Chromium 159 reads the same from an SVG paint server.
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    [InlineData(Target.Vulkan)]
    public void BetweenTwoCorners_TheColourIsConstantAcrossTheLine(Target target)
    {
        var line = GradientLine.Between(new Point(0, 0), new Point(1, 1));

        var wide = Draw(target, 400, 240, Brush.Linear(line, Black, White));
        Gray(wide, 400, 399, 0).Should().BeInRange(188 - Tolerance, 188 + Tolerance, "the wide box's top-right corner");

        var tall = Draw(target, 240, 400, Brush.Linear(line, Black, White));
        Gray(tall, 240, 239, 0).Should().BeInRange(68 - Tolerance, 68 + Tolerance, "the tall box's top-right corner");
        Gray(tall, 240, 0, 399).Should().BeInRange(187 - Tolerance, 187 + Tolerance, "and its bottom-left one");
    }

    /// <summary>
    /// An artwork's runs are SVG paint servers on the web, and the browser mixes those straight: an SVG
    /// <c>linearGradient</c> from red into transparent black reads (129, 0, 0, 127) at its middle over nothing,
    /// in Chromium 156. So the artwork's paint keeps the straight mix.
    /// </summary>
    [Fact]
    public void AnArtworksRun_MixesStraight_AsTheBrowserMixesAnSvgOne()
    {
        var run = new VectorGradient(0, 0, 1, 0, 0, false,
            [new VectorStop(0, Color.FromRgb(255, 0, 0)), new VectorStop(1, new Color(0, 0, 0, 0))]);
        var shape = new VectorShape("M0 0 H100 V10 H0 Z", VectorPaint.Gradients(VectorPaintKind.LinearGradient, run));
        var artwork = new VectorDrawing(0, 0, 100, 10, [shape]);

        var paint = new ArtworkPaint(artwork, new Rect(0, 0, 100, 10)).For(shape, shape.Fill, Color.Black);

        paint.Interpolation.Should().Be(GradientInterpolation.Straight);
        var middle = paint.ColorAt(new Point(50, 5));
        Near((middle.R, middle.G, middle.B, middle.A), (129, 0, 0, 127), "the browser's SVG mix, straight");
    }

    private static DisplayList Frame(int width, int height, Brush gradient) =>
        Frame(width, height, new BoxStyle { Background = gradient });

    private static DisplayList Frame(int width, int height, BoxStyle style)
    {
        var page = new Box(new BoxStyle { Background = White },
            new Box(style with { Width = width, Height = height }));
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, width, height) { SmoothScroll = false };
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        return builder.Build();
    }

    private static byte[] Draw(Target target, int width, int height, Brush gradient) =>
        Render(target, width, height, Frame(width, height, gradient));

    private static byte[] Render(Target target, int width, int height, DisplayList list)
    {
        switch (target)
        {
            case Target.Metal: Skip.IfNot(MetalBackend.IsSupported, "No Metal device on this host."); break;
            case Target.Vulkan: Skip.IfNot(VulkanBackend.IsSupported, "No Vulkan loader/device on this host."); break;
        }
        using IRenderBackend backend = target switch
        {
            Target.Metal => new MetalBackend(),
            Target.Vulkan => new VulkanBackend(),
            _ => new ReferenceBackend(),
        };
        using var surface = backend.CreateSurface(width, height);
        backend.Render(list, surface);
        var pixels = new byte[width * height * 4];
        surface.ReadPixelsSrgb(pixels);
        return pixels;
    }

    /// <summary>
    /// A text's gradient is a CSS gradient on the web too (<c>background-clip: text</c>), so its paint takes the
    /// same line across the text's box and the same premultiplied mix. The text's box is not square, so a
    /// corner-to-corner line would put the top-right corner far from the middle.
    /// </summary>
    [Fact]
    public void AText_TakesTheSameLineAndTheSameMix()
    {
        var text = new Text("A gradient headline",
            gradient: Brush.Linear(GradientDirection.ToBottomRight, Black, new ColorToken(Color.Transparent)));
        var host = new PhotonHost(text, PhotonTheme.Instance, TestSettings.Light, 480, 120)
        {
            TextRasterizer = new FixedWidthRasterizer(),
            SmoothScroll = false,
        };
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        var glyphs = builder.Build().Commands.ToArray().Single(c => c.Kind == DrawCommandKind.Texture);

        var paint = glyphs.Paint;
        paint.Interpolation.Should().Be(GradientInterpolation.Premultiplied);
        var box = glyphs.Shape.Rect;
        box.Width.Should().NotBe(box.Height, "a square box would not tell the two lines apart");
        var axis = paint.GradientEnd - paint.GradientStart;
        var topRight = new Point(box.Right, box.Y) - paint.GradientStart;
        (topRight.Dot(axis) / axis.Dot(axis)).Should().BeApproximately(0.5f, 1e-4f,
            "the middle of the line passes through the top-right corner, as CSS's magic corners put it");
    }

    /// <summary>
    /// The realizer's own gradient command for the box, drawn alone on a surface of nothing, so what reads
    /// back is the paint's colour and alpha and no blend with anything under it.
    /// </summary>
    private static byte[] DrawAlone(Target target, int width, int height, Brush gradient) =>
        DrawAlone(target, width, height, new BoxStyle { Background = gradient }, PaintKind.LinearGradient);

    private static byte[] DrawAlone(Target target, int width, int height, BoxStyle style, PaintKind kind)
    {
        var fade = Frame(width, height, style).Commands.ToArray()
            .Single(c => c.Paint.Kind == kind);
        var alone = new DisplayListBuilder();
        alone.Replay(fade, Matrix2D.Identity);
        return Render(target, width, height, alone.Build());
    }

    private static (int R, int G, int B, int A) Straight(byte[] pixels, int width, int x, int y)
    {
        var i = (y * width + x) * 4;
        return (pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]);
    }

    private static void Near((int R, int G, int B, int A) actual, (int R, int G, int B, int A) browser, string because)
    {
        Math.Abs(actual.R - browser.R).Should().BeLessThanOrEqualTo(Tolerance, $"{because} (R, read {actual})");
        Math.Abs(actual.G - browser.G).Should().BeLessThanOrEqualTo(Tolerance, $"{because} (G, read {actual})");
        Math.Abs(actual.B - browser.B).Should().BeLessThanOrEqualTo(Tolerance, $"{because} (B, read {actual})");
        Math.Abs(actual.A - browser.A).Should().BeLessThanOrEqualTo(Tolerance, $"{because} (A, read {actual})");
    }

    private static (int R, int G, int B) Pixel(byte[] pixels, int width, int x, int y)
    {
        var i = (y * width + x) * 4;
        pixels[i + 3].Should().Be(255, "the page under the gradient is opaque white");
        return (pixels[i], pixels[i + 1], pixels[i + 2]);
    }

    private static int Gray(byte[] pixels, int width, int x, int y) => Pixel(pixels, width, x, y).G;

    private static ColorToken Rgb(byte r, byte g, byte b) => new(Color.FromRgb(r, g, b));

    private static void Reads(byte[] pixels, int width, int x, int y, (int R, int G, int B) browser, string where)
    {
        var (r, g, b) = Pixel(pixels, width, x, y);
        Near((r, g, b, 255), (browser.R, browser.G, browser.B, 255), where);
    }

}
