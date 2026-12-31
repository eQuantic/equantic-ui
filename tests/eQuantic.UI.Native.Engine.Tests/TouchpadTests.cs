using System.Runtime.Versioning;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Shell.Windows;
using eQuantic.UI.Primitives;
using FluentAssertions;
using static eQuantic.UI.Primitives.PointerPhase;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What the Windows shell makes of the messages of a touchpad (#1662): the fingers Windows 11 24H2 tells, the wheel it sends
/// beside them, and the wheel alone of an older one. The messages are the ones Windows sent a real window
/// (<see cref="TouchpadWindowTests"/> has it send them again).
/// </summary>
[SupportedOSPlatform("windows")]
public class TouchpadTests
{
    private sealed class Pad(bool tellsFingers = true, bool panZooms = true)
    {
        private readonly PanZoomStage _stage = new(panZooms);
        private readonly Touchpad _touchpad = new(tellsFingers);

        private PhotonHost Host => _stage.Host;

        public List<PointerEvent> Heard => _stage.Heard;

        public PointerPhase[] Phases => _stage.Phases;

        public PanZoomReading Last => _stage.Last;

        public float Scrolled => _stage.Scrolled;

        public double Now { get; set; } = 1000;

        /// <summary>The modifiers Windows says are down.</summary>
        public KeyModifiers Holding { get; set; }

        public void Land(uint id, int across, int down, bool first = false) =>
            _touchpad.Down(Host, id, first, across, down, 50, 20, Holding, Now);

        public void Lift(uint id) => _touchpad.Up(Host, id, Holding, Now);

        public void Go(uint id, int across, int down) => _touchpad.Move(Host, id, across, down, Holding, Now);

        public bool Has(uint id) => _touchpad.Has(id);

        public KeyModifiers Held(KeyModifiers down) => _touchpad.Held(down, Now);

        /// <summary>One report of the first two fingers.</summary>
        public void Report((int X, int Y) one, (int X, int Y) two)
        {
            Now += 12;
            Go(1, one.X, one.Y);
            Go(2, two.X, two.Y);
        }

        public bool Wheel(float down, int notch, KeyModifiers? holding = null)
        {
            Now += 12;
            return _touchpad.Wheel(Host, 50, 20, 0, down, notch, holding ?? Holding, Now);
        }

        public void Quiet() => _touchpad.Quiet(Host, KeyModifiers.None);

        public void LandTwo((int X, int Y) one, (int X, int Y) two)
        {
            Land(1, one.X, one.Y, first: true);
            Land(2, two.X, two.Y);
        }
    }

    [WindowsFact]
    public void TwoFingersThatSwipe_CarryTheContentByTheWheel_AndNeitherScaleNorTurnItByTheirTremor()
    {
        var pad = new Pad();

        pad.LandTwo((3000, 2000), (5000, 2000));
        pad.Report((3010, 2060), (4960, 2080));
        pad.Wheel(-8, 20);
        pad.Report((2980, 2160), (5020, 2110));
        pad.Wheel(-7, 18);
        pad.Lift(1);
        pad.Lift(2);

        pad.Phases.Should().Equal(PanZoomStart, PanZoomUpdate, PanZoomUpdate, PanZoomEnd);
        pad.Last.Should().Be(new PanZoomReading(new Point(0, 15), Point.Zero, 1, 0));
    }

    /// <summary>The scale starts once each finger took its two millimetres, and is counted from there: 2000 apart becomes 2500
    /// on the way past the slop, and twice that at the end.</summary>
    [WindowsFact]
    public void TwoFingersThatPart_ScaleFromPastTheSlop_WithoutAJump()
    {
        var pad = new Pad();

        pad.LandTwo((4000, 3000), (6000, 3000));
        pad.Report((3850, 3000), (6150, 3000));
        pad.Report((3750, 3000), (6250, 3000));
        pad.Phases.Should().Equal([PanZoomStart], "neither report is past the slop, and the one that passes it scales nothing");
        pad.Report((3125, 3000), (6875, 3000));
        pad.Last.Scale.Should().BeApproximately(1.5f, 0.0001f);
        pad.Report((2500, 3000), (7500, 3000));
        pad.Last.Scale.Should().BeApproximately(2f, 0.0001f);
        pad.Last.Rotation.Should().Be(0);
    }

    [WindowsFact]
    public void TwoFingersThatTurn_TurnTheContentClockwise_ThroughTheHalfTurnToo()
    {
        var pad = new Pad();
        (int, int) At(double degrees, int side) => ((int)Math.Round(5000 + side * 1500 * Math.Cos(degrees * Math.PI / 180)),
            (int)Math.Round(3000 + side * 1500 * Math.Sin(degrees * Math.PI / 180)));

        // The second finger's angle from the first goes over 180 degrees, where it becomes -180.
        pad.LandTwo(At(160, -1), At(160, 1));
        for (var degrees = 170; degrees <= 220; degrees += 10) pad.Report(At(degrees, -1), At(degrees, 1));

        pad.Last.Rotation.Should().BeApproximately((float)(50 * Math.PI / 180), 0.002f, "the first ten degrees took the slop");
        pad.Last.Scale.Should().Be(1);
    }

    [WindowsFact]
    public void APinchsWheel_ScrollsNothing_AndTheFingersAloneSayTheScale()
    {
        var pad = new Pad();

        pad.LandTwo((4000, 3000), (6000, 3000));
        pad.Wheel(-48, 120, KeyModifiers.Command);

        pad.Phases.Should().Equal(PanZoomStart);
        pad.Scrolled.Should().Be(0);
    }

    /// <summary>A quick swipe says more than a notch at once. A wheel's notch would glide there, over frames.</summary>
    [WindowsFact]
    public void AQuickSwipe_IsWhereItTookTheList_AtTheNextFrame_AndSoIsWhatItsFlickLeaves()
    {
        var pad = new Pad();

        pad.LandTwo((3000, 4000), (5000, 4000));
        pad.Wheel(196, -490);
        pad.Scrolled.Should().Be(196);
        pad.Lift(1);
        pad.Lift(2);
        pad.Wheel(98, -245);
        pad.Now += 80;
        pad.Wheel(60, -150);

        pad.Scrolled.Should().Be(354);
        pad.Phases.Should().Equal([PanZoomStart, PanZoomUpdate, PanZoomEnd], "the gesture ended as the fingers lifted");
    }

    [WindowsFact]
    public void AMousesWheel_IsAMouses_OnceTheTouchpadIsQuiet()
    {
        var pad = new Pad();
        pad.LandTwo((3000, 4000), (5000, 4000));
        pad.Lift(1);
        pad.Lift(2);
        pad.Heard.Clear();
        pad.Now += 200;

        pad.Wheel(48, -120).Should().BeFalse();
        pad.Wheel(6, -15).Should().BeFalse("a fine wheel says less than a notch, and no finger is on the touchpad");

        pad.Heard.Select(e => (e.Phase, e.Kind)).Should().Equal(
            (PointerPhase.Scroll, PointerKind.Mouse), (PointerPhase.Scroll, PointerKind.Mouse));
    }

    [WindowsFact]
    public void AThirdFinger_ChangesNothing_AndTakesTheGestureOnFromWhereItIs()
    {
        var pad = new Pad();

        pad.LandTwo((3000, 3000), (5000, 3000));
        pad.Land(3, 9000, 3000);
        pad.Report((3000, 3000), (5000, 3000));
        pad.Lift(2);
        pad.Go(3, 9010, 3000);
        pad.Go(3, 9020, 3000);
        pad.Phases.Should().Equal(PanZoomStart);

        pad.Lift(3);
        pad.Phases.Should().Equal(PanZoomStart, PanZoomEnd);
    }

    [WindowsFact]
    public void FingersLostWithoutTheirLift_EndTheirGesture_AsAnotherHandLands()
    {
        var pad = new Pad();

        pad.LandTwo((3000, 3000), (5000, 3000));
        pad.Land(7, 1000, 1000, first: true);
        pad.Phases.Should().Equal(PanZoomStart, PanZoomEnd);
        pad.Land(8, 2000, 1000);

        pad.Phases.Should().Equal(PanZoomStart, PanZoomEnd, PanZoomStart);
    }

    /// <summary>Windows before 11 24H2, and a touchpad whose driver makes a wheel: a wheel of less than a notch.</summary>
    [WindowsFact]
    public void AWheelAlone_IsAGesture_UntilItIsQuiet()
    {
        var pad = new Pad(tellsFingers: false);

        pad.Wheel(-2, 5).Should().BeTrue("the shell waits to say it is quiet");
        pad.Wheel(-60, 150).Should().BeTrue();
        pad.Quiet();
        pad.Quiet();

        pad.Phases.Should().Equal(PanZoomStart, PanZoomUpdate, PanZoomUpdate, PanZoomEnd);
        pad.Last.Pan.Should().Be(new Point(0, 62));
    }

    /// <summary>The same messages a mouse's wheel sends with the Control key held, key and all, so they are heard as
    /// those.</summary>
    [WindowsFact]
    public void APinchNoFingerTells_IsAWheelWithControlHeld()
    {
        var pad = new Pad(tellsFingers: false);

        pad.Wheel(-48, 120, KeyModifiers.Command).Should().BeFalse();

        var heard = pad.Heard.Should().ContainSingle().Subject;
        (heard.Phase, heard.Kind, heard.Modifiers).Should().Be((PointerPhase.Scroll, PointerKind.Mouse, KeyModifiers.Command));
    }

    [WindowsFact]
    public void TheControlKeyWindowsPressesForAPinch_IsNoOnes()
    {
        var pad = new Pad();

        pad.LandTwo((4000, 3000), (6000, 3000));
        pad.Held(KeyModifiers.Command | KeyModifiers.Shift).Should().Be(KeyModifiers.Shift);
        pad.Holding = KeyModifiers.Command;
        pad.Report((3000, 3000), (7000, 3000));
        pad.Report((2000, 3000), (8000, 3000));
        pad.Lift(1);
        pad.Held(KeyModifiers.Command).Should().Be(KeyModifiers.None, "Windows lifts the key a little after the fingers");
        pad.Heard.Should().OnlyContain(e => e.Modifiers == KeyModifiers.None);

        pad.Now += 200;
        pad.Held(KeyModifiers.Command).Should().Be(KeyModifiers.Command, "the gesture is over");
    }

    /// <summary>Windows presses the key for a pinch alone, so one that goes down while a swipe's flick goes on is a person's: the
    /// list goes on, and the key is heard.</summary>
    [WindowsFact]
    public void TheControlKeyAPersonPressesDuringAFlick_IsTheirs_AndStopsNothing()
    {
        var pad = new Pad();

        pad.LandTwo((3000, 4000), (5000, 4000));
        pad.Wheel(100, -250);
        pad.Lift(1);
        pad.Lift(2);
        pad.Wheel(40, -100, KeyModifiers.Command);

        pad.Scrolled.Should().Be(140);
        pad.Held(KeyModifiers.Command).Should().Be(KeyModifiers.Command);
    }

    /// <summary>Windows says of a finger it takes away only its id (<c>WM_POINTERCAPTURECHANGED</c>).</summary>
    [WindowsFact]
    public void AFingerTakenAway_IsKnownByItsId_AndEndsTheGesture()
    {
        var pad = new Pad();

        pad.LandTwo((3000, 4000), (5000, 4000));
        (pad.Has(2), pad.Has(9)).Should().Be((true, false));
        pad.Lift(2);

        pad.Has(2).Should().BeFalse();
        pad.Phases.Should().Equal(PanZoomStart, PanZoomEnd);
    }

    /// <summary>Control held before the fingers land is a person's: a swipe scrolls with it, and a pinch is still a
    /// pinch.</summary>
    [WindowsFact]
    public void TheControlKeyAPersonHolds_IsTold_AndAPinchIsStillOne()
    {
        var pad = new Pad { Holding = KeyModifiers.Command };

        pad.LandTwo((4000, 3000), (6000, 3000));
        pad.Wheel(8, -20);
        pad.Heard.Should().HaveCount(2).And.OnlyContain(e => e.Modifiers == KeyModifiers.Command);
        pad.Scrolled.Should().Be(8);

        pad.Report((3000, 3000), (7000, 3000));
        pad.Wheel(-48, 120);
        pad.Scrolled.Should().Be(8);
    }

    [WindowsFact]
    public void AListenerThatHearsNoGesture_HearsTheTouchpadScroll()
    {
        var pad = new Pad(panZooms: false);

        pad.LandTwo((3000, 4000), (5000, 4000));
        pad.Wheel(196, -490);
        pad.Lift(1);
        pad.Wheel(98, -245);

        pad.Heard.Select(e => (e.Phase, e.Kind, e.ScrollDelta.Y)).Should().Equal(
            (PointerPhase.Scroll, PointerKind.Trackpad, 196f), (PointerPhase.Scroll, PointerKind.Trackpad, 98f));
    }
}
