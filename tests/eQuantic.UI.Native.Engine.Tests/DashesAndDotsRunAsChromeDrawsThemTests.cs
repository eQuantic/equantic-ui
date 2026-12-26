using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A dashed or dotted side on Photon runs as Chrome's does (#712, design D5): along the top side of a 200 by 60 box, at
/// one device pixel a unit, each dash and gap is within a pixel of the length read from a screenshot of Chromium 145, and
/// the side begins and ends on a dash. A dotted side of 1 is not here: Chrome keeps its dots one pixel apart and takes
/// the remainder at an end, where D5 lets the gaps give, 1.01 on this side, so Photon's dots drift across the pixel
/// grid and read as a grey stretch at its middle (design D5, open).
/// </summary>
public class DashesAndDotsRunAsChromeDrawsThemTests
{
    [Theory]
    [InlineData(BorderLine.Dashed, 1, 1, 3, 2)]
    [InlineData(BorderLine.Dashed, 2, 1, 6, 4)]
    [InlineData(BorderLine.Dashed, 3, 1, 6, 3)]
    [InlineData(BorderLine.Dotted, 2, 1, 2, 2)]
    [InlineData(BorderLine.Dotted, 3, 1, 3, 3)]
    // At scale 2 the rule is picked by the device pixels, as Chrome picks it: 2 wide is 4 pixels, two widths and one.
    [InlineData(BorderLine.Dashed, 1, 2, 6, 4)]
    [InlineData(BorderLine.Dashed, 2, 2, 8, 4)]
    public void TheTopSide(BorderLine line, int width, int scale, int dash, int gap)
    {
        var box = new Box(new BoxStyle { Width = 200, Height = 60, Border = new Border(width, new ColorToken(Color.Black), line) });
        var stack = new Stack();
        stack.Add(new Positioned(box, top: 10, start: 10));
        var host = new PhotonHost(stack, PhotonTheme.Instance, TestSettings.Light, 220, 80) { RenderScale = scale, SmoothScroll = false };
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(220 * scale, 80 * scale);
        backend.Render(builder.Build(), surface);
        var pixels = new byte[220 * 80 * 4 * scale * scale];
        surface.ReadPixelsSrgb(pixels);

        // Read as Chrome's screenshot was: along the middle of the side every tenth of a pixel, the darkness of the two by
        // two pixels around the point.
        double Coverage(int x, int y) => 1 - pixels[(y * 220 * scale + x) * 4] / 255.0;
        bool DarkAt(double x, double y)
        {
            var (fx, fy) = (x - 0.5, y - 0.5);
            var (ix, iy) = ((int)Math.Floor(fx), (int)Math.Floor(fy));
            var (tx, ty) = (fx - ix, fy - iy);
            return Coverage(ix, iy) * (1 - tx) * (1 - ty) + Coverage(ix + 1, iy) * tx * (1 - ty)
                + Coverage(ix, iy + 1) * (1 - tx) * ty + Coverage(ix + 1, iy + 1) * tx * ty > 0.5;
        }

        var runs = new List<(bool Dark, double Length)>();
        var half = width * scale / 2.0;
        for (var at = 0.05; at < (200 - width) * scale; at += 0.1)
        {
            var dark = DarkAt(10 * scale + half + at, 10 * scale + half);
            if (runs.Count > 0 && runs[^1].Dark == dark) runs[^1] = (dark, runs[^1].Length + 0.1);
            else runs.Add((dark, 0.1));
        }

        runs[0].Dark.Should().BeTrue("the side begins on a dash");
        runs[^1].Dark.Should().BeTrue("and ends on one");
        runs.Count.Should().BeGreaterThan(20);
        foreach (var (dark, length) in runs.Skip(1).SkipLast(1))
            length.Should().BeInRange((dark ? dash : gap) - 1.05, (dark ? dash : gap) + 1.05, dark ? "a dash" : "a gap");
        runs.Skip(1).SkipLast(1).Where(r => r.Dark).Average(r => r.Length).Should().BeApproximately(dash, 0.5, "the dashes");
        runs.Skip(1).SkipLast(1).Where(r => !r.Dark).Average(r => r.Length).Should().BeApproximately(gap, 0.5, "the gaps");
    }
}
