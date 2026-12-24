using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A scroll view goes where the app asks, once per request (<see cref="ScrollView.Request"/>, Flutter's
/// <c>ScrollController.jumpTo</c>, #1083). Its <see cref="ScrollView.Offset"/> is where it starts, read when the
/// view is first drawn and never after, as the web applies it once (#2641).
/// </summary>
public class ScrollRequestTests
{
    private const float Width = 300;
    private const float Height = 200;

    /// <summary>A list of forty rows of 20, 800 of content in 200, built with whatever request the test
    /// hands it last.</summary>
    private sealed class Asked : StatefulComponent
    {
        private ScrollRequest? _request;
        private int _rows = 40;
        public float Reported = -1;

        /// <summary>The offset the view is built with.</summary>
        public float Offset { get; init; }

        /// <summary>The offset the view is built with after <see cref="BuildAt"/>.</summary>
        private float? _offset;

        public void BuildAt(float offset) => SetState(() => _offset = offset);

        public void Ask(ScrollRequest? request) => SetState(() => _request = request);

        public void Grow(int rows) => SetState(() => _rows = rows);

        public override VisualNode Build(ComponentContext context)
        {
            var rows = new Column(gap: 0) { Width = SizeValue.Fill };
            for (var i = 0; i < _rows; i++) rows.Add(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 20 }));
            return new ScrollView(rows)
            {
                Height = SizeValue.Fill,
                Offset = _offset ?? Offset,
                Request = _request,
                OnScrolled = offset => Reported = offset,
            };
        }
    }

    private static LayoutNode? TryFind<T>(LayoutNode node) where T : VisualNode
    {
        if (node.Source is T) return node;
        foreach (var child in node)
            if (TryFind<T>(child) is { } found) return found;
        return null;
    }

    private static float ScrolledBy(RealizeResult frame)
    {
        var view = TryFind<ScrollView>(frame.Root) ?? throw new InvalidOperationException("No scroll view.");
        return view.Bounds.Y - view.Children[0].Bounds.Y;
    }

    [Fact]
    public void ARequest_IsHonouredOncePerVersion()
    {
        var asked = new Asked();
        var host = new PhotonHost(asked, PhotonTheme.Instance, TestSettings.Light, Width, Height) { SmoothScroll = false };
        ScrolledBy(host.RenderFrame(new DisplayListBuilder())).Should().Be(0);

        asked.Ask(new ScrollRequest(1) { Offset = 300 });
        ScrolledBy(host.RenderFrame(new DisplayListBuilder())).Should().Be(300, "a request after the first frame moves the view");
        asked.Reported.Should().Be(300);

        host.ScrollBy(Width / 2, Height / 2, 0, -100).Should().BeTrue();
        ScrolledBy(host.RenderFrame(new DisplayListBuilder())).Should().Be(200, "the reader scrolled after the request");
        asked.Ask(new ScrollRequest(1) { Offset = 300 });
        ScrolledBy(host.RenderFrame(new DisplayListBuilder()))
            .Should().Be(200, "a request already honoured moves nothing, however often it is built");

        asked.Ask(new ScrollRequest(2) { Offset = 5000 });
        ScrolledBy(host.RenderFrame(new DisplayListBuilder())).Should().Be(600, "a request past the end goes to the end");
        asked.Reported.Should().Be(600, "and says where it went");
        host.ScrollBy(Width / 2, Height / 2, 0, -100).Should().BeTrue();
        ScrolledBy(host.RenderFrame(new DisplayListBuilder())).Should().Be(500, "the wheel moves from the end it stands at");
    }

    /// <summary>An offset starts a view and never moves it (#2641): while nobody had scrolled a view, Photon read its
    /// offset again on every build, and the page moved where the web's stayed.</summary>
    [Theory]
    [InlineData(0, 500)]
    [InlineData(500, 0)]
    [InlineData(500, 100)]
    public void AViewBuiltAgainWithAnotherOffset_StaysWhereItStands(float opened, float then)
    {
        var asked = new Asked { Offset = opened };
        var host = new PhotonHost(asked, PhotonTheme.Instance, TestSettings.Light, Width, Height) { SmoothScroll = false };
        ScrolledBy(host.RenderFrame(new DisplayListBuilder())).Should().Be(opened);

        asked.BuildAt(then);
        ScrolledBy(host.RenderFrame(new DisplayListBuilder())).Should().Be(opened, "nobody scrolled it and nothing asked it to go");
        asked.Reported.Should().Be(opened);

        host.ScrollBy(Width / 2, Height / 2, 0, 40).Should().BeTrue();
        ScrolledBy(host.RenderFrame(new DisplayListBuilder())).Should().Be(opened + 40, "a wheel moves it from there");
        asked.Ask(new ScrollRequest(1) { Offset = 300 });
        ScrolledBy(host.RenderFrame(new DisplayListBuilder())).Should().Be(300, "and a request moves it, as it moves any view");
    }

    /// <summary>A view opened past the end of what it holds stands at the end, and stays there when more arrives: the
    /// browser clamps the offset as it is applied, and applies it once.</summary>
    [Theory]
    [InlineData(0, 0)]
    [InlineData(15, 100)]
    public void AViewOpenedPastItsContent_StaysAtTheEndWhenMoreArrives(int rows, float end)
    {
        var asked = new Asked { Offset = 300 };
        asked.Grow(rows);
        var host = new PhotonHost(asked, PhotonTheme.Instance, TestSettings.Light, Width, Height) { SmoothScroll = false };
        ScrolledBy(host.RenderFrame(new DisplayListBuilder())).Should().Be(end);

        asked.Grow(40);

        ScrolledBy(host.RenderFrame(new DisplayListBuilder())).Should().Be(end, "the offset was read when the view was first drawn");
    }

    /// <summary>A fraction of a range that is still 0 is no number. A browser reads that as 0, and kept on the view's
    /// position it left the view nowhere: no wheel and no other offset brought it back (#2641).</summary>
    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-40)]
    public void AViewOpenedAtNoOffset_StandsAtItsStart(float offset)
    {
        var asked = new Asked { Offset = offset };
        var host = new PhotonHost(asked, PhotonTheme.Instance, TestSettings.Light, Width, Height) { SmoothScroll = false };
        ScrolledBy(host.RenderFrame(new DisplayListBuilder())).Should().Be(0);

        host.ScrollBy(Width / 2, Height / 2, 0, 40).Should().BeTrue();
        ScrolledBy(host.RenderFrame(new DisplayListBuilder())).Should().Be(40);
        asked.Ask(new ScrollRequest(1) { Offset = offset });
        ScrolledBy(host.RenderFrame(new DisplayListBuilder())).Should().Be(0);
    }

    /// <summary>Where a view stood on one axis says nothing of the other, so one that turns starts at the offset it is
    /// built with then, as the browser's does.</summary>
    [Fact]
    public void AViewThatTurns_StartsAtItsOwnOffsetOnTheOtherAxis()
    {
        var turning = new Turning();
        var host = new PhotonHost(turning, PhotonTheme.Instance, TestSettings.Light, Width, Height) { SmoothScroll = false };
        var content = TryFind<Box>(host.RenderFrame(new DisplayListBuilder()).Root)!;
        (content.Bounds.X, content.Bounds.Y).Should().Be((0, -300));

        turning.Turn(offset: 40);
        content = TryFind<Box>(host.RenderFrame(new DisplayListBuilder()).Root)!;
        (content.Bounds.X, content.Bounds.Y).Should().Be((-40, 0));
    }

    /// <summary>A view of 800 by 800 in 300 by 200, opened down it at 300 and then across it.</summary>
    private sealed class Turning : StatefulComponent
    {
        private (ScrollAxis Axis, float Offset) _view = (ScrollAxis.Vertical, 300);

        public void Turn(float offset) => SetState(() => _view = (ScrollAxis.Horizontal, offset));

        public override VisualNode Build(ComponentContext context) =>
            new ScrollView(new Box(new BoxStyle { Width = 800, Height = 800 }), _view.Axis)
            {
                Width = SizeValue.Fill, Height = SizeValue.Fill, Offset = _view.Offset,
            };
    }

    /// <summary>A request past the end settles at the end the frame's layout gives it (Copilot on #1091): kept
    /// as asked, it moved the view again when the content grew, with no request and no hand on it.</summary>
    [Fact]
    public void ARequestPastTheEnd_StaysAtTheEndWhenTheContentGrows()
    {
        var asked = new Asked();
        var host = new PhotonHost(asked, PhotonTheme.Instance, TestSettings.Light, Width, Height) { SmoothScroll = false };
        host.RenderFrame(new DisplayListBuilder());
        asked.Ask(new ScrollRequest(1) { Offset = 5000 });
        ScrolledBy(host.RenderFrame(new DisplayListBuilder())).Should().Be(600);

        asked.Grow(80);

        ScrolledBy(host.RenderFrame(new DisplayListBuilder())).Should().Be(600, "the view stays where it stood");
        host.Resize(Width, Height - 100);
        ScrolledBy(host.RenderFrame(new DisplayListBuilder())).Should().Be(600, "and a resize does not move it either");
    }

    /// <summary>A glide whose range shrinks under it lands at the new end (Copilot on #1091): its target stayed
    /// out of reach while the offset settled at the end each frame, so it never landed and the host asked for
    /// frames for ever.</summary>
    [Fact]
    public void AGlideWhoseRangeShrinks_LandsAtTheNewEnd()
    {
        var asked = new Asked();
        var host = new PhotonHost(asked, PhotonTheme.Instance, TestSettings.Light, Width, Height) { SmoothScroll = true };
        var now = 1000f;
        host.RenderFrame(new DisplayListBuilder(), now);
        host.ScrollBy(Width / 2, Height / 2, 0, 600).Should().BeTrue();
        host.RenderFrame(new DisplayListBuilder(), now += 16);

        asked.Grow(15);
        for (var i = 0; i < 60; i++) host.RenderFrame(new DisplayListBuilder(), now += 16);

        ScrolledBy(host.RenderFrame(new DisplayListBuilder(), now += 16)).Should().Be(100, "fifteen rows of 20 in 200");
        host.NeedsRender.Should().BeFalse("the glide landed");
    }

    /// <summary>A wheel that glides after a request past the end glides from the end (Copilot on #1091): the
    /// glide started from the offset as asked, and the view stayed at the end until it had crossed the
    /// excess.</summary>
    [Fact]
    public void AGlideAfterARequestPastTheEnd_StartsFromTheEnd()
    {
        var asked = new Asked();
        var host = new PhotonHost(asked, PhotonTheme.Instance, TestSettings.Light, Width, Height) { SmoothScroll = true };
        var now = 1000f;
        host.RenderFrame(new DisplayListBuilder(), now);
        asked.Ask(new ScrollRequest(1) { Offset = 5000 });
        ScrolledBy(host.RenderFrame(new DisplayListBuilder(), now += 16)).Should().Be(600);

        host.ScrollBy(Width / 2, Height / 2, 0, -100).Should().BeTrue();
        ScrolledBy(host.RenderFrame(new DisplayListBuilder(), now += 16))
            .Should().BeLessThan(600, "the glide leaves the end on its first frame");
        for (var i = 0; i < 60; i++) host.RenderFrame(new DisplayListBuilder(), now += 16);
        ScrolledBy(host.RenderFrame(new DisplayListBuilder(), now += 16)).Should().BeApproximately(500, 1);
    }
}
