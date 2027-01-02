using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// THE SHAPE A CONSUMER ACTUALLY WRITES: a Canvas as the first layer of a Stack with chrome painted
/// on top of it — a sunburst under its hub, a bubble field under its labels, a chart under its
/// tooltip. The pointer is the canvas's all around the chrome, and the chrome's where it is drawn (#2923), as in a browser,
/// where what is painted over a canvas is what a press there lands on. A <see cref="Listener"/> around the two hears both.
/// </summary>
public class CanvasUnderALayerTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static (PhotonHost Host, List<CanvasPointer> Moves, List<CanvasPointer> Presses, List<Point> Around) Open()
    {
        var around = new List<Point>();
        var moves = new List<CanvasPointer>();
        var presses = new List<CanvasPointer>();
        var stack = new Stack { Width = SizeValue.Fixed(200), Height = SizeValue.Fixed(200) };
        stack.Add(new Canvas(p => p.FillCircle(new Point(p.Size.Width / 2, p.Size.Height / 2), 80, Theme.BorderStrong),
            SizeValue.Fill, SizeValue.Fill,
            label: "Sunburst",
            onPointerMove: moves.Add,
            onPointerDown: presses.Add));
        // The hub: painted OVER the middle of the canvas, exactly where the pointer is going.
        stack.Add(new Positioned(new Box(new BoxStyle
        {
            Width = SizeValue.Fixed(60),
            Height = SizeValue.Fixed(60),
            Background = Theme.Surface,
        }, new Text("42", TypeRole.Title, Theme.TextPrimary).Centered()), top: 70, start: 70));

        var host = new PhotonHost(new Listener(stack, onPointerDown: pressed => around.Add(pressed.Position)), Theme, TestSettings.Light, 200, 200);
        host.RenderFrame(new DisplayListBuilder());
        return (host, moves, presses, around);
    }

    [Fact]
    public void ThePointerIsTheChromesWhereItIsPainted_AndTheCanvasesAroundIt()
    {
        var (host, moves, presses, around) = Open();

        // THE PREMISE FIRST: the hub really is painted over the point the pointer is about to visit.
        // Without this the test would pass on an empty stack, proving nothing about layers at all.
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, 0);
        builder.Build().Commands.ToArray()
            .Should().Contain(c => c.Kind == DrawCommandKind.FillRRect
                && c.Shape.Rect.Contains(new Point(100, 100))
                && c.Shape.Rect.Width == 60,
                "the hub covers the middle of the canvas");

        // Dead centre: inside the hub's 60x60 box, and inside the canvas underneath it.
        host.PointerMove(100, 100);
        host.PressDown(100, 100);
        host.PressUp(100, 100);
        moves.Should().BeEmpty("the hub is what is there");
        presses.Should().BeEmpty();

        // Beside the hub, still inside the canvas.
        host.PointerMove(50, 100);
        host.PressDown(50, 100);
        moves.Should().ContainSingle().Which.X.Should().Be(50);
        presses.Should().ContainSingle().Which.Y.Should().Be(100);

        around.Should().Equal([new Point(100, 100), new Point(50, 100)], "what stands around the two hears both");
    }

    [Fact]
    public void TheCoordinatesAreTheCanvasesOwn_NotTheWindows()
    {
        var (host, moves, _, _) = Open();
        host.PointerMove(20, 30);
        moves.Should().ContainSingle();
        moves[0].X.Should().Be(20, "the canvas fills the stack, which starts at the window origin");
        moves[0].Y.Should().Be(30);
    }
}
