using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A scroll view composed of slivers (#2065): <see cref="CustomScrollView"/> lays its slivers out in order from the
/// scroll view's offset and viewport, and each builds only what it shows, with the cache extent around it. Drawn on
/// Photon here, scrolled as a wheel scrolls it; the browser runs the same transpiled components in
/// <c>custom-scroll-view.spec.ts</c>, and the protocol's arithmetic is asserted below on its own.
/// </summary>
public class CustomScrollViewTests
{
    private const float Viewport = 400f;

    private static readonly SliverContext Context = new(PhotonTheme.Instance);

    private static VisualNode Item(string list, int index, float extent) =>
        new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fixed(extent) },
            new Text($"{list} {index}", TypeRole.BodyM, PhotonTheme.Instance.TextPrimary, maxLines: 1));

    private static PhotonHost Open(params Sliver[] slivers)
    {
        var host = new PhotonHost(new CustomScrollView(slivers) { Height = SizeValue.Fixed(Viewport) }, PhotonTheme.Instance,
            TestSettings.Light, 600, Viewport)
        {
            // A wheel glides over many frames; direct offsets make each frame a pure function of the input.
            SmoothScroll = false,
        };
        host.RenderFrame(new DisplayListBuilder());
        // The realized frame reported the true viewport; the windows build against it.
        host.RenderFrame(new DisplayListBuilder(), 16);
        return host;
    }

    private static void ScrollTo(PhotonHost host, float offset)
    {
        host.ScrollBy(300, 200, 0, offset);
        host.RenderFrame(new DisplayListBuilder(), 32);
        host.RenderFrame(new DisplayListBuilder(), 48);
    }

    /// <summary>The items each list built, by its name, in order: what the frame laid out, in view or in the cache.</summary>
    private static IReadOnlyList<int> Built(PhotonHost host, string list)
    {
        var built = new List<int>();
        void Walk(LayoutNode node)
        {
            if (node.Source is Text text && text.PlainContent.StartsWith(list + " ", StringComparison.Ordinal))
                built.Add(int.Parse(text.PlainContent[(list.Length + 1)..], System.Globalization.CultureInfo.InvariantCulture));
            foreach (var child in node.Children) Walk(child);
        }
        Walk(host.LastFrame!.Root);
        return built;
    }

    private static float Extent(int index) => index % 2 == 0 ? 20 : 60;

    [Fact]
    public void AListOfItsOwnExtents_BuildsTheItemsInView_AndTheCacheAroundThem()
    {
        var host = Open(new SliverList(1000, i => Item("Item", i, Extent(i)), itemExtentBuilder: Extent));

        ScrollTo(host, 4000);

        // In view, 4000 to 4400: items 100 to 109. The cache of 250 points widens it to 3750 to 4650: item 93, from
        // 3700 to 3760, holds 3750, and item 116, from 4640 to 4660, holds the last point before 4650.
        Built(host, "Item").Should().Equal(Enumerable.Range(93, 24));
        host.LastFrame!.ScrollRegions.Single().MaxOffset.Should().BeApproximately(40_000 - Viewport, 1f,
            "the content's extent is every item's, built or not");
    }

    [Fact]
    public void TwoListsInOneScrollView_TheSecondBuildsItsWindowOnceTheFirstHasScrolledPast()
    {
        var host = Open(
            new SliverList(100, i => Item("First", i, 40), itemExtent: 40),
            new SliverList(100, i => Item("Second", i, 20), itemExtent: 20));

        ScrollTo(host, 4200);

        // The first list's 4000 points lie above the view: only its last two items stand in the cache above it. The
        // second starts at 4000, 200 points into it: 0 to 42 with the cache, items 10 to 29 in view.
        Built(host, "First").Should().Equal(98, 99);
        Built(host, "Second").Should().Equal(Enumerable.Range(0, 43));
        host.LastFrame!.ScrollRegions.Single().MaxOffset.Should().BeApproximately(6000 - Viewport, 1f);
    }

    [Fact]
    public void AListBelowTheView_BuildsOnlyWhatTheCacheBeyondItReaches()
    {
        var host = Open(
            new SliverList(10, i => Item("First", i, 50), itemExtent: 50),
            new SliverList(100, i => Item("Second", i, 20), itemExtent: 20),
            new SliverList(100, i => Item("Third", i, 20), itemExtent: 20));

        // The view of 400 points keeps 250 more built below its edge: content to 650 points. The second list starts at
        // 500, so 150 points of it are reached, items 0 to 7. The third starts at 2500, past the cache.
        Built(host, "First").Should().Equal(Enumerable.Range(0, 10));
        Built(host, "Second").Should().Equal(Enumerable.Range(0, 8));
        Built(host, "Third").Should().BeEmpty("a list that starts beyond the cache builds nothing");
    }

    [Fact]
    public void AScrollThatMovesNoBuiltRange_BuildsNothing()
    {
        var host = Open(new SliverList(1000, i => Item("Item", i, 40), itemExtent: 40));
        ScrollTo(host, 2000);
        host.NeedsRender.Should().BeFalse("the list at rest schedules nothing");

        // The cache spans 1750 to 2650: items 43 (from 1720) to 66 (to 2680). Five points keep both edges inside them.
        host.ScrollBy(300, 200, 0, 5);
        host.RenderFrame(new DisplayListBuilder(), 64);

        host.NeedsRender.Should().BeFalse("five points move pixels, and no item crosses the cache's edge");
    }

    // ---- the extent across the axis (#2066) ----------------------------------------------------

    /// <summary>A sliver of the app's own that records the cross-axis extent it is handed, to lay out and to build.</summary>
    private sealed class Across : Sliver
    {
        public List<float> Handed { get; } = [];

        public override SliverGeometry Layout(SliverConstraints constraints, SliverContext context)
        {
            Handed.Add(constraints.CrossAxisExtent);
            return new SliverGeometry(100, Math.Clamp(100 - constraints.ScrollOffset, 0, constraints.RemainingPaintExtent), 0, 0);
        }

        public override VisualNode Build(SliverConstraints constraints, SliverContext context)
        {
            Handed.Add(constraints.CrossAxisExtent);
            return new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fixed(100) });
        }
    }

    /// <summary>A host of <paramref name="width"/> by the viewport, holding a view that fills it unless it states a width
    /// of its own, rendered until the windows have built against the reported viewport.</summary>
    private static PhotonHost OpenAcross(float width, SizeValue viewWidth, params Sliver[] slivers)
    {
        var view = new CustomScrollView(slivers) { Width = viewWidth, Height = SizeValue.Fixed(Viewport) };
        var host = new PhotonHost(view, PhotonTheme.Instance, TestSettings.Light, width, Viewport) { SmoothScroll = false };
        host.RenderFrame(new DisplayListBuilder());
        host.RenderFrame(new DisplayListBuilder(), 16);
        return host;
    }

    /// <summary>The scroll view the last frame realized.</summary>
    private static ScrollView RealizedScrollView(PhotonHost host)
    {
        ScrollView? found = null;
        void Walk(LayoutNode node)
        {
            if (found is null && node.Source is ScrollView view) found = view;
            foreach (var child in node.Children) Walk(child);
        }
        Walk(host.LastFrame!.Root);
        return found ?? throw new InvalidOperationException("the frame realized no scroll view");
    }

    [Fact]
    public void EverySliver_IsHandedTheViewsWidth_InAGroupToo()
    {
        var alone = new Across();
        var grouped = new Across();

        OpenAcross(630, SizeValue.Fill, alone, new SliverMainAxisGroup([grouped]));

        // Before the viewport is reported, a view that states no width hands its guess; the realized frame reports 630.
        alone.Handed.First().Should().Be(800, "the first frame builds against the cross-axis guess");
        alone.Handed.Last().Should().Be(630);
        grouped.Handed.Last().Should().Be(630, "a group hands its slivers the cross-axis extent it was handed");
    }

    [Fact]
    public void BeforeTheViewportIsReported_AViewOfAFixedWidth_HandsThatWidth()
    {
        var probe = new Across();

        OpenAcross(1000, SizeValue.Fixed(630), probe);

        probe.Handed.First().Should().Be(630, "a fixed width is the view's own statement, and no guess is needed");
        probe.Handed.Last().Should().Be(630);
    }

    /// <summary>A sliver that records the viewport it is handed.</summary>
    private sealed class Along : Sliver
    {
        public List<float> Handed { get; } = [];

        public override SliverGeometry Layout(SliverConstraints constraints, SliverContext context)
        {
            Handed.Add(constraints.ViewportExtent);
            return new SliverGeometry(100, Math.Clamp(100 - constraints.ScrollOffset, 0, constraints.RemainingPaintExtent), 0, 0);
        }

        public override VisualNode Build(SliverConstraints constraints, SliverContext context) =>
            new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fixed(100) });
    }

    [Theory]
    [InlineData(1400f)]
    [InlineData(300f)]
    public void BeforeTheViewportIsReported_AViewOfAFixedHeight_HandsThatHeight(float height)
    {
        var probe = new Along();
        var view = new CustomScrollView([probe]) { Width = SizeValue.Fill, Height = SizeValue.Fixed(height) };
        var host = new PhotonHost(view, PhotonTheme.Instance, TestSettings.Light, 400, 1600) { SmoothScroll = false };
        host.RenderFrame(new DisplayListBuilder());

        probe.Handed.First().Should().Be(height, "a fixed height is the view's own statement, and no guess is needed");
    }

    [Fact]
    public void BeforeTheViewportIsReported_AViewThatStatesNoHeight_HandsTheGuess()
    {
        var probe = new Along();
        var view = new CustomScrollView([probe]) { Width = SizeValue.Fill, Height = SizeValue.Fill };
        var host = new PhotonHost(view, PhotonTheme.Instance, TestSettings.Light, 400, 1600) { SmoothScroll = false };
        host.RenderFrame(new DisplayListBuilder());

        probe.Handed.First().Should().Be(800, "nothing in the view says how tall it will be");
    }

    [Fact]
    public void AWiderViewport_BuildsAgain_AndHandsEverySliverTheNewWidth()
    {
        var alone = new Across();
        var grouped = new Across();
        var host = OpenAcross(630, SizeValue.Fill, alone, new SliverMainAxisGroup([grouped]));
        host.NeedsRender.Should().BeFalse("the view at rest schedules nothing");

        // The report is what asks for a build: Photon builds every frame and would hide a report that asks for none,
        // which is the build the web needs. Less than half a point on either extent asks for nothing.
        var report = RealizedScrollView(host).OnViewportChanged!;
        report(new Size(630.2f, Viewport + 0.2f));
        host.NeedsRender.Should().BeFalse("neither extent moved by half a point");
        report(new Size(850, Viewport));
        host.NeedsRender.Should().BeTrue("a wider viewport, as tall as it was, builds again");

        host.Resize(850, Viewport);
        host.RenderFrame(new DisplayListBuilder(), 32);
        host.RenderFrame(new DisplayListBuilder(), 48);

        alone.Handed.Last().Should().Be(850);
        grouped.Handed.Last().Should().Be(850);
    }

    // ---- the protocol on its own ---------------------------------------------------------------

    [Fact]
    public void AListsGeometry_IsItsExtents_ByArithmetic()
    {
        var list = new SliverList(1000, _ => new Text("item"), itemExtentBuilder: Extent);

        var geometry = list.Layout(new SliverConstraints(4000, 0, 400, 400, 400, 0, 600), Context);

        geometry.Should().Be(new SliverGeometry(40_000, 400, 100, 109));
        list.Layout(new SliverConstraints(50_000, 0, 400, 400, 400, 0, 600), Context).Should().Be(new SliverGeometry(40_000, 0),
            "a list scrolled past builds nothing and shows nothing");
    }

    [Fact]
    public void AListBelowTheView_BuildsWhatItsRemainingCacheReaches_ByArithmetic()
    {
        var list = new SliverList(100, _ => new Text("item"), itemExtent: 20);

        // 150 points of cache remain where the list starts: items 0 to 7. None remain: nothing, whatever the cache.
        list.Layout(new SliverConstraints(0, 0, 0, 150, 400, 250, 600), Context).Should().Be(new SliverGeometry(2000, 0, 0, 7));
        list.Layout(new SliverConstraints(0, 0, 0, 0, 400, 250, 600), Context).Should().Be(new SliverGeometry(2000, 0),
            "a list that starts beyond the cache builds nothing");
    }

    [Fact]
    public void AListTakesItsItemsExtentOnce()
    {
        var neither = () => new SliverList(10, _ => new Text("item"));
        var both = () => new SliverList(10, _ => new Text("item"), itemExtent: 20, itemExtentBuilder: _ => 20);

        neither.Should().Throw<ArgumentException>().WithMessage("*an itemExtent for all of them, or an itemExtentBuilder*");
        both.Should().Throw<ArgumentException>().WithMessage("*an itemExtent for all of them, or an itemExtentBuilder*");
    }

    /// <summary>A header is never the scroll view's direct child, alone or not, as a group's headers are never its own: a
    /// header pins against the column that holds it, and a header that IS the view's content has no column to be held by
    /// (the web's sticky and Photon's pin both read the node that holds a header, and the view's own content is held by
    /// nothing). Measured in a browser: a pinned header that is the whole content has no room to move either way, so what
    /// the column changes is that both targets publish how far it has collapsed.</summary>
    [Fact]
    public void ALoneHeader_IsBuiltIntoTheSequencesColumn_NeverTheViewsDirectChild()
    {
        var view = new CustomScrollView([new SliverPersistentHeader(new Text("Bar"), 200, 56, pinned: true)]);

        var scroll = (ScrollView)view.Build(new ComponentContext(PhotonTheme.Instance));

        var column = scroll.Child.Should().BeOfType<Column>().Subject;
        column.Children.Should().ContainSingle().Which.Should().BeOfType<Pinned>();
    }

    /// <summary>A lone list is the view's content as it stands, the one node a <see cref="ListView"/> always had: the
    /// column exists to hold a header, and every list of every app would otherwise carry a node, and its markup, that
    /// holds nothing (373 bytes of the dashboard's <c>/rows</c> document when it did).</summary>
    [Fact]
    public void ALoneList_IsTheViewsContentAsItStands()
    {
        var view = new CustomScrollView([new SliverList(100, i => new Text($"Item {i}"), itemExtent: 20)]);

        var scroll = (ScrollView)view.Build(new ComponentContext(PhotonTheme.Instance));

        // The list's own column, whose first child is its first row: a holder would put the list's column there instead.
        var list = scroll.Child.Should().BeOfType<Column>().Subject;
        list.Children.First().Should().BeOfType<Text>();
    }
}
