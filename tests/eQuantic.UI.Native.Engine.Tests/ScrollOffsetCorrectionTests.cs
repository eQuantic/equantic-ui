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

    /// <summary>3000 points in a view of 200 that starts 1000 down, built with whatever total and content the test hands
    /// it last.</summary>
    private sealed class Corrected : StatefulComponent
    {
        private float? _total;
        private ScrollRequest? _request;
        private float _content = 3000;
        private ScrollAxis _axis = ScrollAxis.Vertical;
        public float Reported = -1;

        public Corrected(float? total = 0) => _total = total;

        public void Correct(float total, ScrollRequest? request = null) => SetState(() =>
        {
            _total = total;
            _request = request;
        });

        public void Resize(float content) => SetState(() => _content = content);

        public void Turn(float total) => SetState(() => (_axis, _total) = (ScrollAxis.Horizontal, total));

        public override VisualNode Build(ComponentContext context) =>
            new ScrollView(new Box(new BoxStyle { Width = _content, Height = _content }), _axis)
            {
                Width = SizeValue.Fill,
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

    /// <summary>A view that states no total takes no correction, so the counting starts at the first one it states.
    /// Read as a total of 0, the 200 would have moved it.</summary>
    [Fact]
    public void AViewThatStatesNoTotal_StartsAtTheFirstOneItStates()
    {
        var view = new Corrected(null);
        var host = Open(view);

        After(host, view, 200).Should().Be(1000);
        After(host, view, 250).Should().Be(1050);
    }

    /// <summary>A view that turns to the other axis starts at its own offset there (#2641), so the total it turns with is
    /// the first one: counted from the axis it left, the 300 would have moved it the moment it turned.</summary>
    [Fact]
    public void AViewThatTurns_CountsFromTheTotalItTurnsWith()
    {
        var view = new Corrected();
        var host = Open(view);
        After(host, view, 200).Should().Be(1200);

        view.Turn(500);
        host.RenderFrame(new DisplayListBuilder());
        view.Reported.Should().Be(1000);

        After(host, view, 560).Should().Be(1060);
    }

    /// <summary>A frame can measure a view more than once, and only the one it keeps says how much its content grew. A box
    /// at least 500 wide in a row of 300 measures what a <see cref="LayoutBuilder"/> builds in the row's unbounded room
    /// first: counted there, the 700 of that room moved the view, and the next measure moved it back past its start.</summary>
    [Fact]
    public void AViewMeasuredInTwoRooms_TakesTheCorrectionOfTheOneItKeeps()
    {
        var reported = -1f;
        VisualNode Build(BoxConstraints room) =>
            new ScrollView(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 3000 }))
            {
                Height = SizeValue.Fill, Offset = 300, OffsetCorrection = room.MaxWidth >= 600 ? 700 : 0,
                OnScrolled = offset => reported = offset,
            };
        var host = new PhotonHost(
            new Row { new Box(new BoxStyle { MinWidth = 500, Height = Height }, new LayoutBuilder(Build)) },
            PhotonTheme.Instance, TestSettings.Light, Width, Height) { SmoothScroll = false };

        for (var frame = 0; frame < 3; frame++)
        {
            host.RenderFrame(new DisplayListBuilder());
            reported.Should().Be(300);
        }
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
    /// What an end refused of a change is let go, as Flutter corrects an offset, then clamps it, and owes nothing. The
    /// content has moved by then and the reader may have scrolled since: kept, it would move the page again under the
    /// next box that resizes, by what nobody is looking at any more.
    /// </summary>
    [Theory]
    [InlineData(2800, 50, 2800, 2300, 60, 2310)]
    [InlineData(100, -200, 0, 500, -190, 510)]
    public void WhatAnEndRefusedOfAChange_IsLetGo(float standing, float refused, float left, float read, float next, float to)
    {
        var view = new Corrected();
        var host = Open(view);
        host.ScrollBy(Width / 2, Height / 2, 0, standing - 1000).Should().BeTrue();
        After(host, view, refused).Should().Be(left);

        host.ScrollBy(Width / 2, Height / 2, 0, read - left).Should().BeTrue();

        After(host, view, next).Should().Be(to, "the change alone moves what is read");
    }

    /// <summary>
    /// Content that shrank above the view brings its end nearer in one frame and asks for its correction in the next, as
    /// a measured box does. The end has pulled the view back by then, so the change counts from where the view stood
    /// before: from 2750 a shrink of 200 leads to 2550, though the end left it at 2600.
    /// </summary>
    [Theory]
    [InlineData(2750, 200, 2550)]
    [InlineData(2800, 200, 2600)]
    // 100 more went below the view, so the place it would go back to is past the end.
    [InlineData(2750, 100, 2600)]
    public void ACorrectionAfterTheEndCutTheView_CountsFromWhereItStood(float from, float shrunk, float to)
    {
        var view = new Corrected();
        var host = Open(view);
        host.ScrollBy(Width / 2, Height / 2, 0, from - 1000).Should().BeTrue();

        view.Resize(2800);
        host.RenderFrame(new DisplayListBuilder());
        view.Reported.Should().Be(2600, "the content ends there now");

        After(host, view, -shrunk).Should().Be(to);
        After(host, view, -shrunk - 50).Should().Be(to - 50, "the next change starts from where the view stands");
    }

    [Fact]
    public void ACutWithNoCorrectionAfterIt_IsWhereTheViewStands()
    {
        var view = new Corrected();
        var host = Open(view);
        host.ScrollBy(Width / 2, Height / 2, 0, 1800).Should().BeTrue();
        view.Resize(2800);
        host.RenderFrame(new DisplayListBuilder());
        host.RenderFrame(new DisplayListBuilder());

        After(host, view, -100).Should().Be(2500, "nothing cut the view in the frame before");
    }

    /// <summary>What the end refused of a growth is no part of what it took from where the view stood: from 2600 a growth
    /// of 200 in content that now ends at 2500 takes 100 from the view, so a shrink of 150 after it leads to 2450.</summary>
    [Fact]
    public void ACorrectionTheEndRefused_IsNoPartOfTheCut()
    {
        var view = new Corrected();
        var host = Open(view);
        host.ScrollBy(Width / 2, Height / 2, 0, 1600).Should().BeTrue();

        view.Resize(2700);
        After(host, view, 200).Should().Be(2500);

        After(host, view, 50).Should().Be(2450);
    }

    [Fact]
    public void AnOffsetAskedPastTheEnd_IsNoCut()
    {
        var view = new Corrected();
        var host = Open(view);
        After(host, view, 0, new ScrollRequest(1) { Offset = 9000 }).Should().Be(2800);

        After(host, view, -100, new ScrollRequest(1) { Offset = 9000 }).Should().Be(2700);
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

    /// <summary>
    /// The start of a finger's scroll moves by what the correction moved the view, and not by what the total says. A growth
    /// the end refused left the view where it was, so the drag starts at the end. A shrink moved it by the whole 200,
    /// though the end had taken the view there a frame before.
    /// </summary>
    [Theory]
    [InlineData(3000, 50, 2800, 2770)]
    [InlineData(2800, -200, 2600, 2570)]
    public void AFingerAtTheEnd_MovesTheViewFromWhereItStands(float content, float correction, float stands, float dragged)
    {
        var view = new Corrected();
        var host = Open(view);
        host.ScrollBy(Width / 2, Height / 2, 0, 1800).Should().BeTrue();
        host.PressDown(Width / 2, 50, kind: PointerKind.Touch);

        view.Resize(content);
        host.RenderFrame(new DisplayListBuilder(), 16);
        After(host, view, correction).Should().Be(stands);

        host.PointerMove(Width / 2, 80, PointerKind.Touch);
        host.RenderFrame(new DisplayListBuilder(), 48);
        view.Reported.Should().Be(dragged, "the finger went down 30, and the content with it");
    }

    /// <summary>
    /// An end that came nearer pulls the view back in one frame, and the correction comes in the next. A finger may press
    /// or move in between, and either way the view follows it from where it stands: it goes down 30, then 10 more.
    /// </summary>
    [Theory]
    [InlineData(2800, -200, true, false)]
    [InlineData(2800, -200, true, true)]
    [InlineData(2800, -200, false, true)]
    // 100 went below the view and 100 above it, so its end took more than the correction asks for.
    [InlineData(2750, -100, false, true)]
    [InlineData(2750, -100, false, false)]
    // All 200 went below the view, and no correction comes.
    [InlineData(2800, 0, false, true)]
    public void AFingerInTheFrameOfTheCut_MovesTheViewFromWhereItStands(float from, float correction, bool pressesAfterTheCut,
        bool movesBeforeTheCorrection)
    {
        var view = new Corrected();
        var host = Open(view);
        host.ScrollBy(Width / 2, Height / 2, 0, from - 1000).Should().BeTrue();
        host.RenderFrame(new DisplayListBuilder(), 16);
        if (!pressesAfterTheCut) host.PressDown(Width / 2, 50, kind: PointerKind.Touch);

        view.Resize(2800);
        host.RenderFrame(new DisplayListBuilder(), 32);
        view.Reported.Should().Be(2600, "the content ends there now");
        if (pressesAfterTheCut) host.PressDown(Width / 2, 50, kind: PointerKind.Touch);

        if (movesBeforeTheCorrection) host.PointerMove(Width / 2, 80, PointerKind.Touch);
        view.Correct(correction);
        host.RenderFrame(new DisplayListBuilder(), 48);
        if (!movesBeforeTheCorrection) host.PointerMove(Width / 2, 80, PointerKind.Touch);
        host.RenderFrame(new DisplayListBuilder(), 64);
        view.Reported.Should().Be(2570, "the finger went down 30, and the content with it");

        host.PointerMove(Width / 2, 90, PointerKind.Touch);
        host.RenderFrame(new DisplayListBuilder(), 80);
        view.Reported.Should().Be(2560);
    }

    /// <summary>A finger rests on the view while its content grows above it: it then scrolls from where the view stands, up to
    /// the end the content has now, and not to the one it had at the press.</summary>
    [Fact]
    public void AFingerThatRestedWhileTheContentGrew_ScrollsToItsNewEnd()
    {
        var view = new Corrected();
        var host = Open(view);
        host.ScrollBy(Width / 2, Height / 2, 0, 1750).Should().BeTrue();
        host.PressDown(Width / 2, 190, kind: PointerKind.Touch);
        view.Resize(3200);
        After(host, view, 200).Should().Be(2950);

        host.PointerMove(Width / 2, 150, PointerKind.Touch);
        host.RenderFrame(new DisplayListBuilder(), 48);
        view.Reported.Should().Be(2990, "the finger went up 40, and the content with it");

        host.PointerMove(Width / 2, 50, PointerKind.Touch);
        host.RenderFrame(new DisplayListBuilder(), 64);
        view.Reported.Should().Be(3000, "the content ends there now");
    }

    /// <summary>Two fingers on one view: while the second leads, the content moves the view, and the first goes on from where
    /// both left it once the second lifts, up to the end the content has now.</summary>
    [Fact]
    public void AFingerWhoseViewAnotherTook_GoesOnFromWhereTheCorrectionLeftIt()
    {
        var view = new Corrected();
        var host = Open(view);
        float To(int pointer, float x, float y)
        {
            host.PointerMove(x, y, PointerKind.Touch, pointer: pointer);
            host.RenderFrame(new DisplayListBuilder());
            return view.Reported;
        }
        host.ScrollBy(Width / 2, Height / 2, 0, 1600).Should().BeTrue();
        host.PressDown(50, 190, kind: PointerKind.Touch, pointer: 11);
        To(11, 50, 160).Should().Be(2630);
        host.PressDown(150, 190, kind: PointerKind.Touch, pointer: 12);
        To(12, 150, 160).Should().Be(2660, "the second finger leads now");

        view.Resize(3200);
        After(host, view, 200).Should().Be(2860);
        To(12, 150, 150).Should().Be(2870);
        host.PressUp(150, 150, PointerKind.Touch, pointer: 12);

        To(11, 50, 140).Should().Be(2890, "the first goes on, with no jump");
        After(host, view, 240).Should().Be(2930);
        To(11, 50, 130).Should().Be(2940);
        To(11, 50, 10).Should().Be(3000, "the content ends there now");
    }

    /// <summary>The content grows above the view while a finger scrolls it: the flick goes on from where the finger left the
    /// view, which the end it had at the press is short of by now.</summary>
    [Fact]
    public void AFlickAfterTheContentGrew_CarriesOnFromWhereTheFingerLeftTheView()
    {
        var view = new Corrected();
        var host = Open(view);
        host.ScrollBy(Width / 2, Height / 2, 0, 1650).Should().BeTrue();
        host.SmoothScroll = true;
        host.RenderFrame(new DisplayListBuilder(), 16);
        host.PressDown(Width / 2, 190, kind: PointerKind.Touch);
        host.PointerMove(Width / 2, 160, PointerKind.Touch);
        view.Resize(3200);
        view.Correct(200);
        host.RenderFrame(new DisplayListBuilder(), 32);
        view.Reported.Should().Be(2880);

        host.PointerMove(Width / 2, 140, PointerKind.Touch);
        host.PressUp(Width / 2, 140, PointerKind.Touch);
        var seen = new List<float>();
        for (var time = 48; time < 2000; time += 16)
        {
            host.RenderFrame(new DisplayListBuilder(), time);
            seen.Add(view.Reported);
        }
        seen.Should().BeInAscendingOrder().And.OnlyContain(offset => offset >= 2900, "it never jumps back to the end of the press");
        seen[^1].Should().BeGreaterThan(2950, "the flick went on after the finger");
    }

    /// <summary>A view that left its end since is over content that has already moved: what the end took answers for the
    /// shrink above the view alone, and never for more.</summary>
    [Fact]
    public void ACorrectionAfterTheViewLeftItsNewEnd_GivesBackNoMoreThanTheShrink()
    {
        var view = new Corrected();
        var host = Open(view);
        host.ScrollBy(Width / 2, Height / 2, 0, 1750).Should().BeTrue();
        view.Resize(2800);
        host.RenderFrame(new DisplayListBuilder());

        host.ScrollBy(Width / 2, Height / 2, 0, -500).Should().BeTrue();

        After(host, view, -100).Should().Be(2100);
    }

    [Fact]
    public void AGlideGoesOn_ItsDestinationMovedByTheSameAmount()
    {
        var view = new Corrected();
        var host = Open(view);
        // The clock reads SmoothScroll when a frame is drawn.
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

    /// <summary>A glide toward the end keeps its destination in the content too: cut with the view, and corrected from
    /// before the cut.</summary>
    [Fact]
    public void AGlideTowardAnEndThatComesNearer_LandsWhereItWasSent()
    {
        var view = new Corrected();
        var host = Open(view);
        host.ScrollBy(Width / 2, Height / 2, 0, 1000).Should().BeTrue();
        host.SmoothScroll = true;
        var now = 1000f;
        host.RenderFrame(new DisplayListBuilder(), now);

        // From 2000 toward 2750, whose content ends at 2600 once it has shrunk by 200.
        host.ScrollBy(Width / 2, Height / 2, 0, 750).Should().BeTrue();
        host.RenderFrame(new DisplayListBuilder(), now += 16);
        view.Resize(2800);
        host.RenderFrame(new DisplayListBuilder(), now += 16);
        view.Correct(-200);
        for (var frame = 0; frame < 500 && host.NeedsRender; frame++)
            host.RenderFrame(new DisplayListBuilder(), now += 16);

        view.Reported.Should().Be(2550);
    }
}
