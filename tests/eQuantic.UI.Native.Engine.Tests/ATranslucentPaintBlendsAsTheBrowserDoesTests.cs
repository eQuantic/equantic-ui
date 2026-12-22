using eQuantic.UI.Native.Engine.Metal;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Engine.Vulkan;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A translucent paint over an opaque one reads what the browser reads (#1953). The browsers, Flutter and Skia blend
/// the sRGB-encoded values, and Photon blended in linear light, so the same translucent paint came out lighter: white
/// at half alpha over black read 188 on every backend, where Chromium reads 128. Each value here was measured in
/// Chromium 156, each CSS scene drawn into a canvas through an SVG image and read back with <c>getImageData</c>.
/// Each case runs on the Reference backend, and on Metal and Vulkan where the host has them.
/// </summary>
public class ATranslucentPaintBlendsAsTheBrowserDoesTests
{
    private const int Tolerance = 1;

    public enum Target { Reference, Metal, Vulkan }

    /// <summary>A translucent colour, a group at an opacity and the faint tile of #1938's dark slabs.</summary>
    [SkippableTheory]
    [InlineData(Target.Reference)]
    [InlineData(Target.Metal)]
    [InlineData(Target.Vulkan)]
    public void ATranslucentPaint_OverAnOpaqueOne_ReadsWhatTheBrowserReads(Target target)
    {
        // `background: rgba(255, 255, 255, 128 / 255)` over black.
        Near(Read(target, list =>
        {
            list.Clear(Color.Black);
            list.FillRect(Whole, Paint.Solid(new Color(255, 255, 255, 128)));
        }), (128, 128, 128), "white at half alpha over black, where a blend in linear light reads 188");

        // A white box at `opacity: 0.5` over black: a group, composited once.
        Near(Read(target, list =>
        {
            list.Clear(Color.Black);
            list.PushLayer(0.5f);
            list.FillRect(Whole, Paint.Solid(Color.White));
            list.PopLayer();
        }), (128, 128, 128), "a white group at half opacity over black");

        // `background: rgba(255, 255, 255, 31 / 255)` over `#3E2723`, the bark of #1938's dark slabs.
        Near(Read(target, list =>
        {
            list.Clear(new Color(0x3E, 0x27, 0x23, 255));
            list.FillRect(Whole, Paint.Solid(new Color(255, 255, 255, 31)));
        }), (85, 65, 62), "a faint white over the bark, where a blend in linear light reads (113, 104, 103)");

        // A white box at `opacity: 0.09` over `#1B5E4B`, the green of the slabs and #1937's desk tile.
        Near(Read(target, list =>
        {
            list.Clear(new Color(0x1B, 0x5E, 0x4B, 255));
            list.PushLayer(0.09f);
            list.FillRect(Whole, Paint.Solid(Color.White));
            list.PopLayer();
        }), (48, 108, 91), "a white group at 9% over the green");

        // `background: rgba(255, 0, 0, 128 / 255)` over blue: each channel blends on its own encoded value.
        Near(Read(target, list =>
        {
            list.Clear(new Color(0, 0, 255, 255));
            list.FillRect(Whole, Paint.Solid(new Color(255, 0, 0, 128)));
        }), (128, 0, 127), "red at half alpha over blue");
    }

    private static readonly Rect Whole = new(0, 0, Side, Side);

    private const int Side = 8;

    private static (int R, int G, int B) Read(Target target, Action<DisplayListBuilder> draw)
    {
        switch (target)
        {
            case Target.Metal: Skip.IfNot(MetalBackend.IsSupported, "No Metal device on this host."); break;
            case Target.Vulkan: Skip.IfNot(VulkanBackend.IsSupported, "No Vulkan loader/device on this host."); break;
        }
        var builder = new DisplayListBuilder();
        draw(builder);
        using IRenderBackend backend = target switch
        {
            Target.Metal => new MetalBackend(),
            Target.Vulkan => new VulkanBackend(),
            _ => new ReferenceBackend(),
        };
        using var surface = backend.CreateSurface(Side, Side);
        backend.Render(builder.Build(), surface);
        var pixels = new byte[Side * Side * 4];
        surface.ReadPixelsSrgb(pixels);
        var i = (Side / 2 * Side + Side / 2) * 4;
        return (pixels[i], pixels[i + 1], pixels[i + 2]);
    }

    private static void Near((int R, int G, int B) actual, (int R, int G, int B) browser, string because)
    {
        var message = $"{because} (read {actual}, Chromium 156 reads {browser})";
        Math.Abs(actual.R - browser.R).Should().BeLessThanOrEqualTo(Tolerance, message);
        Math.Abs(actual.G - browser.G).Should().BeLessThanOrEqualTo(Tolerance, message);
        Math.Abs(actual.B - browser.B).Should().BeLessThanOrEqualTo(Tolerance, message);
    }
}
