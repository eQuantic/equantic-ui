using eQuantic.UI.Code;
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

    /// <summary>The fill of the one part the frame draws.</summary>
    private static Color Only(DrawCommand[] frame) =>
        frame.Single(c => c.Kind == DrawCommandKind.FillRRect).Paint.Color;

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

    /// <summary>Each finger presses the control its press is in, and one that lifts leaves the other's held (#3223).</summary>
    [Fact]
    public void TwoFingersOnTwoControls_HoldEachItsOwn()
    {
        var host = Host(Stacked(new ControlNode(Part()), new ControlNode(Part())));
        Frame(host);

        host.PressDown(10, 10, kind: PointerKind.Touch, pointer: 11);
        host.PressDown(10, 30, kind: PointerKind.Touch, pointer: 12);
        var both = Frame(host);
        host.PressUp(10, 10, PointerKind.Touch, pointer: 11);
        var one = Frame(host);
        host.PointerCancel(PointerKind.Touch, pointer: 12);
        var none = Frame(host);

        (At(both, 0), At(both, 20)).Should().Be((Of(Pressed), Of(Pressed)));
        (At(one, 0), At(one, 20)).Should().Be((Of(Rest), Of(Pressed)));
        (At(none, 0), At(none, 20)).Should().Be((Of(Rest), Of(Rest)));
    }

    [Fact]
    public void TwoFingersOnOneControl_HoldIt_UntilTheLastLifts()
    {
        var host = Host(new ControlNode(Stacked(Part(), Part())));
        Frame(host);

        host.PressDown(10, 10, kind: PointerKind.Touch, pointer: 11);
        host.PressDown(10, 30, kind: PointerKind.Touch, pointer: 12);
        host.PressUp(10, 10, PointerKind.Touch, pointer: 11);
        var one = Frame(host);
        host.PressUp(10, 30, PointerKind.Touch, pointer: 12);
        var none = Frame(host);

        At(one, 0).Should().Be(Of(Pressed));
        At(none, 0).Should().Be(Of(Rest));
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
        var host = Host(new ControlNode(Stacked(Part(), new Pressable(Part(), () => { }, label: "Clear"))));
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

    /// <summary>A picture inside a disabled control is masked as one around it is: the control shows no state.</summary>
    [Theory]
    [InlineData(SimulatedState.Hovered)]
    [InlineData(SimulatedState.Focused)]
    [InlineData(SimulatedState.Pressed)]
    public void AStatePicturedInADisabledControl_IsNotShown(SimulatedState state) =>
        At(Frame(Host(new ControlNode(new Simulated(state, Part()), disabled: true))), 0).Should().Be(Of(Rest));

    [Fact]
    public void ADisabledPressable_ShowsNoHover()
    {
        var host = Host(new Pressable(Part(), () => { }, disabled: true, label: "Off"));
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

        HeldAt(Under(new Pressable(Painted(40), () => { }, label: "OK")), 10).Should().Be(Of(Rest));
        HeldAt(Under(Painted(40)), 10).Should().Be(Of(Rest));
        HeldAt(Under(Painted(40)), 100).Should().Be(Of(Rest));
    }

    [Fact]
    public void APressOnWhatIsStackedOverAControl_DoesNotPressIt()
    {
        HeldAt(Layers(new ControlNode(Part()), new Pressable(Painted(30), () => { }, label: "Over")), 10)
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

    /// <summary>The fill of the first part with a pointer over <paramref name="y"/> under <paramref name="root"/>.</summary>
    private static Color HoveredAt(VisualNode root, float y)
    {
        var host = Host(root);
        Frame(host);
        host.PointerMove(10, y);
        return At(Frame(host), 0);
    }

    [Fact]
    public void APointerWhereAControlDrawsNoPartOfIt_HoversNothing()
    {
        var apart = new Column(gap: 20) { Cross = CrossAlign.Start };
        apart.Add(Part());
        apart.Add(Part());

        HoveredAt(new ControlNode(apart), 50).Should().Be(Of(Hovered));
        HoveredAt(new ControlNode(apart), 30).Should().Be(Of(Rest));
    }

    [Fact]
    public void APointerOnWhatIsInFrontOfAControl_DoesNotHoverIt()
    {
        HoveredAt(Layers(new ControlNode(Part()), Painted(30)), 10).Should().Be(Of(Rest));
        HoveredAt(Stacked(new ControlNode(Part()), new Overlay(new Box(
            new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill, Background = Solid(0x91) }))), 10)
            .Should().Be(Of(Rest));
    }

    /// <summary>A layer that shows one part at the window's top, above a page whose first 40 are painted.</summary>
    private static Column WithALayer(VisualNode page) => Stacked(page, new Overlay(Stacked(Part()), modal: false));

    /// <summary>A code surface 40 high that explains something right under itself, past its own edge.</summary>
    private static CodeSurface Explaining(VisualNode note) =>
        new(Painted(40), new CodeEditorController("x")) { Notes = [new Positioned(note, top: 40, start: 0)] };

    /// <summary>What a surface offers and explains is painted after the page (#1024), and is as much a part of the control the
    /// surface stands in as a layer is.</summary>
    [Fact]
    public void WhatASurfaceInAControlExplains_IsAPartOfIt()
    {
        var host = Host(new ControlNode(Explaining(Part())));
        Frame(host);
        At(Frame(host), 40).Should().Be(Of(Rest));
        host.PointerMove(10, 10);
        At(Frame(host), 40).Should().Be(Of(Hovered));
        host.PressDown(10, 10);
        At(Frame(host), 40).Should().Be(Of(Pressed));
    }

    [Fact]
    public void WhatASurfaceExplainsOverAControl_TakesThePointerAndThePressFromIt()
    {
        static Column Over() => Stacked(Explaining(Painted(15)), new ControlNode(Part()));
        var host = Host(Over());
        Frame(host);
        host.PointerMove(10, 45);
        At(Frame(host), 40).Should().Be(Of(Rest), "the note is in front of it there");
        host.PressDown(10, 45);
        At(Frame(host), 40).Should().Be(Of(Rest));

        host = Host(Over());
        Frame(host);
        host.PointerMove(10, 58);
        At(Frame(host), 40).Should().Be(Of(Hovered), "and not where it ends");
    }

    [Fact]
    public void ALayerInAControl_IsAPartOfIt()
    {
        HoveredAt(new ControlNode(WithALayer(Painted(40)), disabled: true), 10).Should().Be(Of(Rest));
        HoveredAt(new ControlNode(WithALayer(Painted(40))), 30).Should().Be(Of(Hovered));

        var host = Host(new ControlNode(WithALayer(new Pressable(Painted(40), () => { }, label: "Open"))));
        Frame(host);
        host.KeyDown("Tab");
        At(Frame(host), 0).Should().Be(Of(Focused));
    }

    [Fact]
    public void AFloatingHeaderInAControl_IsAPartOfIt()
    {
        static Column Under() => Stacked(Painted(40), new Pinned(Part()) { Float = true });

        HoveredAt(new ControlNode(Under(), disabled: true), 10).Should().Be(Of(Rest));
        HoveredAt(new ControlNode(Under()), 30).Should().Be(Of(Hovered));
        HoveredAt(Under(), 30).Should().Be(Of(Rest));
    }

    /// <summary>Takes every pointer that goes down on it at once.</summary>
    private sealed class TakesAtOnce : GestureRecognizer
    {
        protected override void AddAllowedPointer(PointerEvent down) => Resolve(GestureDisposition.Accepted);
        protected override void HandleEvent(PointerEvent ev) { }
    }

    [Fact]
    public void APressARecognizerTakes_IsHeldOnNoPartOfTheControl()
    {
        var host = Host(new ControlNode(Stacked(Part(),
            new RawGestureDetector(new Pressable(Part(), () => { }, label: "Drag"),
                [new GestureRecognizerFactoryWithHandlers<TakesAtOnce>(() => new TakesAtOnce(), _ => { })]))));
        Frame(host);

        host.PressDown(10, 30);
        var taken = Frame(host);

        At(taken, 20).Should().NotBe(Of(Pressed));
        At(taken, 0).Should().NotBe(Of(Pressed));
    }

    [Fact]
    public void APressARecognizerTakesFromNoPressable_IsTheControlsUntilTheUp()
    {
        // A recognizer alone in its arena wins at the down, so a control that let its press go to it would never be drawn
        // pressed. The web's :active holds until the up, whoever won.
        var host = Host(new ControlNode(Stacked(Part(), new RawGestureDetector(Part(),
            [new GestureRecognizerFactoryWithHandlers<TakesAtOnce>(() => new TakesAtOnce(), _ => { })]))));
        Frame(host);

        host.PressDown(10, 30);
        At(Frame(host), 0).Should().Be(Of(Pressed));

        host.PressUp(10, 30);
        At(Frame(host), 0).Should().NotBe(Of(Pressed));
    }

    [Fact]
    public void ATurnedControl_IsHoveredAndPressedOnItsOwnShape_NotInTheCornersOfTheBoxAroundIt()
    {
        // 100 by 20 around (50, 10), turned 45 degrees: (75, 35) is on it, and (25, 35) is in the box around it alone.
        static ControlNode Turned() => new(Stacked(new Box(
            new BoxStyle { Width = 100, Height = 20, Transform = Transform2D.Rotate(45) }, Part())));
        static Color HeldAcross(float x)
        {
            var host = Host(Turned());
            Frame(host);
            host.PressDown(x, 35);
            return Only(Frame(host));
        }
        static Color Over(float x)
        {
            var host = Host(Turned());
            Frame(host);
            host.PointerMove(x, 35);
            return Only(Frame(host));
        }

        Over(75).Should().Be(Of(Hovered));
        Over(25).Should().Be(Of(Rest));
        HeldAcross(75).Should().Be(Of(Pressed));
        HeldAcross(25).Should().Be(Of(Rest));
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
            new ControlNode(Stacked(Part(), new Pressable(Part(), () => { }, label: "Clear"))))));

        At(frame, 0).Should().Be(Of(Pressed));
        At(frame, 20).Should().Be(Of(Rest));
    }
}
