using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A dotted side up to 3 wide is Chrome's pixel for pixel (#712, design D5): its dots stay one width apart on the pixel
/// grid, and what the length leaves is taken at its ends. Each row is the top side of a box as Chromium 145 drew it on
/// Linux at one device pixel a unit, read on 2026-12-26 along the middle of its width: <c>#</c> a dark pixel,
/// <c>.</c> a light one. A grey pixel, a dot off the grid, matches neither.
/// </summary>
public class AThinDottedSideEndsAsChromeDrawsItTests
{
    [Theory]
    [InlineData(1, 40, "##.#.#.#.#.#.#.#.#.#.#.#.#.#.#.#.#.#.#.#")]
    [InlineData(1, 41, "#.#.#.#.#.#.#.#.#.#.#.#.#.#.#.#.#.#.#.#.#")]
    [InlineData(2, 40, "##.##..##..##..##..##..##..##..##..##.##")]
    [InlineData(2, 41, "##.##..##..##..##..##..##..##..##..##..##")]
    [InlineData(2, 42, "##..##..##..##..##..##..##..##..##..##..##")]
    [InlineData(2, 43, "##...##..##..##..##..##..##..##..##..##..##")]
    [InlineData(3, 40, "###....###...###...###...###...###...###")]
    [InlineData(3, 41, "###....###...###...###...###...###....###")]
    [InlineData(3, 42, "####...###...###...###...###...###....####")]
    [InlineData(3, 43, "###..###...###...###...###...###...###..###")]
    [InlineData(3, 44, "###..###...###...###...###...###...###...###")]
    [InlineData(3, 45, "###...###...###...###...###...###...###...###")]
    public void TheTopSide(int width, int length, string chrome)
    {
        var box = new Box(new BoxStyle { Width = length, Height = 30, Border = new Border(width, new ColorToken(Color.Black), BorderLine.Dotted) });
        var stack = new Stack();
        stack.Add(new Positioned(box, top: 10, start: 10));
        var host = new PhotonHost(stack, PhotonTheme.Instance, TestSettings.Light, 70, 50) { SmoothScroll = false };
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(70, 50);
        backend.Render(builder.Build(), surface);
        var pixels = new byte[70 * 50 * 4];
        surface.ReadPixelsSrgb(pixels);

        var row = new string(Enumerable.Range(0, length).Select(x =>
        {
            var value = pixels[((10 + width / 2) * 70 + 10 + x) * 4];
            return value < 64 ? '#' : value > 192 ? '.' : '+';
        }).ToArray());

        row.Should().Be(chrome);
    }
}
