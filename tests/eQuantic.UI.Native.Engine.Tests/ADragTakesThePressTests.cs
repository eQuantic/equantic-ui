using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Whether a box inside a <see cref="Draggable"/> shows its <see cref="BoxStyle.Pressed"/> look while it is dragged
/// (#2998, task 1.3): on Photon it does not. It shows it while the press is held, and the drag that arms past the slop
/// takes the press (<c>PhotonHost.TakePress</c>). So a handle that narrows under a press is narrow until it travels, and
/// a look that stays through a drag is a state of its own (#2481).
/// </summary>
public class ADragTakesThePressTests
{
    [Fact]
    public void APressedLook_LastsUntilTheDragArms()
    {
        var pressed = PhotonTheme.Instance.Colors(Variant.Destructive).Base;
        var box = new Primitives.Box(new BoxStyle
        {
            Width = 60,
            Height = 60,
            Background = PhotonTheme.Instance.Surface,
            Pressed = new StyleDiff { Background = pressed },
        });
        var drag = new Draggable(box, _ => { }, axis: DragAxis.Horizontal, min: -96, max: 96);
        var host = new PhotonHost(new Primitives.Control(drag), PhotonTheme.Instance, TestSettings.Light, 360, 200);
        host.RenderFrame(new DisplayListBuilder());
        var centre = host.RenderFrame(new DisplayListBuilder(), 1000).DragRegions[0].Bounds.Center;
        var colour = pressed.Resolve(ThemeMode.Light, ContrastLevel.Standard);
        bool Painted(double at)
        {
            var builder = new DisplayListBuilder();
            host.RenderFrame(builder, at);
            return builder.Build().Commands.ToArray().Any(c => c.Paint.Color == colour);
        }

        host.PressDown(centre.X, centre.Y);
        Painted(1100).Should().BeTrue("a press held on the box is its control's");

        host.PointerMove(centre.X + 40, centre.Y);
        Painted(1200).Should().BeFalse("the drag armed and took the press");
        host.PressUp(centre.X + 40, centre.Y);
    }
}
