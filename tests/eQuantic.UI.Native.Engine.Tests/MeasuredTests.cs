using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// <see cref="Measured"/> on Photon (#2067): the size its child was laid out at, reported from the frame that is drawn,
/// the first included, and again only when it changes. The browser's half is <c>measured.spec.ts</c>.
/// </summary>
public class MeasuredTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static void Draw(VisualNode node, BuildOwner owner) =>
        PhotonRealizer.Realize(node, 400, 400, Theme, TestSettings.Light, new DisplayListBuilder(), owner: owner);

    private static Column Page(Action<Size> onChanged, float width, float height)
    {
        var column = new Column(gap: 0);
        column.Add(new Measured(new Box(new BoxStyle { Width = width, Height = height }), onChanged));
        return column;
    }

    [Fact]
    public void TheFirstSizeIsReported_ThenAChange_AndNothingForABuildThatChangedNothing()
    {
        var seen = new List<Size>();
        var owner = new ComponentBoundary().Owner();

        Draw(Page(seen.Add, 200, 100), owner);
        Draw(Page(seen.Add, 200, 260), owner);
        Draw(Page(seen.Add, 200, 260), owner);

        seen.Should().Equal(new Size(200, 100), new Size(200, 260));
    }

    [Fact]
    public void AChangeOfWidthAlone_IsReported()
    {
        var seen = new List<Size>();
        var owner = new ComponentBoundary().Owner();

        Draw(Page(seen.Add, 200, 100), owner);
        Draw(Page(seen.Add, 320, 100), owner);

        seen.Should().Equal(new Size(200, 100), new Size(320, 100));
    }

    /// <summary>In a column that stretches what it holds, a box that states its width keeps it and a run of words takes
    /// the column's: what the browser reports of the same two (<c>sliver-to-box-adapter.spec.ts</c>).</summary>
    [Theory]
    [InlineData(true, 200)]
    [InlineData(false, 400)]
    public void InAWiderColumn_TheChildsOwnWidthIsReported(bool stated, float width)
    {
        var seen = new List<Size>();
        var column = new Column(gap: 0) { Width = SizeValue.Fixed(400) };
        column.Add(new Measured(
            stated ? new Box(new BoxStyle { Width = 200, Height = 100 }) : new Text("Offer", TypeRole.BodyM), seen.Add));

        Draw(column, new ComponentBoundary().Owner());

        seen.Should().ContainSingle().Which.Width.Should().Be(width);
    }

    /// <summary>A tree laid out once is drawn for nobody, as an <see cref="InView"/> says nothing in one.</summary>
    [Fact]
    public void ATreeLaidOutOnce_ReportsNothing()
    {
        var seen = new List<Size>();

        PhotonRealizer.Realize(Page(seen.Add, 200, 100), 400, 400, Theme, TestSettings.Light, new DisplayListBuilder());

        seen.Should().BeEmpty();
    }

    /// <summary>
    /// Content that fills its viewport is measured twice in a frame: at its own height, then stretched to the
    /// viewport's. Only the second is drawn, so only the second is reported, once.
    /// </summary>
    [Fact]
    public void AChildMeasuredTwiceInAFrame_ReportsOnlyTheSizeThatIsDrawn()
    {
        var seen = new List<Size>();
        var content = new Box(new BoxStyle { Width = 200 }, new Box(new BoxStyle { Width = 200, Height = 50 }));
        var view = new ScrollView(new Measured(content, seen.Add))
        {
            Width = SizeValue.Fixed(200), Height = SizeValue.Fixed(200), FillViewport = true,
        };
        var owner = new ComponentBoundary().Owner();

        Draw(view, owner);
        Draw(view, owner);

        seen.Should().Equal(new Size(200, 200));
    }

    /// <summary>A box above the offset of a scroll view is walked and so is told of: nothing culls it, which is what
    /// the offset's correction rests on.</summary>
    [Fact]
    public void ABoxAboveTheOffsetThatResizes_IsStillReported()
    {
        var reader = new Reader();
        var host = Open(reader);
        host.RenderFrame(new DisplayListBuilder(), 16);

        reader.Grow(300);
        host.RenderFrame(new DisplayListBuilder(), 32);

        reader.Reports.Should().Equal(new Size(200, 100), new Size(200, 300));
    }

    /// <summary>A component that builds from the size it was told asks for one more frame and no other.</summary>
    [Fact]
    public void AViewAtRest_IsNotBuiltAgain_AndAsksForNoFrame()
    {
        var echo = new Echo();
        var host = Open(echo);
        host.NeedsRender.Should().BeTrue("the size the first frame reported is waiting to be built from");

        host.RenderFrame(new DisplayListBuilder(), 16);
        host.NeedsRender.Should().BeFalse("the second frame laid the box out as the first did");

        host.RenderFrame(new DisplayListBuilder(), 32);
        host.NeedsRender.Should().BeFalse();
        echo.Builds.Should().Be(2);
    }

    [Fact]
    public void WhatIsMeasured_IsAnnouncedAsIfNothingStoodAroundIt()
    {
        var bare = Open(new Text("Offer", TypeRole.BodyM));
        var measured = Open(new Measured(new Text("Offer", TypeRole.BodyM), _ => { }));

        measured.Semantics().Select(node => (node.Role, node.Label))
            .Should().Equal(bare.Semantics().Select(node => (node.Role, node.Label)))
            .And.NotBeEmpty();
    }

    private static PhotonHost Open(VisualNode root)
    {
        var host = new PhotonHost(root, Theme, TestSettings.Light, 200, 200) { SmoothScroll = false };
        host.RenderFrame(new DisplayListBuilder());
        return host;
    }

    /// <summary>A scroll view that starts 1000 down, past the measured box at its top.</summary>
    private sealed class Reader : StatefulComponent
    {
        private float _height = 100;
        public readonly List<Size> Reports = [];

        public void Grow(float height) => SetState(() => _height = height);

        public override VisualNode Build(ComponentContext context)
        {
            var column = new Column(gap: 0) { Width = SizeValue.Fill };
            column.Add(new Measured(new Box(new BoxStyle { Width = SizeValue.Fill, Height = _height }), Reports.Add));
            column.Add(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 2000 }));
            return new ScrollView(column) { Height = SizeValue.Fill, Offset = 1000 };
        }
    }

    private sealed class Echo : StatefulComponent
    {
        private Size _size;
        public int Builds;

        public override VisualNode Build(ComponentContext context)
        {
            Builds++;
            var column = new Column(gap: 0);
            column.Add(new Measured(new Box(new BoxStyle { Width = 100, Height = 40 }),
                size => SetState(() => _size = size)));
            column.Add(new Text($"{_size.Width} by {_size.Height}", TypeRole.BodyM));
            return column;
        }
    }
}
