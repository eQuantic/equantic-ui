using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A box is a sliver measured where it stands (#2067): <see cref="SliverToBoxAdapter"/> answers the height its child was
/// last laid out at, the slivers after it are windowed from it, the view keeps it by the box's place, and a box that
/// resizes above the offset moves the offset with it. Drawn on Photon here; the browser runs the same transpiled
/// components in <c>sliver-to-box-adapter.spec.ts</c>.
/// </summary>
public class SliverToBoxAdapterTests
{
    private const float Viewport = 400f;

    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    // ---- the window ----------------------------------------------------------------------------

    [Fact]
    public void ABoxBetweenTwoLists_IsWindowedFromWhatItMeasured()
    {
        var host = Open(TwoListsAround(Row("Banner", 300)));

        Built(host, "Item").Should().BeEmpty("the second list starts at 800, past the cache's 650");
        ContentExtent(host).Should().BeApproximately(2800, 0.01f);

        ScrollTo(host, 1000);

        Built(host, "Item").Should().Equal(Enumerable.Range(0, 43));
        ContentExtent(host).Should().BeApproximately(2800, 0.01f);
    }

    /// <summary>What a server renders: the view's build before anything is laid out, against the viewport guess of 800
    /// points. The box counts 0, so the second list's items are the ones in reach were it at 500.</summary>
    [Fact]
    public void BeforeAnythingIsMeasured_TheBoxIsWholeAndTheListAfterItIsWindowedAsIfItWereNotThere()
    {
        var view = new CustomScrollView(TwoListsAround(Row("Banner", 300))) { Height = SizeValue.Fixed(Viewport) };

        var served = (ScrollView)view.Build(new ComponentContext(Theme));

        var content = (Column)served.Child;
        var box = content.Children[1].Should().BeOfType<Measured>().Subject;
        Texts(box.Child).Should().Equal("Banner");
        Texts(content.Children[2]).Should().Equal(Enumerable.Range(0, 28).Select(i => $"Item {i}"));
    }

    [Fact]
    public void ABoxThatShrinksBelowTheView_BringsTheRowsAfterItIntoTheWindow()
    {
        var tall = new Tall("Banner", 300);
        var host = Open(TwoListsAround(tall));

        tall.Grow(50);
        Settle(host);

        Built(host, "Item").Should().Equal(Enumerable.Range(0, 5));
        Offset(host).Should().Be(0);
    }

    [Fact]
    public void TheGeometryOfAMeasuredBox_IsWhatOfItIsInView()
    {
        var adapter = new SliverToBoxAdapter(Row("Banner", 300));
        var watched = new Watched(adapter);
        Open(watched, List("Item", 100, 20));

        adapter.Layout(Constraints(offset: 100, paint: 400), watched.Context!).Should().Be(new SliverGeometry(300, 200, 0, 0));
        adapter.Layout(Constraints(offset: 0, paint: 120), watched.Context!).Should().Be(new SliverGeometry(300, 120, 0, 0));
        adapter.Layout(Constraints(offset: 900, paint: 400), watched.Context!).Should().Be(new SliverGeometry(300, 0, 0, 0),
            "a box is built wherever the view has scrolled to");
        adapter.Layout(Constraints(offset: 0, paint: 400), new SliverContext(Theme)).Should().Be(new SliverGeometry(0, 0, 0, 0),
            "with no view around it nothing has measured it");
    }

    [Fact]
    public void ABoxUnderAPinnedHeader_ObstructsNothing_WhateverItMeasures()
    {
        var box = new Watched(new SliverToBoxAdapter(Row("Banner", 300)));
        var second = new Watched(new SliverPersistentHeader(Row("Second", 20), 20, pinned: true));
        Open(new SliverPersistentHeader(Row("First", 40), 40, pinned: true), box, second, List("Item", 100, 20));

        box.Handed.Should().AllSatisfy(handed => handed.Overlap.Should().Be(40));
        second.Handed.Should().AllSatisfy(handed => handed.Overlap.Should().Be(40));
    }

    // ---- the measurement stays with its box ----------------------------------------------------

    [Fact]
    public void TheAppBuildsItsSliversAgain_AndTheFirstBuildCountsTheBoxAsItMeasured()
    {
        Watched? after = null;
        var page = new Page(_ =>
        {
            after = new Watched(List("Item", 100, 20));
            return [List("Row", 10, 50), new SliverToBoxAdapter(Row("Banner", 300)), after];
        });
        var host = Open(page);
        ScrollTo(host, 1000);

        page.Rebuild();
        Frame(host);

        after!.Handed[0].ScrollOffset.Should().Be(200, "1000, less the list's 500 and the box's 300");
    }

    [Fact]
    public void AKeyedBoxWhoseNeighbourLeaves_KeepsItsOwnNumber()
    {
        Watched? after = null;
        var page = new Page(version =>
        {
            after = new Watched(List("Item", 100, 20));
            return version == 0 ? [Keyed("a", 300), Keyed("b", 100), after] : [Keyed("b", 100), after];
        });
        var host = Open(page);

        page.Rebuild();
        Frame(host);

        StartOf(after!.Handed[0]).Should().Be(100, "b is 100 tall, and a, which was 300, is gone");
    }

    [Fact]
    public void AGroupTheAppWrote_HandsEachKeyedBoxItsOwnNumber_ByItsKey()
    {
        Group? group = null;
        var page = new Page(version =>
        {
            group = new Group(version == 0 ? [Keyed("b", 100)] : [Keyed("a", 300), Keyed("b", 100)]);
            return [group, List("Item", 100, 20)];
        });
        var host = Open(page);
        group!.Extents[^1].Should().Equal(100);

        page.Rebuild();
        Frame(host);

        group!.Extents[0].Should().Equal([0f, 100f], "the box inserted before counts nothing yet, and b keeps its own");
        Settle(host);
        group!.Extents[^1].Should().Equal(300, 100);
    }

    [Fact]
    public void ARepeatedKey_NeverSharesANumber()
    {
        var after = new Watched(List("Item", 100, 20));
        Open(Keyed("x", 300), Keyed("x", 100), after);

        StartOf(after.Handed[^1]).Should().Be(400);
    }

    /// <summary>A sliver of the app's own that holds two and shows one of them: the second box is as tall as the first and
    /// stands where it stood, so a measurement told once by what is drawn there would never be told of the second.</summary>
    /// <remarks>An empty key is no key, so it leaves the box to its place as none does.</remarks>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void ABoxThatTakesAnothersStand_AtAPlaceOfItsOwn_IsMeasuredForItself(string? key)
    {
        Watched? after = null;
        var page = new Page(version =>
        {
            after = new Watched(List("Item", 100, 20));
            return [new OneOf(version, Stood("First"), Stood("Second")), after];
        });
        var host = Open(page);
        StartOf(after!.Handed[^1]).Should().Be(100);

        page.Rebuild();
        Settle(host);

        Texts(host).Should().Contain("Second");
        StartOf(after!.Handed[0]).Should().Be(0, "it was never measured, and the first box's number is not its own");
        StartOf(after!.Handed[^1]).Should().Be(100, "the second box is 100 tall too, and is counted");

        SliverToBoxAdapter Stood(string text)
        {
            var box = new Column { Width = SizeValue.Fill, Key = key };
            box.Add(Row(text, 100));
            return new SliverToBoxAdapter(box);
        }
    }

    [Fact]
    public void AGroupThatForgetsThePlaces_IsRefused_NamingTheCall()
    {
        var view = new CustomScrollView(
        [
            new Forgets(new SliverToBoxAdapter(Row("First", 80)), new SliverToBoxAdapter(Row("Second", 80))),
        ]);

        view.Invoking(refused => refused.Build(new ComponentContext(Theme)))
            .Should().Throw<InvalidOperationException>().WithMessage("*SliverContext.At*");
    }

    [Fact]
    public void ABoxInAGroupThatLeavesTheBuild_KeepsItsNumberInTheGroupsSpacer()
    {
        var host = Open(Sections());

        ScrollTo(host, 3000);

        Built(host, "Row 0-").Should().BeEmpty("the first group is out of reach");
        Texts(host).Should().NotContain("Box 0");
        GroupNodes(host)[0].Bounds.Height.Should().BeApproximately(620, 0.01f, "the header's 40, the box's 80 and ten rows of 50");
    }

    // ---- what is read stays put ----------------------------------------------------------------

    [Fact]
    public void ABoxThatGrowsAboveTheReader_MovesTheOffsetWithIt()
    {
        var tall = new Tall("Banner", 300);
        var host = Open(TwoListsAround(tall));
        ScrollTo(host, 1000);
        TopOf(host, "Item 10").Should().BeApproximately(0, 0.01f);

        tall.Grow(500);
        Settle(host);

        Offset(host).Should().BeApproximately(1200, 0.01f);
        TopOf(host, "Item 10").Should().BeApproximately(0, 0.01f);
        Built(host, "Item").Should().Equal(Enumerable.Range(0, 43));
    }

    [Fact]
    public void ADisclosureThatOpensInView_LeavesTheOffsetWhereItIs()
    {
        var tall = new Tall("Banner", 300);
        var host = Open(TwoListsAround(tall));
        ScrollTo(host, 600);
        Built(host, "Item").Should().Equal(Enumerable.Range(0, 23));

        tall.Grow(500);
        Settle(host);

        Offset(host).Should().BeApproximately(600, 0.01f, "the box is in view, so it must not move from under the finger");
        Built(host, "Item").Should().Equal(Enumerable.Range(0, 13));
    }

    /// <summary>A pinned header covers the view's start, so a box is above what is read while it ends at or before the
    /// offset plus that header: here from an offset of 300 on, for a box from 40 to 340.</summary>
    [Theory]
    [InlineData(299, 299)]
    [InlineData(300, 500)]
    [InlineData(320, 520)]
    public void ThePinnedHeadersOverTheViewsStart_CountWhenDecidingWhetherABoxIsAboveWhatIsRead(float from, float to)
    {
        var tall = new Tall("Banner", 300);
        var host = Open(new SliverPersistentHeader(Row("Title", 40), 40, pinned: true), new SliverToBoxAdapter(tall),
            List("Item", 100, 20));
        ScrollTo(host, from);

        tall.Grow(500);
        Settle(host);

        Offset(host).Should().BeApproximately(to, 0.01f);
    }

    [Fact]
    public void ASectionMetForTheFirstTimeFromBelow_MovesTheOffsetByItsBox()
    {
        var host = Open(Sections());

        ScrollTo(host, 5000);

        Offset(host).Should().BeApproximately(5080, 0.01f, "the ninth group's box is met above the offset");
        ContentExtent(host).Should().BeApproximately(11_200, 0.01f, "five boxes measured, and fifteen counting nothing");
    }

    /// <summary>A box that shrinks brings the content's end nearer too, and near the end that pulls the view back before
    /// the correction comes: counted from there, one shrink moved the view twice. Here a view of 400 reads item 75 or 80
    /// at its top, and the first frame stands at the new end, 2200.</summary>
    [Theory]
    [InlineData(300, 2300, "Item 75", -100)]
    [InlineData(300, 2400, "Item 80", 0)]
    // Further than the 250 points built beyond the view, which a window counted from the wrong offset would leave empty.
    [InlineData(1000, 3000, "Item 75", -100)]
    [InlineData(1000, 2700, "Item 60", -400)]
    public void ABoxThatShrinksAboveAViewNearItsEnd_MovesItOnce(float extent, float from, string read, float displaced)
    {
        var tall = new Tall("Banner", extent);
        var host = Open(TwoListsAround(tall));
        ScrollTo(host, from);
        TopOf(host, read).Should().BeApproximately(0, 0.01f);

        tall.Grow(100);
        var tops = new List<float>();
        for (var i = 0; i < 3; i++)
        {
            Frame(host);
            tops.Add(TopOf(host, read));
            var first = int.Parse(read["Item ".Length..], System.Globalization.CultureInfo.InvariantCulture);
            Built(host, "Item").Should().Contain(Enumerable.Range(first, 20), "frame {0} draws what is in view", i + 1);
        }

        tops.Should().Equal(displaced, 0, 0);
        Offset(host).Should().BeApproximately(from - (extent - 100), 0.01f);
    }

    /// <summary>Photon draws the frame that shows a new size and reports it, and the next one draws the correction: one
    /// displaced frame, and no more (design, decision 6).</summary>
    [Fact]
    public void OnPhoton_ABoxThatResizesAboveTheOffset_DisplacesOneFrame()
    {
        var tall = new Tall("Banner", 300);
        var host = Open(TwoListsAround(tall));
        ScrollTo(host, 1000);

        tall.Grow(500);
        var tops = new List<float>();
        for (var i = 0; i < 3; i++)
        {
            Frame(host);
            tops.Add(TopOf(host, "Item 10"));
        }

        tops.Should().Equal(200, 0, 0);
        Offset(host).Should().BeApproximately(1200, 0.01f);
    }

    /// <summary>A box that animates above the offset is a run of resizes: each frame is behind by the step it draws, never
    /// by the sum of them, and the frame after the last step is right.</summary>
    [Fact]
    public void OnPhoton_ABoxThatAnimatesAboveTheOffset_DisplacesEachFrameByItsOwnStep()
    {
        var tall = new Tall("Banner", 300);
        var host = Open(TwoListsAround(tall));
        ScrollTo(host, 1000);

        var tops = new List<float>();
        for (var step = 1; step <= 20; step++)
        {
            tall.Grow(300 + 10 * step);
            Frame(host);
            tops.Add(TopOf(host, "Item 10"));
        }

        tops.Should().Equal(Enumerable.Repeat(10f, 20));
        Frame(host);
        TopOf(host, "Item 10").Should().BeApproximately(0, 0.01f);
        Offset(host).Should().BeApproximately(1200, 0.01f);
    }

    /// <summary>Steps under half a point build nothing alone, and add up: the view keeps each exact extent.</summary>
    [Fact]
    public void StepsSmallerThanHalfAPoint_AddUpIntoACorrection()
    {
        var tall = new Tall("Banner", 300);
        var host = Open(TwoListsAround(tall));
        ScrollTo(host, 1000);

        for (var step = 1; step <= 8; step++)
        {
            tall.Grow(300 + 0.25f * step);
            Frame(host);
        }
        Settle(host);

        Offset(host).Should().BeApproximately(1002, 0.01f);
    }

    // ---- what the box holds, and rest ----------------------------------------------------------

    [Fact]
    public void ABoxOutOfView_KeepsWhatItsFieldHolds()
    {
        var host = Open(new SliverToBoxAdapter(new TextEntry("", _ => { }, label: "Field")), List("Item", 400, 20));
        var field = host.LastFrame!.TextRegions.Single().Bounds;
        host.PressDown(field.Right - 1, field.Center.Y);
        host.PressUp(field.Right - 1, field.Center.Y);
        Frame(host);
        host.TextInput("hello");
        Frame(host);

        ScrollTo(host, 5000);
        Built(host, "Item").Should().NotContain(0, "the view has scrolled far past the box");
        ScrollTo(host, 0);

        host.Semantics().Single(node => node.Role == SemanticRole.TextField).Value.Should().Be("hello");
    }

    [Fact]
    public void AViewAtRest_BuildsNothingAgain_AndAsksForNoFrame()
    {
        var builds = 0;
        var host = Open(new SliverToBoxAdapter(Row("Banner", 300)),
            new SliverList(100, i => { builds++; return Row($"Item {i}", 20); }, itemExtent: 20));
        host.NeedsRender.Should().BeFalse("the box is measured and nothing changes");
        var built = builds;

        Frame(host);
        Frame(host);

        host.NeedsRender.Should().BeFalse();
        builds.Should().Be(built);
    }

    // ---- the harness ---------------------------------------------------------------------------

    private static VisualNode Row(string text, float extent) =>
        new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fixed(extent) },
            new Text(text, TypeRole.BodyM, PhotonTheme.Instance.TextPrimary, maxLines: 1));

    private static SliverList List(string name, int count, float extent) =>
        new(count, i => Row($"{name} {i}", extent), itemExtent: extent);

    /// <summary>A list of 10 rows of 50, the box, and a list of 100 items of 20.</summary>
    private static Sliver[] TwoListsAround(VisualNode box) =>
        [List("Row", 10, 50), new SliverToBoxAdapter(box), List("Item", 100, 20)];

    private static SliverToBoxAdapter Keyed(string key, float extent) =>
        new(new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fixed(extent) }) { Key = key });

    /// <summary>Twenty groups of a pinned header of 40, a box of 80 and ten rows of 50.</summary>
    private static Sliver[] Sections() => Enumerable.Range(0, 20).Select(group => (Sliver)new SliverMainAxisGroup(
    [
        new SliverPersistentHeader(Row($"Title {group}", 40), 40, pinned: true),
        new SliverToBoxAdapter(Row($"Box {group}", 80)),
        List($"Row {group}-", 10, 50),
    ])).ToArray();

    private static SliverConstraints Constraints(float offset, float paint) =>
        new(offset, 0, paint, Viewport + 250, Viewport, 250, Viewport);

    /// <summary>Where a sliver handed these constraints at the top of the view starts: what the view's cache of 650 points
    /// has left for it says how much stands before it.</summary>
    private static float StartOf(SliverConstraints constraints) => Viewport + 250 - constraints.RemainingCacheExtent;

    private static PhotonHost Open(params Sliver[] slivers) =>
        Open(new CustomScrollView(slivers) { Height = SizeValue.Fixed(Viewport) });

    private static PhotonHost Open(VisualNode root)
    {
        var host = new PhotonHost(root, Theme, TestSettings.Light, Viewport, Viewport)
        {
            // A wheel glides over many frames; direct offsets make each frame a pure function of the input.
            SmoothScroll = false,
        };
        Frame(host);
        Settle(host);
        return host;
    }

    private static void Frame(PhotonHost host) => host.RenderFrame(new DisplayListBuilder());

    /// <summary>Draws until the host asks for no more: a report builds the next frame.</summary>
    private static void Settle(PhotonHost host)
    {
        var frames = 0;
        do
        {
            Frame(host);
        }
        while (host.NeedsRender && ++frames < 20);
        host.NeedsRender.Should().BeFalse("a view comes to rest");
    }

    private static void ScrollTo(PhotonHost host, float offset)
    {
        host.ScrollBy(100, 200, 0, offset - Offset(host));
        Settle(host);
    }

    private static float Offset(PhotonHost host)
    {
        var region = host.LastFrame!.ScrollRegions.Single();
        return ScrollClock.OffsetOf(region.Element) ?? region.Fallback;
    }

    private static float ContentExtent(PhotonHost host) => host.LastFrame!.ScrollRegions.Single().MaxOffset + Viewport;

    /// <summary>Where the text is drawn, from the view's top.</summary>
    private static float TopOf(PhotonHost host, string text)
    {
        // A frame's bounds are the page's own, each node's counted from the page and not from its parent.
        float? found = null;
        void Walk(LayoutNode node)
        {
            if (node.Source is Text drawn && drawn.PlainContent == text) found = node.Bounds.Y;
            foreach (var child in node.Children) Walk(child);
        }
        Walk(host.LastFrame!.Root);
        return found ?? throw new InvalidOperationException($"'{text}' is not built.");
    }

    private static List<string> Texts(PhotonHost host)
    {
        var found = new List<string>();
        void Walk(LayoutNode node)
        {
            if (node.Source is Text text) found.Add(text.PlainContent);
            foreach (var child in node.Children) Walk(child);
        }
        Walk(host.LastFrame!.Root);
        return found;
    }

    /// <summary>The numbers of the items a list built, by its name, in order.</summary>
    private static List<int> Built(PhotonHost host, string name)
    {
        var prefix = name.EndsWith('-') ? name : name + " ";
        return Texts(host).Where(text => text.StartsWith(prefix, StringComparison.Ordinal))
            .Select(text => int.Parse(text[prefix.Length..], System.Globalization.CultureInfo.InvariantCulture))
            .ToList();
    }

    /// <summary>The laid-out node of each group of <see cref="Sections"/>.</summary>
    private static IReadOnlyList<LayoutNode> GroupNodes(PhotonHost host)
    {
        LayoutNode? Find(LayoutNode node) =>
            node.Source is ScrollView ? node : node.Children.Select(Find).FirstOrDefault(found => found is not null);
        return Find(host.LastFrame!.Root)!.Children[0].Children;
    }

    /// <summary>The words of a built tree, before anything lays it out.</summary>
    private static List<string> Texts(VisualNode node)
    {
        var found = new List<string>();
        void Walk(VisualNode? at)
        {
            switch (at)
            {
                case Text text: found.Add(text.PlainContent); break;
                case Box box: Walk(box.Child); break;
                case Column column: foreach (var child in column.Children) Walk(child); break;
            }
        }
        Walk(node);
        return found;
    }

    /// <summary>A box whose content changes height on its own, with no build of the view: a disclosure, an image that
    /// loads.</summary>
    private sealed class Tall(string text, float height) : StatefulComponent
    {
        private float _height = height;

        public void Grow(float height) => SetState(() => _height = height);

        public override VisualNode Build(ComponentContext context) => Row(text, _height);
    }

    /// <summary>A page that holds a view and builds it again, with slivers made again.</summary>
    private sealed class Page(Func<int, IReadOnlyList<Sliver>> slivers) : StatefulComponent
    {
        private int _version;

        public void Rebuild() => SetState(() => _version++);

        public override VisualNode Build(ComponentContext context) =>
            new CustomScrollView(slivers(_version)) { Height = SizeValue.Fixed(Viewport) };
    }

    /// <summary>A sliver that stands for another and keeps what the view handed it.</summary>
    private sealed class Watched(Sliver inner) : Sliver
    {
        public readonly List<SliverConstraints> Handed = [];
        public SliverContext? Context;

        public override SliverGeometry Layout(SliverConstraints constraints, SliverContext context)
        {
            Handed.Add(constraints);
            Context = context;
            return inner.Layout(constraints, context);
        }

        public override VisualNode Build(SliverConstraints constraints, SliverContext context) =>
            inner.Build(constraints, context);
    }

    /// <summary>A group an app wrote: its slivers one after another, each handed its own context.</summary>
    private sealed class Group(IReadOnlyList<Sliver> slivers) : Sliver
    {
        /// <summary>The scroll extent each sliver answered, at every layout.</summary>
        public readonly List<float[]> Extents = [];

        public override SliverGeometry Layout(SliverConstraints constraints, SliverContext context)
        {
            var extents = new float[slivers.Count];
            var start = 0f;
            for (var i = 0; i < slivers.Count; i++)
            {
                extents[i] = slivers[i].Layout(From(constraints, start), context.At(i, slivers[i])).ScrollExtent;
                start += extents[i];
            }
            Extents.Add(extents);
            return new SliverGeometry(start, Math.Clamp(start - constraints.ScrollOffset, 0, constraints.RemainingPaintExtent),
                0, slivers.Count - 1);
        }

        public override VisualNode Build(SliverConstraints constraints, SliverContext context)
        {
            var column = new Column { Width = SizeValue.Fill };
            var start = 0f;
            for (var i = 0; i < slivers.Count; i++)
            {
                var at = context.At(i, slivers[i]);
                var handed = From(constraints, start);
                column.Add(slivers[i].Build(handed, at));
                start += slivers[i].Layout(handed, at).ScrollExtent;
            }
            return column;
        }

        private static SliverConstraints From(SliverConstraints group, float start) =>
            group with { ScrollOffset = Math.Max(0, group.ScrollOffset - start) };
    }

    /// <summary>A sliver that shows one of the slivers it holds, each at a place of its own.</summary>
    private sealed class OneOf(int index, params Sliver[] held) : Sliver
    {
        public override SliverGeometry Layout(SliverConstraints constraints, SliverContext context) =>
            held[index].Layout(constraints, context.At(index, held[index]));

        public override VisualNode Build(SliverConstraints constraints, SliverContext context) =>
            held[index].Build(constraints, context.At(index, held[index]));
    }

    /// <summary>A group that hands its own context on to both of its boxes.</summary>
    private sealed class Forgets(Sliver first, Sliver second) : Sliver
    {
        public override SliverGeometry Layout(SliverConstraints constraints, SliverContext context)
        {
            var extent = first.Layout(constraints, context).ScrollExtent + second.Layout(constraints, context).ScrollExtent;
            return new SliverGeometry(extent, Math.Clamp(extent - constraints.ScrollOffset, 0, constraints.RemainingPaintExtent), 0, 1);
        }

        public override VisualNode Build(SliverConstraints constraints, SliverContext context)
        {
            var column = new Column { Width = SizeValue.Fill };
            column.Add(first.Build(constraints, context));
            column.Add(second.Build(constraints, context));
            return column;
        }
    }
}
