using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A component asks a node's key to bring the node into view (<see cref="GlobalKey.EnsureVisible"/>, #676): every scroll
/// view around it moves on Photon, past what is pinned, and the browser's twin of these cases is
/// <c>tests/e2e/tests/node-in-view.spec.ts</c>.
/// </summary>
public class ANodeBroughtIntoViewTests
{
    private const float Width = 300;
    private const float Height = 200;

    /// <summary>A page a test builds from its state, which it changes as a handler does.</summary>
    private sealed class Page(Func<bool, VisualNode> build) : StatefulComponent
    {
        private bool _more;

        public void Show() => SetState(() => _more = true);

        public override VisualNode Build(ComponentContext context) => build(_more);
    }

    private static Box Sized(float height, GlobalKey? key = null, float? width = null) =>
        new(new BoxStyle { Width = width ?? SizeValue.Fill, Height = height }) { GlobalKey = key };

    private static Column Lines(params VisualNode[] lines)
    {
        var column = new Column(gap: 0) { Width = SizeValue.Fill };
        foreach (var line in lines) column.Add(line);
        return column;
    }

    private static ScrollView Filling(VisualNode content) => new(content) { Width = SizeValue.Fill, Height = SizeValue.Fill };

    /// <summary>A section on a scale of the app's own, a grid of six, or on the page's.</summary>
    private static VisualNode Section(bool onSix, VisualNode content) =>
        onSix ? new Theme(PhotonTheme.Instance.With(spacing: SpaceScale.OnGrid(6)), content) : content;

    private static PhotonHost Mount(VisualNode page, bool smooth = false)
    {
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, Width, Height) { SmoothScroll = smooth };
        host.RenderFrame(new DisplayListBuilder(), 0);
        return host;
    }

    /// <summary>Where the node of <paramref name="key"/> is drawn once the ask is answered: the frame that answers it drew
    /// the views where they stood, and the next one draws them where they went.</summary>
    private static Rect Landed(PhotonHost host, GlobalKey key)
    {
        host.RenderFrame(new DisplayListBuilder(), 16);
        return Drawn(host.RenderFrame(new DisplayListBuilder(), 32), key);
    }

    private static Rect Drawn(RealizeResult frame, GlobalKey key) =>
        frame.KeyedNodes.Single(node => ReferenceEquals(node.Key, key)).Bounds;

    [Theory]
    [InlineData(ScrollAlignment.Nearest, 160)]
    [InlineData(ScrollAlignment.Start, 0)]
    [InlineData(ScrollAlignment.Center, 80)]
    [InlineData(ScrollAlignment.End, 160)]
    public void ANodeBelowTheFold_LandsWhereTheAskSays(ScrollAlignment vertical, float top)
    {
        var key = new GlobalKey();
        var host = Mount(Filling(Lines(Sized(900), Sized(40, key), Sized(900))));

        key.EnsureVisible(vertical);

        host.WantsFrame(16).Should().BeTrue("an ask made on a page at rest is what asks for the frame that answers it");
        Landed(host, key).Y.Should().Be(top);
    }

    [Fact]
    public void ANodeInView_MovesNothing()
    {
        var key = new GlobalKey();
        var host = Mount(Filling(Lines(Sized(100), Sized(40, key), Sized(900))));

        key.EnsureVisible();

        Landed(host, key).Y.Should().Be(100);
    }

    [Fact]
    public void AStepTheSameHandlerAdds_IsTheOneShown()
    {
        var step = new GlobalKey();
        var page = new Page(more => Filling(Lines(Sized(900), more ? Sized(300, step) : Sized(20), Sized(900))));
        var host = Mount(page);

        step.EnsureVisible(ScrollAlignment.Start);
        page.Show();

        Landed(host, step).Y.Should().Be(0);
    }

    [Fact]
    public void ANodeTheAskNeverFinds_LeavesTheAskWaiting()
    {
        var step = new GlobalKey();
        var page = new Page(more => Filling(Lines(Sized(900), more ? Sized(300, step) : Sized(20), Sized(900))));
        var host = Mount(page);

        step.EnsureVisible(ScrollAlignment.Start);
        host.RenderFrame(new DisplayListBuilder(), 16);
        page.Show();

        Landed(host, step).Y.Should().Be(0, "an ask made before the node is in the tree waits for it");
    }

    [Fact]
    public void AViewInsideAnother_AndThePage_BothMove()
    {
        var row = new GlobalKey();
        var panel = new ScrollView(Lines(Sized(600), Sized(50, row), Sized(600))) { Width = SizeValue.Fill, Height = 150 };
        var host = Mount(Filling(Lines(Sized(900), panel, Sized(900))));

        row.EnsureVisible(ScrollAlignment.Start);

        Landed(host, row).Y.Should().Be(0);
    }

    [Fact]
    public void ANodeTallerThanItsPanel_BringsThePageToThePanel_AndNotPastIt()
    {
        var row = new GlobalKey();
        var panel = new ScrollView(Lines(Sized(600), Sized(400, row), Sized(600))) { Width = SizeValue.Fill, Height = 100 };
        var host = Mount(Filling(Lines(Sized(900), panel, Sized(900))));

        row.EnsureVisible(ScrollAlignment.End);

        var drawn = Landed(host, row);
        (drawn.Y + drawn.Height).Should().Be(Height, "the panel's foot is the page's, and the node ends there");
    }

    [Fact]
    public void ANodeThatFillsItsPanel_BringsThePageAsFarAsThePanel()
    {
        var row = new GlobalKey();
        var panel = new ScrollView(Lines(Sized(400, row), Sized(600))) { Width = SizeValue.Fill, Height = 100 };
        var host = Mount(Filling(Lines(Sized(900), panel, Sized(900))));

        row.EnsureVisible();

        Landed(host, row).Y.Should().Be(100, "the page shows the panel whole at its foot, and nothing more of the node can show");
    }

    [Fact]
    public void AStripCentresItsTab_AndThePageStays()
    {
        var tab = new GlobalKey();
        var cells = new Row(gap: 0);
        for (var i = 0; i < 20; i++) cells.Add(Sized(40, i == 12 ? tab : null, width: 100));
        var strip = new ScrollView(cells, ScrollAxis.Horizontal) { Width = SizeValue.Fill };
        var host = Mount(Filling(Lines(Sized(50), strip, Sized(900))));

        tab.EnsureVisible(horizontal: ScrollAlignment.Center);

        var drawn = Landed(host, tab);
        drawn.X.Should().Be(100, "a tab of 100 stands in the middle of 300");
        drawn.Y.Should().Be(50, "the vertical alignment is its own, and the strip is on screen already");
    }

    [Fact]
    public void WhatIsPinnedOverTheNode_IsNotTheRoomItLandsIn()
    {
        var row = new GlobalKey();
        var host = Mount(Filling(Lines(new Pinned(Sized(40)), Sized(900), Sized(50, row), Sized(900))));

        row.EnsureVisible(ScrollAlignment.Start);

        Landed(host, row).Y.Should().Be(40);
    }

    [Theory]
    [InlineData(false, 16)]
    [InlineData(true, 24)]
    public void AHeaderPinnedAtAStepOfTheScale_CoversTheNodeFromWhereItsSectionPinsIt(bool onSix, float line)
    {
        var row = new GlobalKey();
        var header = new Pinned(Sized(40), new Space(SpaceStep.S4, 1));
        var host = Mount(Filling(Section(onSix, Lines(header, Sized(900), Sized(50, row), Sized(900)))));

        row.EnsureVisible(ScrollAlignment.Start);

        Landed(host, row).Y.Should().Be(line + 40);
    }

    [Theory]
    [InlineData(false, 16)]
    [InlineData(true, 24)]
    public void ANodeInAHeaderPinnedAtAStep_MovesThePageUntilItIsPinned_AndNoFurther(bool onSix, float line)
    {
        var (tab, after) = (new GlobalKey(), new GlobalKey());
        var header = new Pinned(Lines(Sized(20), Sized(20, tab)), new Space(SpaceStep.S4, 1));
        var host = Mount(Filling(Section(onSix, Lines(Sized(500), header, Sized(50, after), Sized(900)))));

        tab.EnsureVisible(ScrollAlignment.Start);

        Landed(host, tab).Y.Should().Be(line + 20);
        Drawn(host.LastFrame!, after).Y.Should().Be(line + 40, "past the line the header stays and the page would go on under it");
    }

    [Fact]
    public void AHeaderOfAnotherSection_CoversNothing()
    {
        var row = new GlobalKey();
        var host = Mount(Filling(Lines(Lines(new Pinned(Sized(40)), Sized(300)), Sized(900), Sized(50, row), Sized(900))));

        row.EnsureVisible(ScrollAlignment.Start);

        Landed(host, row).Y.Should().Be(0, "that header leaves with its section");
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 40)]
    public void ABarPinnedBesideTheNode_CoversNothingOfIt(bool under, float top)
    {
        var row = new GlobalKey();
        // As tall as the window, so what counts it as a header has no room left for the node.
        var beside = new Row(gap: 0) { Width = SizeValue.Fill, Cross = CrossAlign.Start };
        beside.Add(new Pinned(Sized(Height, width: 60)));
        // The header of its own column covers it, whatever stands beside.
        beside.Add(new Flexible(under ? Lines(new Pinned(Sized(40)), Sized(900), Sized(50, row), Sized(900))
            : Lines(Sized(900), Sized(50, row), Sized(900))));
        var host = Mount(Filling(beside));

        row.EnsureVisible(ScrollAlignment.Start);

        Landed(host, row).Y.Should().Be(top);
    }

    [Fact]
    public void ABarOverTheWindow_CoversThePage_AndNotAPanelInIt()
    {
        var row = new GlobalKey();
        var panel = new ScrollView(Lines(new Pinned(Sized(30)), Sized(600), Sized(50, row), Sized(600)))
            { Width = SizeValue.Fill, Height = 120 };
        var host = Mount(Filling(Lines(new Pinned(Sized(40)) { Float = true }, Sized(900), panel, Sized(900))));

        row.EnsureVisible(ScrollAlignment.Start);

        // The panel puts the row under its own header, at 30, and the page puts the row under the bar.
        Landed(host, row).Y.Should().Be(40);
    }

    [Fact]
    public void AHeaderPinnedInAPanel_CoversNothingOfThePageAround()
    {
        var row = new GlobalKey();
        var panel = new ScrollView(Lines(new Pinned(Sized(30)), Sized(600), Sized(50, row), Sized(600)))
            { Width = SizeValue.Fill, Height = 120 };
        var host = Mount(Filling(Lines(Sized(900), panel, Sized(900))));

        row.EnsureVisible(ScrollAlignment.Start);

        Landed(host, row).Y.Should().Be(0);
    }

    [Fact]
    public void APanelHalfUnderTheBar_GoesToItsOwnStart_AndThePageBringsItOut()
    {
        var (row, shown) = (new GlobalKey(), new GlobalKey());
        var panel = new ScrollView(Lines(Sized(600), Sized(50, row), Sized(600)))
            { Width = SizeValue.Fill, Height = 150, GlobalKey = shown };
        var host = Mount(Filling(Lines(new Pinned(Sized(40)) { Float = true }, Sized(300), panel, Sized(900))));
        host.ScrollBy(150, 150, 0, 290);
        host.RenderFrame(new DisplayListBuilder(), 8);

        row.EnsureVisible(ScrollAlignment.Start);

        Landed(host, row).Y.Should().Be(40);
        Drawn(host.LastFrame!, shown).Y.Should().Be(40, "it stood at 10, and the page brings it out with its row");
    }

    [Fact]
    public void ABarOverTheWindow_CoversAPageThatStandsBesideOthers()
    {
        var row = new GlobalKey();
        var page = new ScrollView(Lines(Sized(900), Sized(50, row), Sized(900))) { Width = Width, Height = Height };
        var beside = new ScrollView(Lines(Sized(20))) { Width = Width, Height = Height };
        var pages = new ScrollView(new Row(gap: 0) { page, beside }, ScrollAxis.Horizontal) { Width = SizeValue.Fill, Height = Height };
        var host = Mount(Lines(new Pinned(Sized(40)) { Float = true }, pages));

        row.EnsureVisible(ScrollAlignment.Start);

        Landed(host, row).Y.Should().Be(40, "the view around it moves across, and the page is the one that moves down");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ANodeInView_IsNotCarriedAwayByTheGlideOfAnEarlierAsk(bool animated)
    {
        var (far, near) = (new GlobalKey(), new GlobalKey());
        var host = Mount(Filling(Lines(Sized(100), Sized(40, near), Sized(900), Sized(40, far), Sized(900))), smooth: true);
        far.EnsureVisible(ScrollAlignment.Start);
        host.RenderFrame(new DisplayListBuilder(), 16);
        host.RenderFrame(new DisplayListBuilder(), 32);
        host.RenderFrame(new DisplayListBuilder(), 34);

        near.EnsureVisible(animated: animated);
        var stands = Drawn(host.RenderFrame(new DisplayListBuilder(), 35), near).Y;
        for (var at = 50; at < 1000; at += 16) host.RenderFrame(new DisplayListBuilder(), at);

        stands.Should().BeInRange(1, 99, "the glide had begun, and the node is still whole in the window");
        Drawn(host.RenderFrame(new DisplayListBuilder(), 1000), near).Y.Should().Be(stands);
    }

    [Fact]
    public void ANodeATransformDraws_LandsByWhereItIsDrawn()
    {
        var key = new GlobalKey();
        // Drawn at half its size about its middle: 80 laid out from 900 stands from 920 to 960.
        var half = new Box(new BoxStyle { Width = SizeValue.Fill, Height = 80, Transform = Transform2D.Scale(0.5f) },
            Sized(80, key));
        var host = Mount(Filling(Lines(Sized(900), half, Sized(900))));

        key.EnsureVisible(ScrollAlignment.Start);

        Landed(host, key).Y.Should().BeApproximately(0, 0.01f);
    }

    [Fact]
    public void ANodeItsOwnTransformDraws_LandsByWhereItIsDrawn()
    {
        var (key, line) = (new GlobalKey(), new GlobalKey());
        // Drawn from 920 to 960, and the line after it, which nothing transforms, from 980.
        var half = new Box(new BoxStyle { Width = SizeValue.Fill, Height = 80, Transform = Transform2D.Scale(0.5f) }, Sized(80))
            { GlobalKey = key };
        var host = Mount(Filling(Lines(Sized(900), half, Sized(40, line), Sized(900))));

        key.EnsureVisible(ScrollAlignment.Start);

        Landed(host, line).Y.Should().BeApproximately(60, 0.01f);
    }

    /// <summary>A page that asks for a node as it mounts, and moves the node with the change it makes there.</summary>
    private sealed class Opening(GlobalKey key) : StatefulComponent
    {
        private bool _open;

        protected override void OnMount()
        {
            key.EnsureVisible(ScrollAlignment.Start);
            SetState(() => _open = true);
        }

        public override VisualNode Build(ComponentContext context) =>
            Filling(Lines(Sized(_open ? 1500 : 900), Sized(40, key), Sized(900)));
    }

    [Fact]
    public void AnAskMadeAsThePageMounts_WaitsForTheChangeMadeThere()
    {
        var key = new GlobalKey();
        var host = Mount(new Opening(key));

        Landed(host, key).Y.Should().Be(0);
    }

    [Fact]
    public void ItGlides_UnlessTheAskSaysOtherwise_OrThePersonAskedForLessMotion()
    {
        var glided = Asked(smooth: true, animated: true);
        glided.Should().BeInRange(1, 899, "a glide is on its way one frame later");
        Asked(smooth: true, animated: false).Should().Be(0);
        Asked(smooth: false, animated: true).Should().Be(0);

        static float Asked(bool smooth, bool animated)
        {
            var key = new GlobalKey();
            var host = Mount(Filling(Lines(Sized(900), Sized(40, key), Sized(900))), smooth);
            key.EnsureVisible(ScrollAlignment.Start, animated: animated);
            host.RenderFrame(new DisplayListBuilder(), 16);
            host.RenderFrame(new DisplayListBuilder(), 32);
            return Drawn(host.RenderFrame(new DisplayListBuilder(), 48), key).Y;
        }
    }

    /// <summary>A strip of 20 tabs of 100, whose thirteenth has <paramref name="tab"/>.</summary>
    private static ScrollView Strip(GlobalKey tab)
    {
        var cells = new Row(gap: 0);
        for (var i = 0; i < 20; i++) cells.Add(Sized(40, i == 12 ? tab : null, width: 100));
        return new ScrollView(cells, ScrollAxis.Horizontal) { Width = Width };
    }

    private static void Pass(PhotonHost host, int from, int to)
    {
        for (var at = from; at < to; at += 16) host.RenderFrame(new DisplayListBuilder(), at);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TwoNodesOfOneHandler_AreBothShown(bool floating)
    {
        var (step, tab) = (new GlobalKey(), new GlobalKey());
        var host = Mount(Filling(Lines(new Pinned(Strip(tab)) { Float = floating }, Sized(900), Sized(40, step), Sized(900))),
            smooth: true);

        step.EnsureVisible(ScrollAlignment.Start);
        tab.EnsureVisible(horizontal: ScrollAlignment.Center);
        Pass(host, 16, 2000);

        var frame = host.RenderFrame(new DisplayListBuilder(), 2000);
        Drawn(frame, step).Y.Should().Be(40, "the strip is in view already, and leaves the page its glide");
        Drawn(frame, tab).X.Should().Be(100);
        Drawn(frame, tab).Y.Should().Be(0);
    }

    [Fact]
    public void TheSecondNodeOfAHandler_IsBroughtFromWhereTheFirstLeavesThePage()
    {
        var (first, second) = (new GlobalKey(), new GlobalKey());
        var host = Mount(Filling(Lines(Sized(500), Sized(40, second), Sized(900), Sized(40, first), Sized(900))));

        first.EnsureVisible(ScrollAlignment.Start);
        second.EnsureVisible();

        Landed(host, second).Y.Should().Be(0, "it is below the fold where the page stands, and above it where the first ask leaves the page");
    }

    [Theory]
    [InlineData(ScrollAlignment.Start)]
    [InlineData(ScrollAlignment.Center)]
    public void ANodeInAFloatingBar_ScrollsNoPageUnderIt(ScrollAlignment vertical)
    {
        var (tab, line) = (new GlobalKey(), new GlobalKey());
        var bar = new Pinned(Lines(Sized(20), Strip(tab))) { Float = true };
        var host = Mount(Filling(Lines(bar, Sized(100), Sized(40, line), Sized(900))));
        host.ScrollBy(150, 150, 0, 60);
        host.RenderFrame(new DisplayListBuilder(), 8);

        tab.EnsureVisible(vertical, ScrollAlignment.Center);

        Landed(host, tab).X.Should().Be(100, "the strip is in the bar, and moves");
        Drawn(host.LastFrame!, line).Y.Should().Be(40);
    }

    [Theory]
    [InlineData(ScrollAlignment.Start)]
    [InlineData(ScrollAlignment.Center)]
    public void ANodeInAPinnedHeader_ScrollsNothing_OnceItIsPinned(ScrollAlignment vertical)
    {
        var (tab, line) = (new GlobalKey(), new GlobalKey());
        var header = new Pinned(Lines(Sized(20), Sized(20, tab)));
        var host = Mount(Filling(Lines(Sized(50), header, Sized(300), Sized(40, line), Sized(900))));
        host.ScrollBy(150, 150, 0, 260);
        host.RenderFrame(new DisplayListBuilder(), 8);

        tab.EnsureVisible(vertical);

        Landed(host, tab).Y.Should().Be(20);
        Drawn(host.LastFrame!, line).Y.Should().Be(390 - 260);
    }

    private static Stack Under(Pinned bar, VisualNode page)
    {
        var stack = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
        stack.Add(page);
        stack.Add(bar);
        return stack;
    }

    [Fact]
    public void AFloatingBar_CoversNothingOfAViewATransformDrawsBelowIt()
    {
        var row = new GlobalKey();
        // 200 tall and drawn at half about its middle: from 50 to 150, below a bar of 40.
        var half = new Box(new BoxStyle { Width = SizeValue.Fill, Height = Height, Transform = Transform2D.Scale(0.5f) },
            Filling(Lines(Sized(900), Sized(40, row), Sized(900))));
        var host = Mount(Under(new Pinned(Sized(40)) { Float = true }, half));

        row.EnsureVisible(ScrollAlignment.Start);

        Landed(host, row).Y.Should().BeApproximately(50, 0.01f);
    }

    [Fact]
    public void AFloatingBar_CoversItsPartOfAViewATransformDrawsUnderIt()
    {
        var row = new GlobalKey();
        var half = new Box(new BoxStyle { Width = SizeValue.Fill, Height = Height, Transform = Transform2D.Scale(0.5f) },
            Filling(Lines(Sized(900), Sized(40, row), Sized(900))));
        var host = Mount(Under(new Pinned(Sized(70)) { Float = true }, half));

        row.EnsureVisible(ScrollAlignment.Start);

        Landed(host, row).Y.Should().BeApproximately(70, 0.01f);
    }

    [Fact]
    public void WhatTheWindowCutsOfAPage_ShowsNoNode_WithNothingFloatingOverIt()
    {
        var row = new GlobalKey();
        // 50 of the page stand above the window, which shows none of it there.
        var raised = new Box(new BoxStyle { Width = SizeValue.Fill, Height = Height, Transform = Transform2D.Translate(0, -50) },
            Filling(Lines(Sized(900), Sized(40, row), Sized(900))));
        var host = Mount(raised);

        row.EnsureVisible(ScrollAlignment.Start);

        Landed(host, row).Y.Should().BeApproximately(0, 0.01f);
    }

    public static TheoryData<Transform2D, ScrollAlignment, float> Turned => new()
    {
        // The start of a page upside down is the foot of the window, and its end the top.
        { Transform2D.Rotate(180), ScrollAlignment.Start, Height - 40 },
        { Transform2D.Rotate(180), ScrollAlignment.Center, Height / 2 - 20 },
        { Transform2D.Rotate(180), ScrollAlignment.End, 0 },
        { Transform2D.Rotate(180), ScrollAlignment.Nearest, 0 },
        { Transform2D.Scale(1, -1), ScrollAlignment.Start, Height - 40 },
        { Transform2D.Scale(1, -1), ScrollAlignment.End, 0 },
        // Mirrored from side to side, it goes down as it did.
        { Transform2D.Scale(-1, 1), ScrollAlignment.Start, 0 },
    };

    [Theory]
    [MemberData(nameof(Turned))]
    public void APageDrawnTurned_ShowsTheNodeInItsOwnDirection(Transform2D turn, ScrollAlignment at, float lands)
    {
        var row = new GlobalKey();
        var host = Mount(Turning(turn, Filling(Lines(Sized(900), Sized(40, row), Sized(900)))));

        row.EnsureVisible(at);

        Landed(host, row).Y.Should().BeApproximately(lands, 0.01f);
    }

    [Fact]
    public void AFloatingBar_CoversTheEndOfAPageDrawnUpsideDownUnderIt()
    {
        var row = new GlobalKey();
        var page = Turning(Transform2D.Rotate(180), Filling(Lines(Sized(900), Sized(40, row), Sized(900))));
        var host = Mount(Under(new Pinned(Sized(70)) { Float = true }, page));

        row.EnsureVisible(ScrollAlignment.End);

        Landed(host, row).Y.Should().BeApproximately(70, 0.01f);
    }

    [Theory]
    [InlineData(ScrollAlignment.Start, 250 - 40)]
    [InlineData(ScrollAlignment.End, 50)]
    public void APageOnItsSide_MeetsNeitherEdgeOfTheWindow(ScrollAlignment at, float lands)
    {
        var row = new GlobalKey();
        // 300 by 200, on its side about its middle: across from 50 to 250, and 50 past the window's top and its foot. Its start
        // is its right edge.
        var host = Mount(Turning(Transform2D.Rotate(90), Filling(Lines(Sized(900), Sized(40, row), Sized(900)))));

        row.EnsureVisible(at);

        Landed(host, row).X.Should().BeApproximately(lands, 0.01f);
    }

    [Fact]
    public void APageThatLeans_IsCutDownItsOwnColumn()
    {
        var row = new GlobalKey();
        // Its start is 74 below the window's top, and a height of the window is almost none of its own.
        var host = Mount(Turning(Transform2D.Rotate(75), Filling(Lines(Sized(900), Sized(40, row), Sized(900)))));

        row.EnsureVisible(ScrollAlignment.Start);

        // The middle of the line, 80 above the middle of the page, turned by 75 degrees about it.
        var landed = Landed(host, row);
        var (sin, cos) = MathF.SinCos(75 * MathF.PI / 180);
        landed.Center.X.Should().BeApproximately(150 + 80 * sin, 0.05f);
        landed.Center.Y.Should().BeApproximately(100 - 80 * cos, 0.05f);
    }

    [Fact]
    public void APanelDrawnUpsideDown_HandsThePageWhatItShowsWhereItIsDrawn()
    {
        var row = new GlobalKey();
        var panel = new ScrollView(Lines(Sized(900), Sized(40, row), Sized(900))) { Width = SizeValue.Fill, Height = 100 };
        var turned = new Box(new BoxStyle { Width = SizeValue.Fill, Height = 100, Transform = Transform2D.Rotate(180) }, panel);
        var host = Mount(Filling(Lines(Sized(600), turned, Sized(900))));

        row.EnsureVisible(ScrollAlignment.Start);

        // At the panel's start, which is its foot on screen, and there at the page's.
        Landed(host, row).Y.Should().BeApproximately(0, 0.01f);
    }

    private static Box Turning(Transform2D turn, VisualNode page) =>
        new(new BoxStyle { Width = SizeValue.Fill, Height = Height, Transform = turn }, page);

    [Fact]
    public void AWheelDuringTheGlide_TakesThePageWhereItStands()
    {
        var key = new GlobalKey();
        var host = Mount(Filling(Lines(Sized(3000), Sized(40, key), Sized(900))), smooth: true);
        key.EnsureVisible(ScrollAlignment.Start);
        Pass(host, 16, 80);
        var stood = Drawn(host.LastFrame!, key).Y;

        host.ScrollBy(150, 100, 0, -40);
        Pass(host, 80, 2000);

        stood.Should().BeInRange(1000, 2990, "the glide had begun and was far from over");
        Drawn(host.LastFrame!, key).Y.Should().BeApproximately(stood + 40, 1);
    }

    /// <summary>What stands above the view's offset grows on the way, and the view says so: the glide ends at the node, where
    /// it is by then.</summary>
    [Fact]
    public void AGlide_GoesOnToItsNode_ThoughWhatIsAboveItGrew()
    {
        var key = new GlobalKey();
        var page = new Page(more => new ScrollView(Lines(Sized(more ? 1080 : 1000), Sized(40, key), Sized(900)))
        {
            Width = SizeValue.Fill, Height = SizeValue.Fill, OffsetCorrection = more ? 80 : 0,
        });
        var host = Mount(page, smooth: true);
        key.EnsureVisible(ScrollAlignment.Start);
        Pass(host, 16, 80);
        Drawn(host.LastFrame!, key).Y.Should().BeInRange(1, 999, "the glide had begun and had not ended");

        page.Show();
        Pass(host, 80, 2000);

        Drawn(host.LastFrame!, key).Y.Should().BeApproximately(0, 0.01f);
    }

    /// <summary>A grid of 100 rows and 20 columns of 40 by 100, one of each pinned, every cell of it built, with a key on
    /// the cell at (<paramref name="row"/>, <paramref name="column"/>).</summary>
    private static TableViewport Grid(GlobalKey key, int row, int column, TableScroll scroll, float height) =>
        Grid(scroll, height, (key, row, column));

    private static TableViewport Grid(TableScroll scroll, float height, params (GlobalKey Key, int Row, int Column)[] keyed)
    {
        var grid = new TableViewport(new UniformTableSpans(100, 40), new UniformTableSpans(20, 100), scroll,
            pinnedRows: 1,
            pinnedColumns: 1,
            width: SizeValue.Fill,
            height: height);
        for (var r = 0; r < 100; r++)
            for (var c = 0; c < 20; c++)
                grid.Add(new TableViewCell(r, c, Sized(40, keyed.FirstOrDefault(at => (at.Row, at.Column) == (r, c)).Key)));
        return grid;
    }

    /// <summary>The table stops where its pinned row ends, and a page around it that can move then takes the cell to its own
    /// start, over that row: each view places the node where the ask says, as a scroll view inside another does.</summary>
    [Theory]
    [InlineData(false, 40)]
    [InlineData(true, 0)]
    public void ACellOutOfItsTablesWindow_IsBroughtIn_ClearOfThePinnedBands(bool inAPageThatScrolls, float top)
    {
        var key = new GlobalKey();
        var scroll = new TableScroll();
        var grid = Grid(key, 50, 10, scroll, 150);
        var host = Mount(inAPageThatScrolls ? Filling(Lines(grid, Sized(900))) : Lines(grid));

        key.EnsureVisible(ScrollAlignment.Start, ScrollAlignment.Start);

        var drawn = Landed(host, key);
        (drawn.X, drawn.Y).Should().Be((100, top));
        scroll.Offset.Should().Be(new TableOffset(9 * 100, 49 * 40));
    }

    [Fact]
    public void ACellOfATableBelowTheWindow_BringsTheTableAndThePage()
    {
        var key = new GlobalKey();
        var host = Mount(Filling(Lines(Sized(900), Grid(key, 50, 3, new TableScroll(), 150), Sized(900))));

        key.EnsureVisible();

        var drawn = Landed(host, key);
        (drawn.Y + drawn.Height).Should().BeLessThanOrEqualTo(Height);
        drawn.Y.Should().BeGreaterThan(0);
    }

    [Fact]
    public void ACellOfAPinnedRow_MovesItsTableAcross_AndNotDown()
    {
        var key = new GlobalKey();
        var scroll = new TableScroll();
        var host = Mount(Lines(Grid(key, 0, 10, scroll, 150)));
        scroll.GoTo(new TableOffset(0, 400), animated: false);
        host.RenderFrame(new DisplayListBuilder(), 8);

        key.EnsureVisible(ScrollAlignment.End, ScrollAlignment.Start);
        Landed(host, key);

        scroll.Offset.Should().Be(new TableOffset(9 * 100, 400));
    }

    /// <summary>What a table moves is each cell's own: one of a pinned column goes down with its row and never across.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TwoCellsOfOneTable_EachMoveItAlongTheirOwnAxes(bool pinnedFirst)
    {
        var (cell, name) = (new GlobalKey(), new GlobalKey());
        var scroll = new TableScroll();
        var host = Mount(Lines(Grid(scroll, 150, (cell, 50, 10), (name, 50, 0))));

        foreach (var key in pinnedFirst ? new[] { name, cell } : [cell, name])
            key.EnsureVisible(ScrollAlignment.Start, ScrollAlignment.Start);
        Landed(host, cell);

        scroll.Offset.Should().Be(new TableOffset(9 * 100, 49 * 40));
    }

    /// <summary>A table that goes down leaves its pinned row where it is, and so does what the page around works out.</summary>
    [Fact]
    public void ACellOfAPinnedRow_StandsStill_InATableTheAskBeforeMoved()
    {
        var (cell, head) = (new GlobalKey(), new GlobalKey());
        var scroll = new TableScroll();
        var host = Mount(Filling(Lines(Sized(900), Grid(scroll, 150, (cell, 50, 10), (head, 0, 10)), Sized(900))));

        cell.EnsureVisible(ScrollAlignment.Start);
        head.EnsureVisible(ScrollAlignment.End);

        Landed(host, head).Y.Should().Be(Height - 40);
        scroll.Offset.Down.Should().Be(49 * 40);
    }

    [Fact]
    public void ATable_GlidesToItsCellAsThePageDoes()
    {
        var key = new GlobalKey();
        var scroll = new TableScroll();
        var host = Mount(Lines(Grid(key, 50, 10, scroll, 150)), smooth: true);

        key.EnsureVisible(ScrollAlignment.Start, ScrollAlignment.Start);
        Pass(host, 16, 80);
        var onItsWay = scroll.Offset.Down;
        Pass(host, 80, 2000);

        onItsWay.Should().BeInRange(1, 49 * 40 - 1);
        scroll.Offset.Should().Be(new TableOffset(9 * 100, 49 * 40));
    }

    [Fact]
    public void AFrameWithNoKey_KeepsNoList()
    {
        var host = Mount(Filling(Lines(Sized(900), Sized(40))));

        host.RenderFrame(new DisplayListBuilder(), 16).KeyedNodes.Should().BeSameAs(Array.Empty<KeyedNode>());
    }
}
