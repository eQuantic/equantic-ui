using eQuantic.Samples;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Two states of one box at once (#712): each member is the last state's that states it, so a press that states only an
/// elevation leaves the focus's border where it was. This is the picture the web is held to (<c>borders.spec.ts</c>,
/// which reads the same pixels of the same scene).
/// </summary>
public class TwoStatesOnOneBoxTests
{
    [Fact]
    public void AFocusRing_StaysUnderAPressThatRaisesTheBox()
    {
        var host = new PhotonHost(BorderScenes.FocusUnderPress(), PhotonTheme.Instance, TestSettings.Light, 100, 70)
        {
            SmoothScroll = false,
        };
        byte[] Draw()
        {
            var builder = new DisplayListBuilder();
            host.RenderFrame(builder);
            using var backend = new ReferenceBackend();
            using var surface = backend.CreateSurface(100, 70);
            backend.Render(builder.Build(), surface);
            var pixels = new byte[100 * 70 * 4];
            surface.ReadPixelsSrgb(pixels);
            return pixels;
        }
        static byte Red(byte[] pixels, int x, int y) => pixels[(y * 100 + x) * 4];

        Draw();
        host.FocusNext().Should().BeTrue("the scene's one control takes the focus");
        var focused = Draw();
        Red(focused, 20, 35).Should().BeLessThan(32, "focused, the ring is on the box's start edge");
        Red(focused, 24, 35).Should().Be(255, "and the box's inside is clear");

        // A pointer hides a focus ring here, and a key brings it back while the button is still held: both states at once.
        host.PressDown(50, 35).Should().BeTrue("the press is the control's");
        Draw();
        host.FocusNext();
        var both = Draw();
        Red(both, 20, 35).Should().BeLessThan(32, "pressed too, the ring stays");
        Red(both, 24, 35).Should().Be(255, "and the box's inside is still clear");
        both.Should().NotEqual(focused, "and the press raises the box");
    }
}
