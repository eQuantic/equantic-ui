using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Metal;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A curve is drawn where it is and at the size it is drawn at (#2430). Photon rasterizes an icon, a vector and a
/// drawing's shapes into a coverage texture and draws it as a quad sampled <c>Nearest</c>, so the picture is right only
/// while one texel is one device pixel. Under a scale, or in a box of a fractional size, a row of texels was repeated or
/// left out, and every edge that crosses the row stepped by a pixel on it. Each case draws a disc and compares every pixel
/// with the ellipse it should be, whose coverage is counted here and not read from a rasterizer.
/// </summary>
public class ADrawingIsRasterizedOnThePixelsItCoversTests(ITestOutputHelper output)
{
    public enum Target { Reference, Metal }

    public enum Shown { Drawing, Vector, Icon }

    private const int Side = 440;

    /// <summary>The disc of a drawing of 200 by 200, half a unit inside its box, from two arcs.</summary>
    private const string Disc = "M 0.5 100 A 99.5 99.5 0 1 1 199.5 100 A 99.5 99.5 0 1 1 0.5 100 Z";

    private static readonly ColorToken Black = new(Color.FromRgb(0, 0, 0));

    private static VisualNode Show(Shown shown, float size) => shown switch
    {
        Shown.Drawing => new Drawing(new VectorDrawing(0, 0, 200, 200,
            [new VectorShape(Disc, VectorPaint.Solid(Color.FromRgb(0, 0, 0)), VectorPaint.None)]), size),
        Shown.Vector => new Vector(new IconGlyph("", Disc, ViewBox: "0 0 200 200"), size, Black),
        _ => new Icon(new IconGlyph("", Disc, ViewBox: "0 0 200 200"), size, Black),
    };

    /// <summary>The ink of the page, a pixel's black as 0 to 1, with the disc in a box of <paramref name="size"/> dp at
    /// (<paramref name="x"/>, <paramref name="y"/>), scaled about its middle.</summary>
    private static float[,] Ink(Target target, VisualNode shown, float size, float x, float y, float scaleX, float scaleY, float device)
    {
        if (target == Target.Metal) Skip.IfNot(OperatingSystem.IsMacOS() && MetalBackend.IsSupported, "No Metal device on this host.");
        var stack = new Stack();
        stack.Add(new Positioned(new Box(new BoxStyle
        {
            Width = size,
            Height = size,
            Transform = scaleX == 1 && scaleY == 1 ? null : Transform2D.Scale(scaleX, scaleY),
        }, shown), top: y, start: x));
        var page = new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill }, stack);
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, Side / device, Side / device)
        {
            IconRasterizer = new PortableIconRasterizer(),
            RenderScale = device,
        };
        host.RenderFrame(new DisplayListBuilder());
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);

        using IRenderBackend backend = target == Target.Metal ? new MetalBackend() : new ReferenceBackend();
        using var surface = backend.CreateSurface(Side, Side);
        backend.Render(builder.Build(), surface);
        var bytes = new byte[Side * Side * 4];
        surface.ReadPixelsSrgb(bytes);
        var ground = bytes[1];
        var ink = new float[Side, Side];
        for (var py = 0; py < Side; py++)
            for (var px = 0; px < Side; px++)
                ink[px, py] = (ground - bytes[(py * Side + px) * 4 + 1]) / (float)ground;
        return ink;
    }

    /// <summary>How much of a pixel the ellipse covers, counted at 256 points of it.</summary>
    private static float Covered(int px, int py, float cx, float cy, float rx, float ry)
    {
        var inside = 0;
        for (var i = 0; i < 16; i++)
        {
            for (var j = 0; j < 16; j++)
            {
                var dx = (px + (i + 0.5f) / 16 - cx) / rx;
                var dy = (py + (j + 0.5f) / 16 - cy) / ry;
                if (dx * dx + dy * dy <= 1) inside++;
            }
        }
        return inside / 256f;
    }

    /// <summary>The ellipse the disc should be, and the pixels that are not: how many differ by more than an eighth, and
    /// the largest difference.</summary>
    private (int Wrong, float Worst) Against(float[,] ink, float cx, float cy, float rx, float ry, string what)
    {
        var (wrong, worst) = (0, 0f);
        for (var py = 0; py < Side; py++)
        {
            for (var px = 0; px < Side; px++)
            {
                var off = MathF.Abs(ink[px, py] - Covered(px, py, cx, cy, rx, ry));
                if (off > 1 / 8f) wrong++;
                worst = MathF.Max(worst, off);
            }
        }
        output.WriteLine($"{what}: {wrong} pixels off by more than an eighth, the worst by {worst:P0}");
        return (wrong, worst);
    }

    public static TheoryData<Target, Shown, float, float, float, float, float, float> Cases()
    {
        var data = new TheoryData<Target, Shown, float, float, float, float, float, float>();
        foreach (var target in new[] { Target.Reference, Target.Metal })
        {
            // A drop that wobbles, as an app drew it: a scale a percent from one, on a whole position and on a fractional one.
            data.Add(target, Shown.Drawing, 316, 40, 50, 1.012f, 0.988f, 1);
            data.Add(target, Shown.Drawing, 316, 40.3f, 50.6f, 1.012f, 0.988f, 1);
            // Nothing around it: a whole box, a whole box on a fractional position, and a box of a fractional size.
            data.Add(target, Shown.Drawing, 316, 40, 50, 1, 1, 1);
            data.Add(target, Shown.Drawing, 316, 40.3f, 50.6f, 1, 1, 1);
            data.Add(target, Shown.Drawing, 150.25f, 20, 25, 1, 1, 2);
            data.Add(target, Shown.Vector, 150.25f, 20, 25, 1, 1, 2);
            // An icon has the sizes of the scale, and a phone at 420 dpi draws 20dp on 52.5 pixels.
            data.Add(target, Shown.Icon, 20, 20, 25, 1, 1, 2.625f);
            // Magnified, and drawn small.
            data.Add(target, Shown.Icon, 24, 40, 50, 1.5f, 1.5f, 2);
            data.Add(target, Shown.Vector, 100, 40, 50, 1.5f, 1.5f, 2);
            data.Add(target, Shown.Drawing, 100, 40, 50, 0.7f, 0.7f, 2);
        }
        return data;
    }

    [SkippableTheory]
    [MemberData(nameof(Cases))]
    public void ACurveIsTheEllipseItShouldBe(Target target, Shown shown, float size, float x, float y, float scaleX, float scaleY, float device)
    {
        var ink = Ink(target, Show(shown, size), size, x, y, scaleX, scaleY, device);

        // With nothing but the device's scale around it, the box stands on whole pixels as every fill does (#1344).
        // Under a scale it stands where the transform puts it.
        var (left, top, right, bottom) = (x * device, y * device, (x + size) * device, (y + size) * device);
        if (scaleX == 1 && scaleY == 1)
            (left, top, right, bottom) = (MathF.Floor(left + 0.5f), MathF.Floor(top + 0.5f), MathF.Floor(right + 0.5f), MathF.Floor(bottom + 0.5f));
        var (cx, cy) = ((left + right) / 2, (top + bottom) / 2);
        var (rx, ry) = ((right - left) / 2 * scaleX * 0.995f, (bottom - top) / 2 * scaleY * 0.995f);

        var (wrong, worst) = Against(ink, cx, cy, rx, ry, $"{target} {shown} {size} at {x},{y} scaled {scaleX},{scaleY} on {device}x");
        wrong.Should().Be(0, "every pixel of the edge is the ellipse's");
        worst.Should().BeLessThan(1 / 8f);
    }

    /// <summary>A shape smaller than its artwork is rasterized where it is and no larger, and lands on the same pixels.</summary>
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    public void AShapeOfALargerArtwork_IsTheEllipseItShouldBe(Target target)
    {
        const string spot = "M 90 70 A 40 40 0 1 1 170 70 A 40 40 0 1 1 90 70 Z";   // about (130, 70), 40 units across its half
        var artwork = new Drawing(new VectorDrawing(0, 0, 200, 200,
            [new VectorShape(spot, VectorPaint.Solid(Color.FromRgb(0, 0, 0)), VectorPaint.None)]), 316);
        var ink = Ink(target, artwork, 316, 40.3f, 50.6f, 1.012f, 0.988f, 1);

        var unit = 316 / 200f;
        var (cx, cy) = (40.3f + 158 + 30 * unit * 1.012f, 50.6f + 158 - 30 * unit * 0.988f);
        var (wrong, _) = Against(ink, cx, cy, 40 * unit * 1.012f, 40 * unit * 0.988f, $"{target} a spot of a larger artwork");
        wrong.Should().Be(0);
    }

    /// <summary>Ink past the viewBox ends where the box does, on a fraction of a pixel too: a border that grows with its
    /// scale grows smoothly.</summary>
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    public void InkPastTheViewBox_EndsWithTheBox(Target target)
    {
        var artwork = new Drawing(new VectorDrawing(0, 0, 200, 200,
            [new VectorShape("M-50 -50H250V250H-50Z", VectorPaint.Solid(Color.FromRgb(0, 0, 0)), VectorPaint.None)]), 300);
        // From 40 to 340 about 190, a thousandth larger: 0.15 of a pixel past each side.
        var ink = Ink(target, artwork, 300, 40, 50, 1.001f, 1.001f, 1);

        output.WriteLine($"{target}: {ink[38, 200]:F2} {ink[39, 200]:F2} {ink[40, 200]:F2}, {ink[339, 200]:F2} {ink[340, 200]:F2}, {ink[39, 49]:F2}");
        ink[38, 200].Should().Be(0);
        ink[39, 200].Should().BeApproximately(0.15f, 0.03f);
        ink[40, 200].Should().BeApproximately(1, 0.01f);
        ink[340, 200].Should().BeApproximately(0.15f, 0.03f);
        ink[39, 49].Should().BeApproximately(0.0225f, 0.02f);
    }
}
