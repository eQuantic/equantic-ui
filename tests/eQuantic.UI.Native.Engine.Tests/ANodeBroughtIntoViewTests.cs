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

    [Fact]
    public void AHeaderOfAnotherSection_CoversNothing()
    {
        var row = new GlobalKey();
        var host = Mount(Filling(Lines(Lines(new Pinned(Sized(40)), Sized(300)), Sized(900), Sized(50, row), Sized(900))));

        row.EnsureVisible(ScrollAlignment.Start);

        Landed(host, row).Y.Should().Be(0, "that header leaves with its section");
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

    [Fact]
    public void AFrameWithNoKey_KeepsNoList()
    {
        var host = Mount(Filling(Lines(Sized(900), Sized(40))));

        host.RenderFrame(new DisplayListBuilder(), 16).KeyedNodes.Should().BeSameAs(Array.Empty<KeyedNode>());
    }
}
