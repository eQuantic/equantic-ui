using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// An outer shadow meets its box with no seam (#2482). The shadow is cut under the box and the box's edge pixel is covered
/// only in part, so the two parts of that pixel must add up: what the box does not cover is shadow, whole. Cutting the
/// shadow by the box's coverage and then compositing the box over it takes the same part out twice, and the page shows
/// through a ring between an opaque box and its own shadow, where a browser draws none.
/// </summary>
public class ShadowSeamTests
{
    private const int Scale = 2;
    private const int Width = 80;
    private const int Height = 68;

    private static readonly ColorToken Black = new(Color.Black);

    private static readonly BoxStyle Box = new() { Width = 40, Height = 28, CornerRadius = new CornerRadii(12) };

    /// <summary>The grey of every pixel of a box placed at (20, 20) on white, drawn at a scale of 2.</summary>
    private static byte[] Draw(BoxStyle style)
    {
        var stack = new Stack();
        stack.Add(new Box(new BoxStyle { Width = Width, Height = Height, Background = new ColorToken(Color.White) }));
        stack.Add(new Positioned(new Box(style), top: 20, start: 20));
        var host = new PhotonHost(stack, PhotonTheme.Instance, TestSettings.Light, Width, Height)
        {
            RenderScale = Scale,
            SmoothScroll = false,
        };
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(Width * Scale, Height * Scale);
        backend.Render(builder.Build(), surface);
        var pixels = new byte[Width * Height * Scale * Scale * 4];
        surface.ReadPixelsSrgb(pixels);
        return [.. Enumerable.Range(0, pixels.Length / 4).Select(i => pixels[i * 4])];
    }

    /// <summary>What a pixel the box covers by <paramref name="covered"/> reads, with a black box of alpha
    /// <paramref name="alpha"/> inside a black ring: the box's part is the box over the page, and the rest is the ring,
    /// whole.</summary>
    private static double Met(double covered, double alpha) => covered * (1 - alpha) * 255;

    public static TheoryData<string, BoxStyle, double> Boxes() => new()
    {
        { "an opaque colour", Box with { Background = Black }, 1 },
        { "a colour at a half", Box with { Background = Black.WithOpacity(0.5f) }, 128 / 255.0 },
        { "no fill", Box, 0 },
        { "an opaque gradient", Box with { Background = Brush.Linear(GradientDirection.ToBottom, new GradientStop(Black, 0), new GradientStop(Black, 1)) }, 1 },
        { "an opaque border and no fill", Box with { BorderWidth = 2, BorderColor = Black }, 1 },
    };

    [Theory]
    [MemberData(nameof(Boxes))]
    public void TheBoxAndItsShadow_ShareAnEdgePixel(string what, BoxStyle box, double alpha)
    {
        // The box alone, black and opaque on white, says how much of each pixel it covers.
        var alone = Draw(Box with { Background = Black });
        var drawn = Draw(box with { Shadows = [new ShadowSpec(0, 0, 0, 6, Black)] });

        var edges = Enumerable.Range(0, alone.Length).Where(i => alone[i] is > 8 and < 247).ToList();
        edges.Should().HaveCountGreaterThan(20, "the rounded corners cover pixels in part");

        foreach (var i in edges)
        {
            var covered = 1 - alone[i] / 255.0;
            ((double)drawn[i]).Should().BeApproximately(Met(covered, alpha), 2,
                $"{what}, pixel ({i % (Width * Scale)}, {i / (Width * Scale)}) covered {covered:0.00} by the box");
        }
    }
}
