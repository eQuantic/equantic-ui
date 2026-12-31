using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A border centred on its box's edge, or outside it, paints past the box (#712), and a GPU shades a command only inside
/// its scissor (<see cref="DisplayList.ScissorOf"/>, #2608). The command's shape is the band's outer edge, so the scissor
/// holds every pixel of it: with the box's own rectangle there, the outside half would be drawn by the Reference backend
/// and cut away by Metal and Vulkan.
/// </summary>
public class ABorderPastItsBoxIsWithinReachTests
{
    [Theory]
    [InlineData(BorderAlign.Center, 4)]
    [InlineData(BorderAlign.Outside, 8)]
    public void TheScissor_HoldsTheBandPastTheBox(BorderAlign align, int outside)
    {
        var stack = new Stack();
        stack.Add(new Positioned(new Box(new BoxStyle
        {
            Width = 40,
            Height = 30,
            Border = new Border(8, new ColorToken(Color.Black)) { Align = align },
        }), top: 20, start: 20));
        var host = new PhotonHost(stack, PhotonTheme.Instance, TestSettings.Light, 100, 80) { SmoothScroll = false };
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        var border = builder.Build().Commands.ToArray().Single(c => c.Kind == DrawCommandKind.Border);

        var scissor = DisplayList.ScissorOf(border, 100, 80);

        scissor.X.Should().BeLessThanOrEqualTo(20 - outside);
        scissor.Y.Should().BeLessThanOrEqualTo(20 - outside);
        (scissor.X + scissor.Width).Should().BeGreaterThanOrEqualTo(60 + outside);
        (scissor.Y + scissor.Height).Should().BeGreaterThanOrEqualTo(50 + outside);
    }
}
