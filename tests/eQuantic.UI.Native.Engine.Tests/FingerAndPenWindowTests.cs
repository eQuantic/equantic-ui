using System.Runtime.Versioning;
using eQuantic.UI.Primitives;
using FluentAssertions;
using static eQuantic.UI.Native.Shell.Windows.Win32;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A finger and a pen on a real Windows window (#3261), each a device Windows believes in
/// (<see cref="SyntheticPointer"/>): the page hears each as what it is, down while it touches and up when it lifts. It
/// takes the machine's pointer, so it runs only where the host allows it (<see cref="PointerDrivenWindowsFactAttribute"/>).
/// The rules one message at a time are <see cref="FingerAndPenTests"/>.
/// </summary>
[SupportedOSPlatform("windows")]
public class FingerAndPenWindowTests
{
    /// <summary>Three columns of 200 dp, side by side: a listener, a list to scroll, and a button with a menu. The page
    /// writes down what each hears.</summary>
    private sealed class Columns : StatefulComponent
    {
        private readonly object _gate = new();
        private readonly List<PointerEvent> _heard = [];
        private readonly List<string> _said = [];

        /// <summary>What was heard and said since the last time this was asked, the person's own mouse left out: it may
        /// pass over the window while the test runs.</summary>
        public (PointerEvent[] Heard, string[] Said) Take()
        {
            lock (_gate)
            {
                var heard = _heard.Where(e => e.Kind != PointerKind.Mouse || e.Phase != PointerPhase.Hover).ToArray();
                string[] said = [.. _said];
                _heard.Clear();
                _said.Clear();
                return (heard, said);
            }
        }

        private void Hear(PointerEvent e)
        {
            lock (_gate) _heard.Add(e);
        }

        private void Say(string line)
        {
            lock (_gate) _said.Add(line);
        }

        private static Box Filled(float height, byte tone) => new(new BoxStyle
        {
            Width = 200,
            Height = height,
            Background = new ColorToken(Color.FromRgb(tone, 0x60, 0x80)),
        });

        public override VisualNode Build(ComponentContext context)
        {
            var row = new Row(cross: CrossAlign.Start);
            row.Add(new Listener(Filled(400, 0x20))
            {
                OnPointerDown = Hear,
                OnPointerMove = Hear,
                OnPointerUp = Hear,
                OnPointerCancel = Hear,
                OnPointerHover = Hear,
            });
            row.Add(new ScrollView(Filled(2000, 0x50))
            {
                Width = 200,
                Height = 400,
                OnScrolled = offset =>
                {
                    if (offset > 0) Say("scrolled");
                },
            });
            row.Add(new ContextTarget(new Pressable(Filled(400, 0x80), () => Say("pressed")), _ => Say("menu")));
            return row;
        }
    }

    private static void Over(Action<Columns, DrivenWindow> drive)
    {
        var page = new Columns();
        DrivenWindow.Run(page, 600, 400, window =>
        {
            page.Take();
            drive(page, window);
        });
    }

    private static readonly TimeSpan Settle = TimeSpan.FromMilliseconds(250);

    [PointerDrivenWindowsFact]
    public void AFinger_PressesWhileItTouches_ScrollsAList_AndHoldsForAMenu() => Over((page, window) =>
    {
        using var finger = SyntheticPointer.Finger();

        window.SendTheKeyboardAway();
        Thread.Sleep(Settle);
        window.InFront.Should().BeFalse("the person was working elsewhere");
        finger.HoldAt(window.OnScreen(50, 100), Settle);
        window.InFront.Should().BeTrue("a touch brings its window to the front, where the keyboard goes");
        var touches = page.Take().Heard;
        touches.Should().NotBeEmpty("a finger that touches is down before it lifts");
        touches[0].Should().Match<PointerEvent>(e => e.Phase == PointerPhase.Down && e.Kind == PointerKind.Touch);
        touches.Should().NotContain(e => e.Phase == PointerPhase.Up);

        // The mouse moves over the page while the finger touches: the press stays where the finger is.
        var mouse = window.OnScreen(150, 300);
        SetCursorPos(mouse.X, mouse.Y);
        finger.HoldStill(window.OnScreen(50, 100), Settle);
        page.Take().Heard.Should().OnlyContain(e => MathF.Abs(e.Position.X - 50) <= 1 && MathF.Abs(e.Position.Y - 100) <= 1);

        finger.MoveTo(window.OnScreen(80, 140));
        finger.LiftAt(window.OnScreen(80, 140));
        Thread.Sleep(Settle);
        var ends = page.Take().Heard;
        ends.Should().OnlyContain(e => e.Kind == PointerKind.Touch, "none of it is a mouse's");
        ends.Select(e => e.Phase).Distinct().Should().Equal([PointerPhase.Move, PointerPhase.Up], "and a finger leaves no hover");
        ends[^1].Position.X.Should().BeApproximately(80, 1);
        ends[^1].Position.Y.Should().BeApproximately(140, 1);

        finger.HoldAt(window.OnScreen(50, 100), Settle);
        page.Take();
        window.Post(WM_CANCELMODE);
        finger.HoldStill(window.OnScreen(50, 100), Settle);
        finger.LiftAt(window.OnScreen(50, 100));
        Thread.Sleep(Settle);
        page.Take().Heard.Select(e => e.Phase).Where(phase => phase != PointerPhase.Move).Should().Equal(
            [PointerPhase.Cancel], "a mode the system ends takes the finger away once, and its lift lands nothing");

        finger.Drag(window.OnScreen(300, 350), window.OnScreen(300, 100));
        Thread.Sleep(Settle);
        page.Take().Said.Should().Contain("scrolled", "a finger pans the list under it");

        finger.Drag(window.OnScreen(500, 100), window.OnScreen(500, 100), steps: 1);
        Thread.Sleep(Settle);
        // The list may still glide from the swipe: what its fling reports is no answer to a tap.
        page.Take().Said.Except(["scrolled"]).Should().Equal("pressed");

        finger.HoldAt(window.OnScreen(500, 200), TimeSpan.FromMilliseconds(ContextTarget.HoldMs + 400));
        page.Take().Said.Except(["scrolled"]).Should().Equal(["menu"], "a finger held still asks for the menu while it is still down");
        finger.LiftAt(window.OnScreen(500, 200));
        Thread.Sleep(Settle);
        page.Take().Said.Except(["scrolled"]).Should().BeEmpty("the lift that ends the hold presses nothing");
    });

    [PointerDrivenWindowsFact]
    public void APen_IsAPen_WhenItHovers_Presses_AndAsksWithItsBarrelButton() => Over((page, window) =>
    {
        using var pen = SyntheticPointer.Pen();

        pen.HoverAt(window.OnScreen(40, 50));
        pen.HoverAt(window.OnScreen(60, 50));
        Thread.Sleep(Settle);
        page.Take().Heard.Select(e => (e.Phase, e.Kind)).Distinct().Should().Equal((PointerPhase.Hover, PointerKind.Stylus));

        pen.Drag(window.OnScreen(60, 100), window.OnScreen(120, 160), steps: 4);
        Thread.Sleep(Settle);
        var drag = page.Take().Heard;
        drag.Should().OnlyContain(e => e.Kind == PointerKind.Stylus);
        drag.Select(e => e.Phase).Where(phase => phase != PointerPhase.Hover).Distinct().Should().Equal(
            PointerPhase.Down, PointerPhase.Move, PointerPhase.Up);

        pen.PressAt(window.OnScreen(500, 100), barrel: true);
        Thread.Sleep(Settle);
        page.Take().Said.Should().BeEmpty("the barrel button asks at the lift, as a right button does");
        pen.LiftAt(window.OnScreen(500, 100), barrel: true);
        Thread.Sleep(Settle);
        page.Take().Said.Should().Equal("menu");
    });
}
