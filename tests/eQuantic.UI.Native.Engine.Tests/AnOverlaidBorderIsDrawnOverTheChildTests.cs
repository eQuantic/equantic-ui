using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A border laid over its box takes no room (#712), so what the box holds reaches its edge, and the border is drawn after
/// it, as CSS paints an outline over an element's content and as Compose's <c>Modifier.border</c> draws over it: drawn
/// before, the child would cover it.
/// </summary>
public class AnOverlaidBorderIsDrawnOverTheChildTests
{
    [Fact]
    public void AChildThatFillsTheBox_IsUnderTheBorder()
    {
        var box = new Box(new BoxStyle { Width = 60, Height = 40, Border = new Border(4, new ColorToken(Color.Black)) { Overlay = true } })
        {
            Child = new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill, Background = new ColorToken(Color.White) }),
        };
        var stack = new Stack();
        stack.Add(new Positioned(box, top: 0, start: 0));
        var host = new PhotonHost(stack, PhotonTheme.Instance, TestSettings.Light, 80, 60) { SmoothScroll = false };
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(80, 60);
        backend.Render(builder.Build(), surface);
        var pixels = new byte[80 * 60 * 4];
        surface.ReadPixelsSrgb(pixels);
        byte Red(int x, int y) => pixels[(y * 80 + x) * 4];

        Red(1, 20).Should().BeLessThan(32, "the border is over the child at the start edge");
        Red(58, 20).Should().BeLessThan(32, "and at the end edge");
        Red(30, 20).Should().Be(255, "and the child shows inside it");
    }
}
