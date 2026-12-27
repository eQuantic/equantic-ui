using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A mask changes no hit test (#1938): a point where its opacity is zero still takes the press, the hover and
/// the pointer it took without the mask, as a browser's <c>mask-image</c> leaves them. Driven through a
/// <see cref="PhotonHost"/> across a frame, as a window is, so a layer the paint walk opens cannot swallow the
/// input the same walk registers.
/// </summary>
public class OpacityMaskHitTestTests
{
    private static readonly OpacityGradient Gone = new LinearOpacityGradient(90, [new(0, 0)]);

    private static (PhotonHost Host, Func<int> Fired) Masked(OpacityGradient mask)
    {
        var fired = 0;
        var button = new Button("Go", onPressed: () => fired++);
        var root = new OpacityMask(mask, new Primitives.Box(new BoxStyle { Padding = EdgeInsets.All(Space.S4) }, button));
        var host = new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, 160, 80) { SmoothScroll = false };
        host.RenderFrame(new DisplayListBuilder());
        return (host, () => fired);
    }

    [Fact]
    public void APressable_UnderAMaskOfNothing_StillTakesThePress()
    {
        var (host, fired) = Masked(Gone);

        host.PressDown(40, 36).Should().BeTrue("the point is hidden and still takes the press");
        host.RenderFrame(new DisplayListBuilder());
        host.PressUp(40, 36).Should().BeTrue();

        fired().Should().Be(1);
    }

    [Fact]
    public void TheSameFrame_DrawsTheButtonThroughAMaskedLayer_AndTheLayerIsNoPaintOfTheNodesAround()
    {
        var (host, _) = Masked(Gone);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        var commands = builder.Build().Commands.ToArray();

        commands.Count(c => c.Kind == DrawCommandKind.BeginLayer && c.OpacityMask is not null).Should().Be(1);
        commands.Count(c => c.Kind == DrawCommandKind.EndLayer).Should().Be(1);
    }

    [Fact]
    public void HoveringTheHiddenButton_StillHoversIt()
    {
        var (host, _) = Masked(Gone);

        host.PointerMove(40, 36);

        host.NeedsRender.Should().BeTrue("the pointer reached the button the mask hides");
    }
}
