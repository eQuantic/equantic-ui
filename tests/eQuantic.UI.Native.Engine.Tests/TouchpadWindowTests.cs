using System.Runtime.Versioning;
using eQuantic.UI.Primitives;
using FluentAssertions;
using static eQuantic.UI.Native.Engine.Tests.SyntheticPointer;
using static eQuantic.UI.Native.Shell.Windows.Win32;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Two fingers on a touchpad Windows makes itself, over a real window (#1662): what Windows sends of a swipe, a pinch and a
/// turn reaches a listener as one gesture, and the list under it scrolls by the swipe alone.
/// <para>
/// It takes the machine's pointer, so it runs only where the host allows it (<see cref="PointerDrivenWindowsFactAttribute"/>),
/// on Windows 11 24H2 and later, which is where Windows makes a touchpad and tells its fingers.
/// </para>
/// </summary>
[SupportedOSPlatform("windows")]
public class TouchpadWindowTests
{
    /// <summary>A viewer over a list that starts in its middle, so it can go both ways.</summary>
    private sealed class Viewer : StatefulComponent
    {
        private readonly object _gate = new();
        private readonly List<PointerEvent> _heard = [];
        private volatile float _offset;
        private volatile int _controls;

        /// <summary>How many times the Control key was heard, whoever pressed it.</summary>
        public int Controls => _controls;

        /// <summary>Where the list is.</summary>
        public float Offset => _offset;

        public PointerEvent[] Take()
        {
            lock (_gate)
            {
                var taken = _heard.ToArray();
                _heard.Clear();
                return taken;
            }
        }

        private void Hear(PointerEvent e)
        {
            lock (_gate) _heard.Add(e);
        }

        public override VisualNode Build(ComponentContext context) =>
            new Shortcut(View(), new KeyChord("Control", KeyModifiers.Command), () => _controls++);

        private Listener View() =>
            new(new Box(new BoxStyle { Width = 300, Height = 300 })
            {
                Child = new ScrollView(new Box(new BoxStyle
                {
                    Width = 300, Height = 9000, Background = new ColorToken(Color.FromRgb(0x20, 0x60, 0x80)),
                }))
                {
                    Offset = 2000,
                    OnScrolled = offset => _offset = offset,
                },
            })
            {
                OnPointerScroll = Hear,
                OnPointerPanZoomStart = Hear,
                OnPointerPanZoomUpdate = Hear,
                OnPointerPanZoomEnd = Hear,
            };
    }

    /// <summary>Moves two fingers through <paramref name="steps"/> reports, each where <paramref name="at"/> says at that part
    /// of the way, and waits for what a flick would leave.</summary>
    private static void Gesture(SyntheticPointer touchpad, int steps, Func<double, ((double X, double Y) One, (double X, double Y) Two)> at)
    {
        void Tell(double part, Does does)
        {
            var (one, two) = at(part);
            touchpad.Together((new POINT { X = (int)one.X, Y = (int)one.Y }, does), (new POINT { X = (int)two.X, Y = (int)two.Y }, does));
        }

        Tell(0, Does.Press);
        for (var step = 1; step <= steps; step++)
        {
            Thread.Sleep(12);
            Tell(step / (double)steps, Does.Stay);
        }
        Thread.Sleep(12);
        Tell(1, Does.Lift);
        Thread.Sleep(700);
    }

    /// <summary>
    /// Opens the viewer under the cursor and drives it with a touchpad. Windows takes a while to know a device it has just
    /// been given, and does nothing of its fingers until then, so two swipe to and fro until the viewer hears them.
    /// </summary>
    private static void Drive(Action<Viewer, SyntheticPointer, DrivenWindow> drive)
    {
        var page = new Viewer();
        DrivenWindow.Run(page, 300, 300, window =>
        {
            using var touchpad = SyntheticPointer.Touchpad();
            var over = window.OnScreen(150, 150);
            SetCursorPos(over.X, over.Y);
            for (var tries = 0; page.Take().Length == 0; tries++)
            {
                tries.Should().BeLessThan(10, "Windows tells the window of the touchpad's fingers");
                Gesture(touchpad, 10, part => ((3000, 2000 + 500 * part), (5000, 2000 + 500 * part)));
            }
            drive(page, touchpad, window);
        });
    }

    private static void ShouldBeOneGesture(PointerEvent[] heard)
    {
        heard.Should().OnlyContain(e => e.Kind == PointerKind.Trackpad && e.Phase != PointerPhase.Scroll
            && e.Modifiers == KeyModifiers.None);
        heard[0].Phase.Should().Be(PointerPhase.PanZoomStart);
        heard[0].Position.Should().Be(new Point(150, 150), "the gesture is where the cursor is");
        heard[^1].Phase.Should().Be(PointerPhase.PanZoomEnd);
        heard[1..^1].Should().NotBeEmpty().And.OnlyContain(e => e.Phase == PointerPhase.PanZoomUpdate);
    }

    [PointerDrivenWindowsFact]
    public void ASwipe_APinchAndATurn_ReachAListener_AndOnlyTheSwipeScrollsTheList()
    {
        Drive((page, touchpad, window) =>
        {
            window.InFront.Should().BeTrue("the keyboard's messages go to the window in front");
            var before = page.Offset;
            Gesture(touchpad, 25, part => ((3000, 2000 + 1500 * part), (5000, 2000 + 1500 * part)));
            var heard = page.Take();
            ShouldBeOneGesture(heard);
            var carried = heard[^1].PanZoom;
            Math.Abs(carried.Pan.Y).Should().BeGreaterThan(50, "fifteen millimetres scroll a good part of the list");
            (carried.Scale, carried.Rotation, carried.Pan.X).Should().Be((1f, 0f, 0f));
            (before - page.Offset).Should().BeApproximately(carried.Pan.Y, 0.1f * Math.Abs(carried.Pan.Y),
                "the list went where the gesture carried it, and by the last of it, which Windows sends after the lift");

            before = page.Offset;
            Gesture(touchpad, 25, part => ((4500 - 2000 * part, 3000), (5500 + 2000 * part, 3000)));
            heard = page.Take();
            ShouldBeOneGesture(heard);
            heard[^1].PanZoom.Scale.Should().BeInRange(2.5f, 5f, "the fingers part to five times, less the slop at the start");
            (heard[^1].PanZoom.Pan, heard[^1].PanZoom.Rotation).Should().Be((Point.Zero, 0f));
            page.Offset.Should().Be(before, "a pinch scrolls nothing");
            page.Controls.Should().Be(0, "Windows pressed the Control key to make the pinch's wheel");

            Gesture(touchpad, 40, part =>
            {
                var (across, down) = (1500 * Math.Cos(part * Math.PI / 2), 1500 * Math.Sin(part * Math.PI / 2));
                return ((5000 - across, 3000 - down), (5000 + across, 3000 + down));
            });
            heard = page.Take();
            ShouldBeOneGesture(heard);
            heard[^1].PanZoom.Rotation.Should().BeInRange(1.2f, 1.6f, "a quarter turn clockwise, less the slop at the start");
            heard[^1].PanZoom.Scale.Should().BeApproximately(1f, 0.05f);
        });
    }

    [PointerDrivenWindowsFact]
    public void WhatAFlickLeaves_ScrollsTheList_AfterTheGestureEnded()
    {
        Drive((page, touchpad, _) =>
        {
            var before = page.Offset;

            Gesture(touchpad, 8, part => ((3000, 4000 - 2400 * part), (5000, 4000 - 2400 * part)));

            var heard = page.Take();
            ShouldBeOneGesture(heard);
            Math.Abs(page.Offset - before).Should().BeGreaterThan(Math.Abs(heard[^1].PanZoom.Pan.Y) + 1,
                "the list goes on after the fingers lifted, and the viewer does not");
        });
    }
}
