using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The slivers of a header (#1558): <see cref="SliverPersistentHeader"/>, which occupies its maximum extent and
/// collapses to its minimum, and <see cref="SliverMainAxisGroup"/>, a section whose pinned header lets go at its end.
/// The arithmetic is asserted on its own, then through a <see cref="CustomScrollView"/> drawn on Photon and scrolled as a
/// wheel scrolls it, counting what each frame builds. The same scenarios run in the browser in the runtime's vitest over
/// the transpiled twins.
/// </summary>
public class SliverHeaderTests
{
    private const float Viewport = 600f;

    /// <summary>The view's width, the extent across its axis every sliver is handed.</summary>
    private const float Width = 600f;

    private static readonly SliverContext Context = new(PhotonTheme.Instance);

    private static VisualNode Content(string text, float extent) =>
        new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fixed(extent) },
            new Text(text, TypeRole.BodyM, PhotonTheme.Instance.TextPrimary, maxLines: 1));

    private static PhotonHost Open(params Sliver[] slivers)
    {
        var host = new PhotonHost(new CustomScrollView(slivers) { Height = SizeValue.Fixed(Viewport) }, PhotonTheme.Instance,
            TestSettings.Light, 600, Viewport)
        {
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

    /// <summary>The texts of the frame that start with <paramref name="prefix"/>, in tree order.</summary>
    private static List<string> TextsOf(PhotonHost host, string prefix)
    {
        var found = new List<string>();
        void Walk(LayoutNode node)
        {
            if (node.Source is Text text && text.PlainContent.StartsWith(prefix, StringComparison.Ordinal))
                found.Add(text.PlainContent);
            foreach (var child in node.Children) Walk(child);
        }
        Walk(host.LastFrame!.Root);
        return found;
    }

    private static List<float> PinnedOffsets(PhotonHost host)
    {
        var found = new List<float>();
        void Walk(LayoutNode node)
        {
            if (node.Source is Pinned pinned) found.Add(pinned.Offset.Value);
            foreach (var child in node.Children) Walk(child);
        }
        Walk(host.LastFrame!.Root);
        return found;
    }

    /// <summary>The constraints of a sliver that starts at the viewport's top, with <paramref name="paint"/> left to paint
    /// of the viewport and the cache beyond it as the viewport and the cache make it.</summary>
    private static SliverConstraints At(float offset, float overlap = 0, float cache = 250, float paint = Viewport) =>
        new(offset, overlap, paint, Viewport + cache, Viewport, cache, Width);

    /// <summary>The constraints of a sliver that starts where no viewport remains to paint and
    /// <paramref name="remainingCache"/> of the cache does.</summary>
    private static SliverConstraints Below(float remainingCache) =>
        new(0, 0, 0, remainingCache, Viewport, 250, Width);

    // ---- the header's geometry, by arithmetic --------------------------------------------------

    [Theory]
    [InlineData(0f, 200f)]
    [InlineData(100f, 100f)]
    [InlineData(144f, 56f)]
    [InlineData(2000f, 56f)]
    public void APinnedHeader_OccupiesItsMaxExtent_AndCollapsesToItsMinExtent(float offset, float paint)
    {
        var header = new SliverPersistentHeader(new Text("Bar"), maxExtent: 200, minExtent: 56, pinned: true);

        var geometry = header.Layout(At(offset), Context);

        geometry.Should().Be(new SliverGeometry(200, paint, 0, 0, MaxScrollObstructionExtent: 56),
            "it keeps its minimum over the viewport's start, and its one child is always built");
    }

    [Theory]
    [InlineData(0f, 100f, 100f)]
    [InlineData(0f, 0f, 0f)]
    [InlineData(2000f, 30f, 30f)]
    public void APinnedHeader_PaintsNoMoreThanWhatRemainsToPaint(float offset, float remaining, float paint)
    {
        var header = new SliverPersistentHeader(new Text("Bar"), maxExtent: 200, minExtent: 56, pinned: true);

        header.Layout(At(offset, paint: remaining), Context).PaintExtent.Should().Be(paint,
            "a header below what the viewport has left paints nothing of it, however far it is collapsed");
    }

    [Theory]
    [InlineData(0f, 100f, 100f)]
    [InlineData(0f, 0f, 0f)]
    [InlineData(100f, 600f, 100f)]
    [InlineData(150f, 30f, 30f)]
    public void AHeaderThatIsNotPinned_PaintsNoMoreThanWhatRemainsToPaint(float offset, float remaining, float paint)
    {
        var header = new SliverPersistentHeader(new Text("Bar"), maxExtent: 200, minExtent: 56);

        header.Layout(At(offset, paint: remaining), Context).PaintExtent.Should().Be(paint);
    }

    [Fact]
    public void AHeaderThatIsNotPinned_BuildsNothingWhereNoCacheRemains()
    {
        var header = new SliverPersistentHeader(new Text("Bar"), maxExtent: 200, minExtent: 56);

        // Starting where no cache is left, with its extent not yet past the cache: only the cache that remains decides.
        header.Layout(Below(remainingCache: 0), Context).LastBuilt.Should().Be(-1);
        header.Layout(Below(remainingCache: 1), Context).LastBuilt.Should().Be(0);
        header.Build(Below(remainingCache: 0), Context).Should().BeOfType<Spacer>();
    }

    [Fact]
    public void AHeaderThatIsNotPinned_LeavesTheBuildOnceItsExtentIsPastTheCache()
    {
        var header = new SliverPersistentHeader(new Text("Bar"), maxExtent: 200, minExtent: 56);

        header.Layout(At(2000), Context).Should().Be(new SliverGeometry(200, 0), "scrolled out: nothing shows, nothing is built");
        header.Layout(At(100), Context).Should().Be(new SliverGeometry(200, 100, 0, 0), "in view it builds its one child, and keeps nothing over the start");
        // 250 of cache keeps it built until it is that far past; at the edge it is out.
        header.Layout(At(449), Context).LastBuilt.Should().Be(0);
        header.Layout(At(450), Context).LastBuilt.Should().Be(-1);
        header.Build(At(2000), Context).Should().BeOfType<Spacer>().Which.FixedLength.Should().Be((Space)200,
            "the view writes a spacer of its extent in its place");
    }

    [Fact]
    public void AHeaderWithNoMinExtent_DoesNotCollapse()
    {
        var header = new SliverPersistentHeader(new Text("Section"), maxExtent: 40, pinned: true);

        header.MinExtent.Should().Be(40);
        header.Layout(At(30), Context).Should().Be(new SliverGeometry(40, 40, 0, 0, MaxScrollObstructionExtent: 40));
        var node = (Pinned)header.Build(At(30), Context);
        node.CollapseExtent.Should().Be(0);
    }

    [Fact]
    public void APinnedHeaderIsBuiltAsAPinnedNode_AtTheOverlapItWasGiven_CollapsingByTheDifferenceOfItsExtents()
    {
        var header = new SliverPersistentHeader(new Text("Bar"), maxExtent: 200, minExtent: 56, pinned: true);

        var node = (Pinned)header.Build(At(0, overlap: 40), Context);

        node.Offset.Should().Be((Space)40, "it pins under the headers before it");
        node.CollapseExtent.Should().Be(144);
        ((Box)node.Child).Style.Height.Should().Be(SizeValue.Fixed(200));
    }

    [Fact]
    public void AHeaderThatIsNotPinned_IsAPinnedNodeInABoxOfExactlyItsExtent_SoItHasNoRoomToMove()
    {
        var header = new SliverPersistentHeader(new Text("Bar"), maxExtent: 200, minExtent: 56);

        var box = (Box)header.Build(At(0), Context);

        box.Style.Height.Should().Be(SizeValue.Fixed(200));
        box.Child.Should().BeOfType<Pinned>().Which.CollapseExtent.Should().Be(144,
            "the look still collapses by where it is drawn");
    }

    [Fact]
    public void AnExtentThatCannotBeHeld_IsRefusedWhereItIsWritten()
    {
        var child = new Text("Bar");

        var below = () => new SliverPersistentHeader(child, maxExtent: -1);
        var nan = () => new SliverPersistentHeader(child, maxExtent: float.NaN);
        var negativeMin = () => new SliverPersistentHeader(child, maxExtent: 100, minExtent: -1);
        var inverted = () => new SliverPersistentHeader(child, maxExtent: 100, minExtent: 101);

        below.Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("maxExtent");
        nan.Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("maxExtent");
        negativeMin.Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("minExtent");
        inverted.Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("minExtent");
    }

    // ---- the group, by arithmetic ---------------------------------------------------------------

    private static SliverMainAxisGroup Section(int index, float headerExtent = 40, int rows = 10, float rowExtent = 50) =>
        new([
            new SliverPersistentHeader(Content($"Header {index}", headerExtent), headerExtent, pinned: true),
            new SliverList(rows, i => Content($"Row {index}.{i}", rowExtent), itemExtent: rowExtent),
        ]);

    [Fact]
    public void AGroup_AnswersTheSumOfItsSliversExtents_AndTheirGeometriesAsItsInner()
    {
        var group = Section(0, rows: 100, rowExtent: 20);

        var geometry = group.Layout(At(0), Context);

        geometry.ScrollExtent.Should().Be(2040);
        geometry.MaxScrollObstructionExtent.Should().Be(0, "its header lets go at its end: it keeps nothing past it");
        geometry.FirstBuilt.Should().Be(0);
        geometry.LastBuilt.Should().Be(0);
        geometry.Inner.Should().HaveCount(2);
        geometry.Inner![0].Should().Be(new SliverGeometry(40, 40, 0, 0, MaxScrollObstructionExtent: 40));
        // The list starts 40 into the group: 560 of the viewport remain, 810 of the cache; items 0 to 40.
        geometry.Inner[1].Should().Be(new SliverGeometry(2000, 560, 0, 40));
    }

    [Fact]
    public void AGroupPastTheCache_BuildsNothing_AndKeepsItsExtent()
    {
        var group = Section(0);

        var geometry = group.Layout(At(2000), Context);

        geometry.Should().Be(new SliverGeometry(540, 0), "it still answers its extent, and builds none of its slivers");
        var node = (Column)group.Build(At(2000), Context);
        node.Should().ContainSingle().Which.Should().BeOfType<Spacer>().Which.FixedLength.Should().Be((Space)540);
        node.Width.Should().Be(SizeValue.Fill, "the column stands for the group's whole width as well as its extent");
    }

    [Theory]
    [InlineData(0f, 100f, 100f)]
    [InlineData(0f, 0f, 0f)]
    [InlineData(100f, 600f, 440f)]
    [InlineData(500f, 600f, 40f)]
    public void AGroup_PaintsNoMoreThanWhatRemainsToPaint(float offset, float remaining, float paint)
    {
        var group = Section(0);

        group.Layout(At(offset, paint: remaining), Context).PaintExtent.Should().Be(paint,
            "the group's 540, less the offset, and never more than the viewport has left");
    }

    [Fact]
    public void AGroupBuildsUpToTheEdgeOfTheCache()
    {
        var group = Section(0);

        // The group ends at 540: with 250 of cache, the last point of it is in the cache while the offset is below 790.
        group.Layout(At(789), Context).LastBuilt.Should().Be(0, "its last point is one inside the cache");
        group.Layout(At(789), Context).Inner.Should().HaveCount(2);
        group.Layout(At(790), Context).LastBuilt.Should().Be(-1, "its end is exactly at the cache's edge");
        group.Layout(At(790), Context).Inner.Should().BeNull();
    }

    [Fact]
    public void AGroupBeyondTheCacheBelowTheView_BuildsNothing()
    {
        var group = Section(0);

        // The group starts where no cache remains.
        group.Layout(new SliverConstraints(0, 0, 0, 0, Viewport, 250, Width), Context).LastBuilt.Should().Be(-1);
        group.Layout(new SliverConstraints(0, 0, 0, 1, Viewport, 250, Width), Context).LastBuilt.Should().Be(0);
    }

    [Fact]
    public void ASliverInAGroup_IsHandedTheOverlapOfTheGroupAndOfTheHeadersBeforeItInTheGroup()
    {
        var probe = new Probe();
        var group = new SliverMainAxisGroup([
            new SliverPersistentHeader(Content("Header", 40), 40, pinned: true),
            probe,
        ]);

        group.Layout(At(0, overlap: 56), Context);

        probe.Seen!.Overlap.Should().Be(96, "the group's 56 under the app bar, and its own header's 40");
        probe.Seen.ScrollOffset.Should().Be(0);
    }

    /// <summary>A sliver that records what it was handed.</summary>
    private sealed class Probe : Sliver
    {
        public SliverConstraints? Seen { get; private set; }

        public List<SliverContext> Contexts { get; } = [];

        public override SliverGeometry Layout(SliverConstraints constraints, SliverContext context)
        {
            Seen = constraints;
            Contexts.Add(context);
            return new SliverGeometry(100, 0);
        }

        public override VisualNode Build(SliverConstraints constraints, SliverContext context)
        {
            Contexts.Add(context);
            return Spacer.Fixed(100);
        }
    }

    [Fact]
    public void ASliverInAGroup_IsHandedTheContextTheGroupWasHanded()
    {
        var probe = new Probe();
        var context = new SliverContext(PhotonTheme.Instance);

        new SliverMainAxisGroup([probe]).Layout(At(0), context);
        new SliverMainAxisGroup([probe]).Build(At(0), context);

        probe.Contexts.Should().HaveCount(3).And.OnlyContain(handed => ReferenceEquals(handed, context),
            "the group lays its slivers out and builds them with the context it was given, as with the constraints' overlap");
    }

    [Fact]
    public void TheView_HandsItsSliversTheThemeItBuildsIn_WhenItBuildsAndWhenItLaysOutOnAScroll()
    {
        var probe = new Probe();
        var host = Open(probe, new SliverList(100, i => Content($"Row {i}", 50), itemExtent: 50));
        var builds = probe.Contexts.Count;

        ScrollTo(host, 30);

        builds.Should().BeGreaterThan(0);
        probe.Contexts.Should().HaveCountGreaterThan(builds, "a scroll lays the slivers out again to learn whether a range moved");
        probe.Contexts.Should().OnlyContain(handed => ReferenceEquals(handed.Theme, PhotonTheme.Instance),
            "the theme of the frame, in the build pass and in the scroll's layout alike");
    }

    // ---- the view, drawn on Photon -------------------------------------------------------------

    [Fact]
    public void ASectionHeaderPinsUnderTheAppBar_ByTheOverlapTheViewHandsIt()
    {
        var host = Open(
            new SliverPersistentHeader(Content("Bar", 200), maxExtent: 200, minExtent: 56, pinned: true),
            Section(0));

        // The bar pins at its own start (nothing is before it), and the section's header 56 under it, at the bar's
        // minimum, as the view added the bar's obstruction to the overlap of what follows.
        PinnedOffsets(host).Should().Equal(0, 56);
    }

    [Fact]
    public void AFarSection_IsNotBuilt_NotEvenItsHeader_AndTheContentKeepsItsExtent()
    {
        var host = Open(Enumerable.Range(0, 50).Select(i => (Sliver)Section(i)).ToArray());

        // 600 of viewport and 250 of cache reach 850 points: sections of 540 each, so the first two.
        TextsOf(host, "Header ").Should().Equal("Header 0", "Header 1");
        // The rows of the far sections are absent as well as their headers: the first section's ten, and the second's
        // that its start (580) and 270 points of the cache left reach.
        TextsOf(host, "Row ").Should().Equal(
            Enumerable.Range(0, 10).Select(i => $"Row 0.{i}").Concat(Enumerable.Range(0, 6).Select(i => $"Row 1.{i}")));
        host.LastFrame!.ScrollRegions.Single().MaxOffset.Should().BeApproximately(27_000 - Viewport, 1f,
            "the content's extent is every section's, built or not");
    }

    [Fact]
    public void AListWindowingInsideASection_BuildsTheViewAgain()
    {
        var host = Open(Section(0, rows: 100, rowExtent: 20));
        TextsOf(host, "Row ").Last().Should().Be("Row 0.40", "the window reaches 850 points: 40 into the group, 810 more");

        // The group's own built range does not move: it is built whole at both offsets. The list inside it moves its
        // window, and the view builds again for that.
        ScrollTo(host, 400);

        var rows = TextsOf(host, "Row ");
        rows.First().Should().Be("Row 0.5", "360 into the list, less the cache of 250: 110 points, item 5");
        rows.Last().Should().Be("Row 0.60");
    }

    [Fact]
    public void ACollapse_BuildsNothingAgain()
    {
        var host = Open(
            new SliverPersistentHeader(Content("Bar", 200), maxExtent: 200, minExtent: 56, pinned: true),
            new SliverList(100, i => Content($"Item {i}", 50), itemExtent: 50));
        // Ten points in, the list's cache reaches item 13: the window the next thirty points leave as it is.
        ScrollTo(host, 10);
        var before = TextsOf(host, "Item ");
        before.Should().Equal(Enumerable.Range(0, 14).Select(i => $"Item {i}"),
            "the window holds items 0 to 13: 600 of viewport and 250 of cache, less the 190 the list starts below");
        host.NeedsRender.Should().BeFalse();

        host.ScrollBy(300, 200, 0, 30);
        host.RenderFrame(new DisplayListBuilder(), 64);

        host.NeedsRender.Should().BeFalse("the header was built, and no list range moved from 10 to 40 points");
        TextsOf(host, "Item ").Should().Equal(before);
        TextsOf(host, "Bar").Should().Equal("Bar");
    }

    [Fact]
    public void AHeaderThatIsNotPinned_LeavesTheBuildThroughTheView_AndASpacerKeepsItsExtent()
    {
        var host = Open(
            new SliverPersistentHeader(Content("Bar", 200), maxExtent: 200, minExtent: 56),
            new SliverList(100, i => Content($"Item {i}", 50), itemExtent: 50));
        TextsOf(host, "Bar").Should().Equal("Bar");

        ScrollTo(host, 2000);

        TextsOf(host, "Bar").Should().BeEmpty("scrolled out of the view and its cache, the header builds nothing");
        TextsOf(host, "Item ").First().Should().Be("Item 31", "1800 into the list, less the cache of 250: 1550 points, item 31");
        host.LastFrame!.ScrollRegions.Single().MaxOffset.Should().BeApproximately(5_200 - Viewport, 1f,
            "the header's extent is still in the content, as a spacer");
    }

    [Fact]
    public void AScrollInsideAGroup_ThatMovesNoRange_BuildsNothing()
    {
        var builds = 0;
        var host = Open(new SliverMainAxisGroup([
            new SliverPersistentHeader(Content("Header", 40), 40, pinned: true),
            new SliverList(100, i => { builds++; return Content($"Row {i}", 20); }, itemExtent: 20),
        ]));
        var before = builds;
        var window = TextsOf(host, "Row ");

        // 810 points of the list are built at the top, items 0 to 40: a point moves neither that window nor the group's.
        ScrollTo(host, 1);
        host.ScrollBy(300, 200, 0, 1);
        host.RenderFrame(new DisplayListBuilder(), 64);

        builds.Should().Be(before, "no sliver's built range moved, so no sliver built again");
        host.NeedsRender.Should().BeFalse();
        TextsOf(host, "Row ").Should().Equal(window);

        // The counter is a real one: a scroll that moves the window builds again.
        ScrollTo(host, 400);
        builds.Should().BeGreaterThan(before);
    }
}
