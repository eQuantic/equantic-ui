using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;
using static eQuantic.UI.Primitives.PointerPhase;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A trackpad's gesture reaches a listener on Photon (#1662), driven through the host as a shell drives it: the gesture's
/// start and end, the scroll that carries it, and what it scaled and turned. <c>dom/wheel-listener.spec.ts</c> proves the same
/// cases for the web.
/// </summary>
public class PanZoomHostTests
{
    private static void Swipe(PhotonHost host, float down, float across = 0, float x = 50) =>
        host.ScrollBy(x, 20, across, down, stepped: false, kind: PointerKind.Trackpad);

    [Fact]
    public void ASwipe_IsAGestureThatCarriesTheContent_AndNoScroll()
    {
        var stage = new PanZoomStage();
        var host = stage.Host;

        host.PanZoomStart(50, 20, KeyModifiers.Shift, timeMs: 100);
        host.ScrollBy(50, 20, 4, 30, stepped: false, timeMs: 110, kind: PointerKind.Trackpad);
        host.ScrollBy(50, 20, 0, 20, stepped: false, timeMs: 120, kind: PointerKind.Trackpad);
        host.PanZoomEnd(timeMs: 130);

        PointerEvent Told(PointerPhase phase, double at, PanZoomReading reading, KeyModifiers held = KeyModifiers.None) =>
            new(phase, new Point(50, 20), Point.Zero, PointerKind.Trackpad, PointerButtons.None, held, 1, Point.Zero, at, default,
                reading);
        stage.Heard.Should().Equal(
            Told(PanZoomStart, 100, PanZoomReading.None, KeyModifiers.Shift),
            Told(PanZoomUpdate, 110, new PanZoomReading(new Point(-4, -30), new Point(-4, -30), 1, 0)),
            Told(PanZoomUpdate, 120, new PanZoomReading(new Point(-4, -50), new Point(0, -20), 1, 0)),
            Told(PanZoomEnd, 130, new PanZoomReading(new Point(-4, -50), Point.Zero, 1, 0)));
        stage.Scrolled.Should().Be(50, "a listener takes nothing from the list it holds");
    }

    [Fact]
    public void APinchAndATurn_AccumulateSinceTheStart_AndScrollNothing()
    {
        var stage = new PanZoomStage();
        var host = stage.Host;

        host.PanZoomStart(50, 20);
        host.PanZoomUpdate(2f, 0.25f);
        host.PanZoomUpdate(1.5f, -0.5f);
        host.PanZoomUpdate(1f, 0f);

        stage.Heard.Select(e => (e.Phase, e.PanZoom.Scale, e.PanZoom.Rotation)).Should().Equal(
            (PanZoomStart, 1f, 0f), (PanZoomUpdate, 2f, 0.25f), (PanZoomUpdate, 3f, -0.25f));
        stage.Scrolled.Should().Be(0);
    }

    [Fact]
    public void AListenerThatHearsNoGesture_HearsTheSwipeAsATrackpadsScroll_AndNoPinch()
    {
        var stage = new PanZoomStage(panZooms: false);
        var host = stage.Host;

        host.PanZoomStart(50, 20);
        Swipe(host, 30);
        host.PanZoomUpdate(2f, 0.5f);
        host.PanZoomEnd();

        var heard = stage.Heard.Should().ContainSingle().Subject;
        (heard.Phase, heard.Kind, heard.ScrollDelta).Should().Be((PointerPhase.Scroll, PointerKind.Trackpad, new Point(0, 30)));
        heard.PanZoom.Should().Be(PanZoomReading.None);
    }

    [Fact]
    public void AWheel_IsAMousesScroll_EvenWhileAGestureGoesOn()
    {
        var stage = new PanZoomStage();
        var host = stage.Host;

        host.PanZoomStart(50, 20);
        stage.Heard.Clear();
        host.ScrollBy(50, 20, 0, 48);

        stage.Heard.Select(e => (e.Phase, e.Kind)).Should().Equal((PointerPhase.Scroll, PointerKind.Mouse));
    }

    /// <summary>What a flick leaves moves the list and is no gesture: a viewer heard the fingers lift.</summary>
    [Fact]
    public void WhatAFlickLeaves_ScrollsTheList_AndTellsTheListenerNothing()
    {
        var stage = new PanZoomStage();
        var host = stage.Host;
        host.PanZoomStart(50, 20);
        host.PanZoomEnd();
        stage.Heard.Clear();

        Swipe(host, 40);

        stage.Heard.Should().BeEmpty();
        stage.Scrolled.Should().Be(40);
    }

    [Fact]
    public void AGesture_IsHeardWhereItBegan_ToItsEnd_AndNowhereElse()
    {
        var stage = new PanZoomStage();
        var host = stage.Host;

        host.PanZoomStart(250, 20);
        Swipe(host, 10);
        host.PanZoomEnd();
        stage.Heard.Should().BeEmpty("it began beside the listener");

        host.PanZoomStart(50, 20);
        Swipe(host, 10, x: 250);
        host.PanZoomEnd();
        stage.Heard.Select(e => (e.Phase, e.Position.X)).Should().Equal((PanZoomStart, 50f), (PanZoomUpdate, 250f), (PanZoomEnd, 250f));
    }

    [Fact]
    public void AGestureThatNeverEnded_EndsAsTheNextBegins()
    {
        var stage = new PanZoomStage();
        var host = stage.Host;

        host.PanZoomStart(50, 20);
        host.PanZoomUpdate(2f, 0);
        host.PanZoomStart(50, 20);
        host.PanZoomUpdate(3f, 0);

        stage.Heard.Select(e => (e.Phase, e.PanZoom.Scale)).Should().Equal(
            (PanZoomStart, 1f), (PanZoomUpdate, 2f), (PanZoomEnd, 2f), (PanZoomStart, 1f), (PanZoomUpdate, 3f));
    }

    [Fact]
    public void WhatAShellSaysWithoutAGesture_TellsNothing()
    {
        var stage = new PanZoomStage();
        var host = stage.Host;

        host.PanZoomUpdate(2f, 1f);
        host.PanZoomEnd();

        stage.Heard.Should().BeEmpty();
    }
}
