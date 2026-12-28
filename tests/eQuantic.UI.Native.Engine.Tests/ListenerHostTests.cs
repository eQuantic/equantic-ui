using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Any subtree hears the raw pointer on Photon (#1562), driven through the host as a shell drives it: presses,
/// moves, releases, cancels, scrolls and a secondary click, over a laid-out tree. Each case is one
/// <c>dom/pointer-listener.spec.ts</c> proves for the web, and the hit rule itself runs the shared fixture
/// (<see cref="ListenerHitsFixtureTests"/>).
/// </summary>
public class ListenerHostTests
{
    private sealed class Page(Func<Page, VisualNode> build) : StatefulComponent
    {
        public List<(string Who, PointerEvent Event)> Heard { get; } = [];
        public List<string> Pressed { get; } = [];

        public override VisualNode Build(ComponentContext context) => build(this);

        public Listener Hears(string who, VisualNode child, HitTestBehavior behavior = HitTestBehavior.DeferToChild,
            bool holds = false) =>
            new(child)
            {
                HoldsPointer = holds,
                OnPointerDown = e => Heard.Add((who, e)),
                OnPointerMove = e => Heard.Add((who, e)),
                OnPointerUp = e => Heard.Add((who, e)),
                OnPointerCancel = e => Heard.Add((who, e)),
                OnPointerHover = e => Heard.Add((who, e)),
                OnPointerScroll = e => Heard.Add((who, e)),
                Behavior = behavior,
            };
    }

    private static readonly ColorToken Fill = new(Color.FromRgb(0x10, 0x20, 0x30));

    /// <summary>A box that paints: a solid.</summary>
    private static Box Filled(float width, float height) =>
        new(new BoxStyle { Width = width, Height = height, Background = Fill });

    /// <summary>A box that paints nothing: a layout's empty space.</summary>
    private static Box Empty(float width, float height) => new(new BoxStyle { Width = width, Height = height });

    private static (PhotonHost Host, Page Page) Open(Func<Page, VisualNode> build)
    {
        var page = new Page(build);
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 600, 600);
        host.RenderFrame(new DisplayListBuilder(), 0);
        host.RenderFrame(new DisplayListBuilder(), 16);
        return (host, page);
    }

    private static IEnumerable<LayoutNode> Walk(LayoutNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var below in Walk(child))
                yield return below;
    }

    private static Rect Listener(PhotonHost host, int index = 0) =>
        Walk(host.LastFrame!.Root).Where(n => n.Source is Listener).ElementAt(index).Bounds;

    [Fact]
    public void APressDraggedOutsideAndReleased_IsFollowedInTheListenersOwnBox()
    {
        var (host, page) = Open(p => p.Hears("L", Filled(200, 100)));
        var box = Listener(host);

        host.PressDown(box.X + 10, box.Y + 6);
        host.PointerMove(box.X + 210, box.Y + 6);
        host.PressUp(box.X + 210, box.Y + 6);

        page.Heard.Select(h => (h.Event.Phase, h.Event.Position, h.Event.Buttons)).Should().Equal(
            (PointerPhase.Down, new Point(10, 6), PointerButtons.Primary),
            (PointerPhase.Move, new Point(210, 6), PointerButtons.Primary),
            (PointerPhase.Up, new Point(210, 6), PointerButtons.None));
        page.Heard.Should().OnlyContain(h => h.Event.Kind == PointerKind.Mouse && h.Event.Pointer == 1);
    }

    [Fact]
    public void AButtonInsideAListener_StillPresses_AndTheListenerHearsIt()
    {
        var (host, page) = Open(p => p.Hears("L", new Pressable(Filled(200, 100), () => p.Pressed.Add("button"))));
        var box = Listener(host);

        host.PressDown(box.X + 20, box.Y + 20);
        host.PressUp(box.X + 20, box.Y + 20);

        page.Pressed.Should().Equal("button");
        page.Heard.Select(h => h.Event.Phase).Should().Equal(PointerPhase.Down, PointerPhase.Up);
    }

    [Theory]
    [InlineData(HitTestBehavior.DeferToChild, false)]
    [InlineData(HitTestBehavior.Opaque, true)]
    [InlineData(HitTestBehavior.Translucent, true)]
    public void TheGapOfAColumn_IsHeardOnlyWhenTheListenerIsNotDeferring(HitTestBehavior behavior, bool heard)
    {
        var (host, page) = Open(p =>
        {
            var column = new Column(gap: 40);
            column.Add(Filled(200, 30));
            column.Add(Filled(200, 30));
            return p.Hears("L", column, behavior);
        });
        var box = Listener(host);

        // In the gap: below the first box (30 tall) and above the second.
        host.PressDown(box.X + 50, box.Y + 50);
        host.PressUp(box.X + 50, box.Y + 50);

        page.Heard.Select(h => h.Event.Phase).Should().Equal(
            heard ? [PointerPhase.Down, PointerPhase.Up] : Array.Empty<PointerPhase>());
    }

    [Fact]
    public void OnTheColumnsText_ADeferringListenerHears()
    {
        var (host, page) = Open(p =>
        {
            var column = new Column(gap: 40);
            column.Add(new Text("first"));
            column.Add(Filled(200, 30));
            return p.Hears("L", column);
        });
        var box = Listener(host);

        host.PressDown(box.X + 2, box.Y + 4);

        page.Heard.Should().ContainSingle().Which.Event.Phase.Should().Be(PointerPhase.Down);
    }

    [Theory]
    [InlineData(HitTestBehavior.Translucent, new[] { "upper", "lower" })]
    [InlineData(HitTestBehavior.Opaque, new[] { "upper" })]
    [InlineData(HitTestBehavior.DeferToChild, new[] { "lower" })]
    public void TwoListenersInAStack_HearAsTheUpperOnesBehaviourSays(HitTestBehavior upper, string[] heard)
    {
        var (host, page) = Open(p =>
        {
            var stack = new Stack();
            stack.Add(p.Hears("lower", Filled(300, 100)));
            stack.Add(p.Hears("upper", Empty(300, 100), upper));
            return stack;
        });
        var box = Listener(host);

        host.PressDown(box.X + 30, box.Y + 30);

        page.Heard.Select(h => h.Who).Should().Equal(heard);
    }

    [Fact]
    public void AMouseHovers_AndAFingerNever()
    {
        var (host, page) = Open(p => p.Hears("L", Filled(200, 100)));
        var box = Listener(host);

        host.PointerMove(box.X + 5, box.Y + 5, PointerKind.Touch, timeMs: 30);
        host.PointerMove(box.X + 7, box.Y + 8, timeMs: 40);

        // The finger's move is no previous event of the mouse's: its first hover went nowhere yet (#1664).
        page.Heard.Should().ContainSingle().Which.Event.Should().Be(new PointerEvent(PointerPhase.Hover,
            new Point(7, 8), Point.Zero, PointerKind.Mouse, PointerButtons.None, KeyModifiers.None, 1, Point.Zero, 40,
            default, PanZoomReading.None));
    }

    [Fact]
    public void APressThatWentDownOutside_HoversNothingItIsDraggedOver()
    {
        var (host, page) = Open(p =>
        {
            var row = new Row(gap: 0);
            row.Add(Filled(100, 100));
            row.Add(p.Hears("L", Filled(200, 100)));
            return row;
        });
        var box = Listener(host);

        host.PressDown(box.X - 50, box.Y + 5);
        host.PointerMove(box.X + 10, box.Y + 5);
        host.PressUp(box.X + 10, box.Y + 5);

        page.Heard.Should().BeEmpty();
    }

    [Fact]
    public void AWheelOverTheListener_IsHeardWithItsDelta()
    {
        var (host, page) = Open(p => p.Hears("L", Filled(200, 100)));
        var box = Listener(host);

        host.ScrollBy(box.X + 5, box.Y + 5, across: 0, down: 48, timeMs: 1234.5);

        page.Heard.Should().ContainSingle().Which.Event.Should().Be(new PointerEvent(PointerPhase.Scroll,
            new Point(5, 5), Point.Zero, PointerKind.Mouse, PointerButtons.None, KeyModifiers.None, 1, new Point(0, 48),
            1234.5, default, PanZoomReading.None));
    }

    /// <summary>What a pen reads of itself reaches the listener as the shell read it (#1669), and one that does not touch
    /// presses nothing, though its device repeats its last pressure.</summary>
    [Fact]
    public void APensReading_ReachesTheListener_AndOnlyWhatTouchesPresses()
    {
        var (host, page) = Open(p => p.Hears("L", Filled(200, 100)));
        var box = Listener(host);
        static StylusReading Reads(float pressure) => new(pressure, 0.5f, 1f, 2f);

        host.PointerMove(box.X + 5, box.Y + 5, PointerKind.Stylus, stylus: Reads(0.9f));
        host.PressDown(box.X + 5, box.Y + 5, kind: PointerKind.Stylus, stylus: Reads(0.25f));
        host.PointerMove(box.X + 9, box.Y + 5, PointerKind.Stylus, stylus: Reads(0.75f));
        host.PressUp(box.X + 9, box.Y + 5, PointerKind.Stylus, stylus: Reads(0.75f));

        page.Heard.Select(h => (h.Event.Phase, h.Event.Stylus)).Should().Equal(
            (PointerPhase.Hover, Reads(0)), (PointerPhase.Down, Reads(0.25f)), (PointerPhase.Move, Reads(0.75f)),
            (PointerPhase.Up, Reads(0)));
    }

    /// <summary>A pen that says no pressure says none lifted either, and one taken away reads nothing.</summary>
    [Fact]
    public void WhatAPenDoesNotSay_IsNull_AndACancelReadsNothing()
    {
        var (host, page) = Open(p => p.Hears("L", Filled(200, 100)));
        var box = Listener(host);
        var leans = new StylusReading(null, 0.5f, 1f);

        host.PressDown(box.X + 5, box.Y + 5, kind: PointerKind.Stylus, stylus: leans);
        host.PressUp(box.X + 5, box.Y + 5, PointerKind.Stylus, stylus: leans);
        host.PressDown(box.X + 5, box.Y + 5, kind: PointerKind.Stylus, stylus: leans);
        host.PointerCancel(PointerKind.Stylus);

        page.Heard.Select(h => (h.Event.Phase, h.Event.Stylus)).Should().Equal(
            (PointerPhase.Down, leans), (PointerPhase.Up, leans), (PointerPhase.Down, leans), (PointerPhase.Cancel, default));
    }

    [Theory]
    [InlineData(PointerKind.Mouse)]
    [InlineData(PointerKind.Touch)]
    public void AMouseAndAFinger_ReadNothingOfAPen(PointerKind kind)
    {
        var (host, page) = Open(p => p.Hears("L", Filled(200, 100)));
        var box = Listener(host);
        var made = new StylusReading(0.5f, 0, 0, 0);

        host.PressDown(box.X + 5, box.Y + 5, kind: kind, stylus: made);
        host.PointerMove(box.X + 6, box.Y + 5, kind, stylus: made);
        host.PressUp(box.X + 6, box.Y + 5, kind, stylus: made);

        page.Heard.Should().HaveCount(3).And.OnlyContain(h => h.Event.Stylus == default);
    }

    /// <summary>A pointer event carries the time the shell saw it (#1563): two moves 16 ms apart, as the macOS shell
    /// hands them from <c>NSEvent.timestamp</c>, read 16 apart, a press's whole life included.</summary>
    [Fact]
    public void TheShellsTime_ReachesTheListener_SoTwoMoves16MsApartRead16Apart()
    {
        var (host, page) = Open(p => p.Hears("L", Filled(200, 100)));
        var box = Listener(host);
        // A Mac's uptime in milliseconds: past what a float holds to the millisecond.
        const double boot = 864_000_123.25;

        host.PressDown(box.X + 10, box.Y + 6, timeMs: boot);
        host.PointerMove(box.X + 20, box.Y + 6, timeMs: boot + 16);
        host.PointerMove(box.X + 30, box.Y + 6, timeMs: boot + 32);
        host.PressUp(box.X + 30, box.Y + 6, timeMs: boot + 40);
        host.ContextRequest(box.X + 10, box.Y + 6, timeMs: boot + 500);

        page.Heard.Select(h => (h.Event.Phase, h.Event.TimeMs)).Should().Equal(
            (PointerPhase.Down, boot),
            (PointerPhase.Move, boot + 16),
            (PointerPhase.Move, boot + 32),
            (PointerPhase.Up, boot + 40),
            (PointerPhase.Down, boot + 500),
            (PointerPhase.Up, boot + 500));
        (page.Heard[2].Event.TimeMs - page.Heard[1].Event.TimeMs).Should().Be(16);
    }

    /// <summary>A shell that hands no time is timed by the host's own monotonic clock (#1563): it never runs
    /// backwards, and it counts milliseconds.</summary>
    [Fact]
    public void WithNoTimeFromTheShell_TheHostsOwnClockTimesTheEvent()
    {
        var (host, page) = Open(p => p.Hears("L", Filled(200, 100)));
        var box = Listener(host);

        host.PressDown(box.X + 10, box.Y + 6);
        host.PointerMove(box.X + 20, box.Y + 6);
        Thread.Sleep(40);
        host.PointerMove(box.X + 30, box.Y + 6);
        host.PointerCancel();

        var times = page.Heard.Select(h => h.Event.TimeMs).ToList();
        times.Should().HaveCount(4).And.BeInAscendingOrder().And.OnlyContain(time => time >= 0);
        // 40 slept, and at least 15 counted: a timer may wake a tick early on Windows, whose tick is 15.6 ms.
        (times[2] - times[1]).Should().BeGreaterThanOrEqualTo(15, "the clock counts milliseconds, and about 40 of them passed");
    }

    [Fact]
    public void ASecondaryClick_IsHeardAsItsDownAndItsUp()
    {
        var (host, page) = Open(p => p.Hears("L", Filled(200, 100)));
        var box = Listener(host);

        host.ContextRequest(box.X + 10, box.Y + 6);

        page.Heard.Select(h => (h.Event.Phase, h.Event.Position, h.Event.Buttons)).Should().Equal(
            (PointerPhase.Down, new Point(10, 6), PointerButtons.Secondary),
            (PointerPhase.Up, new Point(10, 6), PointerButtons.None));
    }

    [Fact]
    public void AControlClick_HoldsControlOnItsDownAndItsUp()
    {
        var (host, page) = Open(p => new ContextTarget(p.Hears("L", Filled(200, 100)), _ => { }));
        var box = Listener(host);

        host.ContextRequest(box.X + 10, box.Y + 6, buttons: PointerButtons.Primary, modifiers: KeyModifiers.Control);

        page.Heard.Select(h => (h.Event.Phase, h.Event.Buttons, h.Event.Modifiers)).Should().Equal(
            (PointerPhase.Down, PointerButtons.Primary, KeyModifiers.Control),
            (PointerPhase.Up, PointerButtons.None, KeyModifiers.Control));
    }

    [Fact]
    public void AnAnsweredControlClick_HoversNothingUntilItsReleaseIsCancelled()
    {
        var (host, page) = Open(p => new ContextTarget(p.Hears("L", Filled(200, 100)), _ => { }));
        var box = Listener(host);

        host.ContextRequest(box.X + 10, box.Y + 6, buttons: PointerButtons.Primary, modifiers: KeyModifiers.Control);
        host.PointerMove(box.X + 20, box.Y + 6);
        host.PointerCancel();
        host.PointerMove(box.X + 30, box.Y + 6);

        page.Heard.Select(h => (h.Event.Phase, h.Event.Position.X)).Should().Equal(
            (PointerPhase.Down, 10f), (PointerPhase.Up, 10f), (PointerPhase.Hover, 30f));
    }

    [Fact]
    public void ASecondaryClickWhileAPressIsFollowed_KeepsThePressFollowed()
    {
        var (host, page) = Open(p => p.Hears("L", Filled(200, 100)));
        var box = Listener(host);

        host.PressDown(box.X + 10, box.Y + 6);
        host.ContextRequest(box.X + 20, box.Y + 6);
        host.PointerMove(box.X + 30, box.Y + 6);
        host.PressUp(box.X + 30, box.Y + 6);

        page.Heard.Select(h => (h.Event.Phase, h.Event.Buttons)).Should().Equal(
            (PointerPhase.Down, PointerButtons.Primary),
            (PointerPhase.Move, PointerButtons.Primary),
            (PointerPhase.Up, PointerButtons.None));
    }

    [Fact]
    public void ACancelledPress_IsHeardAsACancelWhereItWasLast()
    {
        var (host, page) = Open(p => p.Hears("L", Filled(200, 100)));
        var box = Listener(host);

        host.PressDown(box.X + 10, box.Y + 6, kind: PointerKind.Touch);
        host.PointerMove(box.X + 15, box.Y + 9, PointerKind.Touch);
        host.PointerCancel(PointerKind.Touch);
        host.PointerMove(box.X + 20, box.Y + 9, PointerKind.Touch);

        page.Heard.Select(h => (h.Event.Phase, h.Event.Position, h.Event.Kind)).Should().Equal(
            (PointerPhase.Down, new Point(10, 6), PointerKind.Touch),
            (PointerPhase.Move, new Point(15, 9), PointerKind.Touch),
            (PointerPhase.Cancel, new Point(15, 9), PointerKind.Touch));
    }

    /// <summary>Two listeners side by side, A and B.</summary>
    private static (PhotonHost Host, Page Page) TwoSideBySide() => Open(p =>
    {
        var row = new Row(gap: 0);
        row.Add(p.Hears("A", Filled(200, 100)));
        row.Add(p.Hears("B", Filled(200, 100)));
        return row;
    });

    [Fact]
    public void ASecondPressOnAnotherListener_CancelsTheFollowedOneWhereItWasLast_BeforeItIsHeard()
    {
        // A press goes down while another is still followed, its up never having arrived (#2427): the host follows one
        // press, so the one it was following ends with a cancel, as the gesture router ends a pointer that goes down
        // again, rather than being forgotten in the state its down left it in.
        var (host, page) = TwoSideBySide();
        var (a, b) = (Listener(host, 0), Listener(host, 1));

        host.PressDown(a.X + 10, a.Y + 6, kind: PointerKind.Touch);
        host.PointerMove(a.X + 15, a.Y + 9, PointerKind.Touch);
        host.PressDown(b.X + 30, b.Y + 20, kind: PointerKind.Touch);
        host.PressUp(b.X + 30, b.Y + 20);

        page.Heard.Select(h => (h.Who, h.Event.Phase, h.Event.Position)).Should().Equal(
            ("A", PointerPhase.Down, new Point(10, 6)),
            ("A", PointerPhase.Move, new Point(15, 9)),
            ("A", PointerPhase.Cancel, new Point(15, 9)),
            ("B", PointerPhase.Down, new Point(30, 20)),
            ("B", PointerPhase.Up, new Point(30, 20)));
    }

    [Fact]
    public void ASecondPressOnTheSameListener_CancelsTheFirst_ThenIsHeardAsANewPress()
    {
        var (host, page) = TwoSideBySide();
        var a = Listener(host, 0);

        host.PressDown(a.X + 10, a.Y + 6);
        host.PressDown(a.X + 40, a.Y + 6);
        host.PressUp(a.X + 40, a.Y + 6);

        page.Heard.Select(h => (h.Who, h.Event.Phase, h.Event.Position)).Should().Equal(
            ("A", PointerPhase.Down, new Point(10, 6)),
            ("A", PointerPhase.Cancel, new Point(10, 6)),
            ("A", PointerPhase.Down, new Point(40, 6)),
            ("A", PointerPhase.Up, new Point(40, 6)));
    }

    [Fact]
    public void TheCancelASecondPressSends_HoldsTheKeysHeldAsItWentDown()
    {
        // The keys the pointer last moved with were none: the cancel is told the ones held at the second press, the
        // moment it happens, as that press's own down is.
        var (host, page) = TwoSideBySide();
        var (a, b) = (Listener(host, 0), Listener(host, 1));

        host.PointerMove(a.X + 5, a.Y + 5);
        host.PressDown(a.X + 10, a.Y + 6);
        host.PressDown(b.X + 30, b.Y + 20, modifiers: KeyModifiers.Shift);

        page.Heard.Where(h => h.Event.Phase != PointerPhase.Hover)
            .Select(h => (h.Who, h.Event.Phase, h.Event.Modifiers)).Should().Equal(
                ("A", PointerPhase.Down, KeyModifiers.None),
                ("A", PointerPhase.Cancel, KeyModifiers.Shift),
                ("B", PointerPhase.Down, KeyModifiers.Shift));
    }

    [Fact]
    public void ASecondPressOutsideEveryListener_StillCancelsTheFollowedOne()
    {
        var (host, page) = TwoSideBySide();
        var a = Listener(host, 0);

        host.PressDown(a.X + 10, a.Y + 6, kind: PointerKind.Touch);
        host.PressDown(a.X + 10, a.Y + 300, kind: PointerKind.Touch);
        host.PressUp(a.X + 10, a.Y + 300);

        page.Heard.Select(h => (h.Who, h.Event.Phase)).Should().Equal(
            ("A", PointerPhase.Down),
            ("A", PointerPhase.Cancel));
    }

    /// <summary>Every event says how far the pointer went since its previous one (#1664), Flutter's <c>delta</c>: the
    /// move's travel, and zero on the down and the up.</summary>
    [Fact]
    public void EachEvent_CarriesTheTravelSinceThePrevious_AndTheDownAndTheUpNone()
    {
        var (host, page) = Open(p => p.Hears("L", Filled(200, 100)));
        var box = Listener(host);

        host.PressDown(box.X + 10, box.Y + 6);
        host.PointerMove(box.X + 14, box.Y + 6);
        host.PointerMove(box.X + 14, box.Y + 1);
        host.PressUp(box.X + 14, box.Y + 1);

        page.Heard.Select(h => (h.Event.Phase, h.Event.Delta)).Should().Equal(
            (PointerPhase.Down, Point.Zero),
            (PointerPhase.Move, new Point(4, 0)),
            (PointerPhase.Move, new Point(0, -5)),
            (PointerPhase.Up, Point.Zero));
    }

    /// <summary>A mouse drag on a listener that holds the pointer is held once it travels past the slop, not before,
    /// until its up (#1664), and while held the shell's moves go past the screen: the listener hears them whole.</summary>
    [Fact]
    public void AMouseDragOnAHoldingListener_IsHeldPastTheSlop_UntilItsUp()
    {
        var (host, page) = Open(p => p.Hears("L", Filled(200, 100), holds: true));
        var box = Listener(host);
        var slop = Touch.PressCancelSlop;

        host.PressDown(box.X + 50, box.Y + 50);
        host.HoldsPointer.Should().BeFalse("a press is not a drag yet");
        host.PointerMove(box.X + 50 - slop, box.Y + 50);
        host.HoldsPointer.Should().BeFalse("a press exactly at the slop is not past it");
        host.PointerMove(box.X + 50 - slop - 1, box.Y + 50);
        host.HoldsPointer.Should().BeTrue("past the slop the press is a drag, and a drag on this listener is held");

        // The shell hands where the pointer would be had the screen no edge: far left of it.
        host.PointerMove(box.X - 2000, box.Y + 50);
        host.HoldsPointer.Should().BeTrue();
        host.PressUp(box.X - 2000, box.Y + 50);
        host.HoldsPointer.Should().BeFalse("the hold ends with the press");

        var last = page.Heard[^2].Event;
        last.Phase.Should().Be(PointerPhase.Move);
        last.Position.Should().Be(new Point(-2000, 50));
        last.Delta.Should().Be(new Point(-2000 - (50 - slop - 1), 0));
        page.Heard.Where(h => h.Event.Phase == PointerPhase.Move).Sum(h => h.Event.Delta.X)
            .Should().Be(-2050, "the deltas add up to the whole travel");

        // The shell shows the cursor again where the hold began: the move there is no travel from the held position.
        host.PointerMove(box.X + 50 - slop - 1, box.Y + 50);
        page.Heard[^1].Event.Should().Match<PointerEvent>(e => e.Phase == PointerPhase.Hover && e.Delta == Point.Zero);
    }

    [Theory]
    [InlineData(PointerKind.Mouse, 5, true, "a click that moved within the slop")]
    [InlineData(PointerKind.Touch, 80, true, "a finger moves where it touches")]
    [InlineData(PointerKind.Stylus, 80, true, "a pen moves where it touches")]
    [InlineData(PointerKind.Mouse, 80, false, "the listener does not hold the pointer")]
    public void APressIsNeverHeld_WhenItIsNotAMouseDragOnAHoldingListener(PointerKind kind, float travel, bool holds,
        string because)
    {
        var (host, _) = Open(p => p.Hears("L", Filled(200, 100), holds: holds));
        var box = Listener(host);
        var held = false;

        host.PressDown(box.X + 50, box.Y + 50, kind: kind);
        for (var step = 1; step <= 4; step++)
        {
            host.PointerMove(box.X + 50 + travel * step / 4, box.Y + 50, kind);
            held |= host.HoldsPointer;
        }
        host.PressUp(box.X + 50 + travel, box.Y + 50, kind);

        held.Should().BeFalse(because);
    }

    /// <summary>Escape during a held drag ends the hold as a cancel (#1664): the listener hears the cancel and nothing
    /// more of the press, its up included, and the key is taken before anything else hears it.</summary>
    [Fact]
    public void EscapeDuringAHeldDrag_CancelsItForTheListener_WhichHearsNothingMore()
    {
        var (host, page) = Open(p => p.Hears("L", Filled(200, 100), holds: true));
        var box = Listener(host);

        host.PressDown(box.X + 50, box.Y + 50);
        host.PointerMove(box.X + 100, box.Y + 50);
        host.HoldsPointer.Should().BeTrue();

        host.KeyDown("Escape").Should().BeTrue("the hold takes Escape");
        host.HoldsPointer.Should().BeFalse();
        host.PointerMove(box.X + 120, box.Y + 50);
        host.PressUp(box.X + 120, box.Y + 50);

        page.Heard.Select(h => h.Event.Phase).Should().Equal(
            PointerPhase.Down, PointerPhase.Move, PointerPhase.Cancel);
        page.Heard[^1].Event.Position.Should().Be(new Point(100, 50), "the cancel is where the press was last");
    }

    /// <summary>A press that goes down while a hold is still on, its own press having ended where the shell did not
    /// see it, ends that hold, and its first move is measured from its own down.</summary>
    [Fact]
    public void APressOverAStaleHold_EndsIt_AndItsFirstMoveIsMeasuredFromItsDown()
    {
        var (host, page) = Open(p => p.Hears("L", Filled(200, 100), holds: true));
        var box = Listener(host);
        host.PressDown(box.X + 50, box.Y + 50);
        host.PointerMove(box.X + 100, box.Y + 50);
        host.HoldsPointer.Should().BeTrue();

        host.PressDown(box.X + 20, box.Y + 20);
        host.HoldsPointer.Should().BeFalse();
        host.PointerMove(box.X + 30, box.Y + 20);

        page.Heard[^1].Event.Delta.Should().Be(new Point(10, 0));
    }

    [Fact]
    public void TheSystemTakingAHeldDragAway_EndsTheHold()
    {
        var (host, page) = Open(p => p.Hears("L", Filled(200, 100), holds: true));
        var box = Listener(host);

        host.PressDown(box.X + 50, box.Y + 50);
        host.PointerMove(box.X + 100, box.Y + 50);
        host.PointerCancel();

        host.HoldsPointer.Should().BeFalse();
        page.Heard[^1].Event.Phase.Should().Be(PointerPhase.Cancel);
    }

    [Fact]
    public void AFrameWithNoListener_RecordsNothingForThem()
    {
        var (host, _) = Open(_ => Filled(200, 100));

        host.LastFrame!.PointerTargets.Should().BeEmpty();
    }
}
