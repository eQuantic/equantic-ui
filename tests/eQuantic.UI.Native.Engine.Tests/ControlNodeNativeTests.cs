using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;
// The test project has a record of its own named Control (the control matrix's).
using ControlNode = eQuantic.UI.Primitives.Control;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A control of several nodes on Photon (#2602): its parts follow its hover, its focus and its press, a control nested
/// in it keeps its own, and a disabled one shows none. The web half is <c>ControlNodeRealizerTests</c>.
/// </summary>
public class ControlNodeNativeTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static ColorToken Solid(byte r) => new(Color.FromRgb(r, 0x40, 0x60));

    private static readonly ColorToken Rest = Solid(0x10), Hovered = Solid(0x20), Focused = Solid(0x30), Pressed = Solid(0x40);

    private static PhotonHost Host(VisualNode root) =>
        new(root, Theme, TestSettings.Light, 300, 200) { SmoothScroll = false };

    private static DrawCommand[] Frame(PhotonHost host)
    {
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, 0);
        return builder.Build().Commands.ToArray();
    }

    /// <summary>A part 100 wide and 20 high that says which state it is drawn in by its fill.</summary>
    private static Box Part() => new(new BoxStyle
    {
        Width = 100,
        Height = 20,
        Background = Rest,
        Hover = new StyleDiff { Background = Hovered },
        Focus = new StyleDiff { Background = Focused },
        Pressed = new StyleDiff { Background = Pressed },
    });

    private static Column Stacked(params VisualNode[] children)
    {
        var column = new Column(gap: 0) { Cross = CrossAlign.Start };
        foreach (var child in children)
            column.Add(child);
        return column;
    }

    /// <summary>The fill of the part whose top is at <paramref name="y"/>.</summary>
    private static Color At(DrawCommand[] frame, float y) => frame
        .Single(c => c.Kind == DrawCommandKind.FillRRect && c.Shape.Rect.Y == y && c.Shape.Rect.Height == 20)
        .Paint.Color;

    private static Color Of(ColorToken token) => token.Resolve(ThemeMode.Light, ContrastLevel.Standard);

    [Fact]
    public void APointerOverAnyPart_HoversThemAll()
    {
        var host = Host(new ControlNode(Stacked(Part(), Part())));
        Frame(host);

        host.PointerMove(10, 30);
        var frame = Frame(host);

        At(frame, 0).Should().Be(Of(Hovered));
        At(frame, 20).Should().Be(Of(Hovered));
    }

    [Fact]
    public void APressHeldOnAPartThatIsNoPressable_PressesTheControl_UntilItIsReleased()
    {
        var host = Host(new ControlNode(Stacked(Part(), Part())));
        Frame(host);

        host.PressDown(10, 30);
        var held = Frame(host);
        host.PressUp(10, 30);
        var released = Frame(host);

        At(held, 0).Should().Be(Of(Pressed));
        At(released, 0).Should().NotBe(Of(Pressed));
    }

    [Fact]
    public void APressInANestedControl_IsNotTheOuters_AndAHoverIs()
    {
        var host = Host(new ControlNode(Stacked(Part(), new ControlNode(Part()))));
        Frame(host);

        host.PointerMove(10, 30);
        var hovered = Frame(host);
        host.PressDown(10, 30);
        var held = Frame(host);

        At(hovered, 0).Should().Be(Of(Hovered));
        At(held, 0).Should().Be(Of(Hovered));
        At(held, 20).Should().Be(Of(Pressed));
    }

    [Fact]
    public void AnEntryUnderEdit_FocusesTheControlThatHoldsIt_AndNotTheOneAroundANestedOne()
    {
        var entry = new Box(new BoxStyle { Width = 100, Height = 40 }, new TextEntry("a", _ => { }));
        var own = Host(new ControlNode(Stacked(entry, Part())));
        Frame(own);
        own.PressDown(10, 5);
        own.PressUp(10, 5);

        At(Frame(own), 40).Should().Be(Of(Focused));

        var nested = Host(new ControlNode(Stacked(new ControlNode(entry), Part())));
        Frame(nested);
        nested.PressDown(10, 5);
        nested.PressUp(10, 5);

        At(Frame(nested), 40).Should().Be(Of(Rest));
    }

    [Fact]
    public void TheKeyboardOnAPressableInIt_FocusesTheControlAsWellAsThePressable()
    {
        var host = Host(new ControlNode(Stacked(Part(), new Pressable(Part(), () => { }) { Label = "Clear" })));
        Frame(host);

        host.KeyDown("Tab");
        var frame = Frame(host);

        At(frame, 0).Should().Be(Of(Focused));
        At(frame, 20).Should().Be(Of(Focused));
    }

    [Fact]
    public void ADisabledControl_ShowsNoState_PicturedOrReal()
    {
        var host = Host(new ControlNode(Part(), disabled: true));
        Frame(host);
        host.PointerMove(10, 10);
        host.PressDown(10, 10);

        At(Frame(host), 0).Should().Be(Of(Rest));
        At(Frame(Host(new Simulated(SimulatedState.Pressed, new ControlNode(Part(), disabled: true)))), 0)
            .Should().Be(Of(Rest));
    }

    [Fact]
    public void ADisabledPressable_ShowsNoHover()
    {
        var host = Host(new Pressable(Part(), () => { }) { Disabled = true, Label = "Off" });
        Frame(host);

        host.PointerMove(10, 10);

        At(Frame(host), 0).Should().Be(Of(Rest));
    }

    private static Stack Layers(params VisualNode[] layers)
    {
        var stack = new Stack();
        foreach (var layer in layers)
            stack.Add(layer);
        return stack;
    }

    /// <summary>A box that paints, 100 wide and <paramref name="height"/> high, and follows no state.</summary>
    private static Box Painted(float height, VisualNode? child = null) =>
        new(new BoxStyle { Width = 100, Height = height, Background = Solid(0x90) }, child);

    /// <summary>The fill of the first part, held at <paramref name="y"/> under <paramref name="root"/>.</summary>
    private static Color HeldAt(VisualNode root, float y)
    {
        var host = Host(root);
        Frame(host);
        host.PressDown(10, y);
        return At(Frame(host), 0);
    }

    [Fact]
    public void APressOnADialogOverAControl_PressesNothingBehindIt()
    {
        static Column Under(VisualNode content) => Stacked(
            new ControlNode(Part()),
            new Overlay(new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill, Background = Solid(0x91) },
                content)));

        HeldAt(Under(new Pressable(Painted(40), () => { }) { Label = "OK" }), 10).Should().Be(Of(Rest));
        HeldAt(Under(Painted(40)), 10).Should().Be(Of(Rest));
        HeldAt(Under(Painted(40)), 100).Should().Be(Of(Rest));
    }

    [Fact]
    public void APressOnWhatIsStackedOverAControl_DoesNotPressIt()
    {
        HeldAt(Layers(new ControlNode(Part()), new Pressable(Painted(30), () => { }) { Label = "Over" }), 10)
            .Should().Be(Of(Rest));
        HeldAt(Layers(new ControlNode(Part()), Painted(30)), 10).Should().Be(Of(Rest));
    }

    [Fact]
    public void APressOnALabelOfAControl_ThatIsNoPressable_PressesIt()
    {
        var host = Host(new ControlNode(Stacked(Part(), new Text("Email"))));
        Frame(host);

        host.PressDown(5, 25);

        At(Frame(host), 0).Should().Be(Of(Pressed));
    }

    [Fact]
    public void APressOnWhatAControlDrawsNoPartOfItAt_PressesNothing()
    {
        // The web's row that paints nothing takes no pointer: a press between the parts lands behind the control.
        var apart = new Column(gap: 20) { Cross = CrossAlign.Start };
        apart.Add(Part());
        apart.Add(Part());

        HeldAt(new ControlNode(apart), 30).Should().Be(Of(Rest));
    }

    [Fact]
    public void APressOrAFocusInADisabledControlInside_IsNotTheOuters()
    {
        HeldAt(new ControlNode(Stacked(Part(), new ControlNode(Part(), disabled: true))), 30).Should().Be(Of(Rest));

        var entry = new Box(new BoxStyle { Width = 100, Height = 40 }, new TextEntry("a", _ => { }));
        var host = Host(new ControlNode(Stacked(new ControlNode(entry, disabled: true), Part())));
        Frame(host);
        host.PressDown(10, 5);
        host.PressUp(10, 5);

        At(Frame(host), 40).Should().Be(Of(Rest));
    }

    [Fact]
    public void APicturedControl_HasItsStateInItsParts_AndNotInThePartThatIsAControl()
    {
        var frame = Frame(Host(new Simulated(SimulatedState.Pressed,
            new ControlNode(Stacked(Part(), new Pressable(Part(), () => { }) { Label = "Clear" })))));

        At(frame, 0).Should().Be(Of(Pressed));
        At(frame, 20).Should().Be(Of(Rest));
    }
}
