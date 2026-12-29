using eQuantic.Samples;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A side drawn alone on a rounded box (#712): the band CSS shapes between the box's rounded rectangle and the one
/// inside it, which runs out to nothing around the corners. Photon drew a centred stroke under a rectangular clip, which
/// squared the corner where the side ends; the browser suite reads the same pixel (<c>borders.spec.ts</c>).
/// </summary>
public class ASideAloneTapersAroundItsCornersTests
{
    [Fact]
    public void ABottomSide_IsPaintedUpTheCorner_AsCssTapersIt()
    {
        var host = new PhotonHost(BorderScenes.SideAlone(), PhotonTheme.Instance, TestSettings.Light, 140, 100)
        {
            SmoothScroll = false,
        };
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(140, 100);
        backend.Render(builder.Build(), surface);
        var pixels = new byte[140 * 100 * 4];
        surface.ReadPixelsSrgb(pixels);
        byte Red(int x, int y) => pixels[(y * 140 + x) * 4];

        // The box is at (20, 20), 100 by 60: its bottom edge is at 80.
        Red(24, 70).Should().BeLessThan(32, "10 above the bottom edge and 4 in, the band reaches up the corner");
        Red(70, 72).Should().Be(255, "8 above the bottom edge at the middle, past the 6 of the side");
        Red(70, 76).Should().BeLessThan(32, "inside the side at the middle");
    }
}
