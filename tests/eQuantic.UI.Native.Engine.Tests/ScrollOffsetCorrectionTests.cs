using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// <see cref="ScrollView.OffsetCorrection"/> on Photon (#2067): a running total whose changes the view moves by, a glide
/// in flight with them. The browser's half is in <c>scroll-viewport.spec.ts</c>.
/// </summary>
public class ScrollOffsetCorrectionTests
{
    private const float Width = 300;
    private const float Height = 200;

    /// <summary>3000 points in a view of 200 that starts 1000 down, built with whatever total the test hands it
    /// last.</summary>
    private sealed class Corrected : StatefulComponent
    {
        private float _total;
        private ScrollRequest? _request;
        public float Reported = -1;

        public Corrected(float total = 0) => _total = total;

        public void Correct(float total, ScrollRequest? request = null) => SetState(() =>
        {
            _total = total;
            _request = request;
        });

        public override VisualNode Build(ComponentContext context) =>
            new ScrollView(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 3000 }))
            {
                Height = SizeValue.Fill,
                Offset = 1000,
                OffsetCorrection = _total,
                Request = _request,
                OnScrolled = offset => Reported = offset,
            };
    }

    private static PhotonHost Open(Corrected view)
    {
        var host = new PhotonHost(view, PhotonTheme.Instance, TestSettings.Light, Width, Height) { SmoothScroll = false };
        host.RenderFrame(new DisplayListBuilder());
        return host;
    }

    private static float After(PhotonHost host, Corrected view, float total, ScrollRequest? request = null)
    {
        view.Correct(total, request);
        host.RenderFrame(new DisplayListBuilder());
        return view.Reported;
    }

    [Fact]
    public void TheViewMovesByEachChangeOfTheTotal_Once()
    {
        var view = new Corrected();
        var host = Open(view);
        view.Reported.Should().Be(1000);

        After(host, view, 200).Should().Be(1200);
        After(host, view, 200).Should().Be(1200, "the same total built again moves nothing");

        host.ScrollBy(Width / 2, Height / 2, 0, -100).Should().BeTrue();
        After(host, view, 200).Should().Be(1100, "and leaves where the reader scrolled to");
        After(host, view, 150).Should().Be(1050);
    }

    [Fact]
    public void TheValueAViewIsFirstDrawnWith_MovesNothing()
    {
        var view = new Corrected(200);
        var host = Open(view);
        view.Reported.Should().Be(1000);

        After(host, view, 250).Should().Be(1050);
    }

    [Fact]
    public void ACorrectionGoesBeforeARequest_WhichHasTheLastWord()
    {
        var view = new Corrected();
        var host = Open(view);
        var request = new ScrollRequest(1) { Offset = 300 };

        After(host, view, 80, request).Should().Be(300);
        After(host, view, 90, request).Should().Be(310, "the request was honoured, so the next change moves from it");
    }

    [Fact]
    public void ACorrectionPastTheContent_StopsAtItsEnd()
    {
        var view = new Corrected();
        var host = Open(view);

        After(host, view, 10_000).Should().Be(3000 - Height);
    }

    /// <summary>
    /// What the view could not take past its end is not counted as taken, as a browser's scroller does not count it:
    /// the next change of the total is measured from where the view stands. Counted as asked, a total that came back
    /// from 10 000 to 1 700 would have moved the view 8 300 back, to its start.
    /// </summary>
    [Fact]
    public void WhatTheViewCouldNotTakePastItsEnd_IsNotCountedAsTaken()
    {
        var view = new Corrected();
        var host = Open(view);
        After(host, view, 10_000).Should().Be(3000 - Height);

        After(host, view, 1700).Should().Be(2700, "it took 1800 of the 10 000, and 1700 is 100 less");
    }

    /// <summary>A finger's scroll is counted from where the press started, so a correction under it moves that start
    /// too: left where it was, the next step of the finger would undo the correction.</summary>
    [Fact]
    public void AScrollUnderAFingerGoesOn_FromWhereTheCorrectionLeftIt()
    {
        var view = new Corrected();
        var host = Open(view);
        host.PressDown(Width / 2, 150, kind: PointerKind.Touch);
        host.PointerMove(Width / 2, 100, PointerKind.Touch);
        host.RenderFrame(new DisplayListBuilder(), 16);
        view.Reported.Should().Be(1050, "the finger went up 50, and the content with it");

        After(host, view, 80).Should().Be(1130);

        host.PointerMove(Width / 2, 90, PointerKind.Touch);
        host.RenderFrame(new DisplayListBuilder(), 48);
        view.Reported.Should().Be(1140, "ten points more of the same scroll");
    }

    [Fact]
    public void AGlideGoesOn_ItsDestinationMovedByTheSameAmount()
    {
        var view = new Corrected();
        var host = Open(view);
        // A wheel's glide starts from the offset the host holds, and it holds one only once something has moved the
        // view: so it is moved and moved back first. The clock reads SmoothScroll when a frame is drawn.
        host.ScrollBy(Width / 2, Height / 2, 0, 1).Should().BeTrue();
        host.ScrollBy(Width / 2, Height / 2, 0, -1).Should().BeTrue();
        host.SmoothScroll = true;
        var now = 1000f;
        host.RenderFrame(new DisplayListBuilder(), now);

        // From 1000 toward 400.
        host.ScrollBy(Width / 2, Height / 2, 0, -600).Should().BeTrue();
        for (var frame = 0; frame < 3; frame++) host.RenderFrame(new DisplayListBuilder(), now += 16);
        var onTheWay = view.Reported;
        onTheWay.Should().BeGreaterThan(400).And.BeLessThan(1000, "the glide is in flight");

        view.Correct(80);
        for (var frame = 0; frame < 500 && host.NeedsRender; frame++)
            host.RenderFrame(new DisplayListBuilder(), now += 16);

        view.Reported.Should().Be(480);
        host.NeedsRender.Should().BeFalse("the glide landed");
    }
}
