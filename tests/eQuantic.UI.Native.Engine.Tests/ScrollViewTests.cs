using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Engine.Tests.Golden;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>Spec A6 v1: unbounded child measurement, clamped programmatic offset, clipped realization.</summary>
public class ScrollViewTests
{
    private static Column TallContent(int items = 8)
    {
        var column = new Column(gap: 0) { Width = SizeValue.Fill };
        for (var i = 0; i < items; i++)
        {
            column.Add(new Primitives.Box(new BoxStyle
            {
                Width = SizeValue.Fill,
                Height = 30,
                Background = i % 2 == 0
                    ? PhotonTheme.Instance.Colors(Variant.Primary).Subtle
                    : PhotonTheme.Instance.SurfaceSubtle,
            }));
        }
        return column;
    }

    private static LayoutNode Layout(VisualNode root, float w = 120, float h = 100) =>
        LayoutEngine.Layout(root, w, h, new LayoutContext(PhotonTheme.Instance, new ApproximateTextMeasurer()));

    [Fact]
    public void ChildMeasuresUnbounded_ViewportStaysBounded()
    {
        var scroll = new ScrollView(TallContent()) { Height = SizeValue.Fixed(100), Width = SizeValue.Fill };
        var node = Layout(scroll);

        node.Bounds.Height.Should().Be(100, "the viewport is bounded");
        node.Children[0].Bounds.Height.Should().Be(240, "the child lays out its natural extent (8×30)");
    }

    [Fact]
    public void Offset_TranslatesTheChild_AndClamps()
    {
        var scrolled = Layout(new ScrollView(TallContent()) { Height = SizeValue.Fixed(100), Offset = 50 });
        scrolled.Children[0].Bounds.Y.Should().Be(-50);

        var beyond = Layout(new ScrollView(TallContent()) { Height = SizeValue.Fixed(100), Offset = 999 });
        beyond.Children[0].Bounds.Y.Should().Be(-(240 - 100), "the offset clamps to the max scroll extent");
    }

    // ---- a sideways view's height (#2722) --------------------------------------------------------

    private static LayoutNode SidewaysIn(SizeValue height)
    {
        var view = new ScrollView(new Primitives.Box(new BoxStyle { Width = 500, Height = 300 }), ScrollAxis.Horizontal) { Width = SizeValue.Fill };
        var page = new Column(gap: 0) { Width = SizeValue.Fill, Height = SizeValue.Fixed(200) };
        page.Add(new Primitives.Box(new BoxStyle { Width = SizeValue.Fill, Height = height }, view));
        return Layout(page, 120, 200).Children[0].Children[0];
    }

    [Fact]
    public void ASidewaysView_InAParentThatHugs_IsAsTallAsItsContent_WhateverTheRoom()
    {
        SidewaysIn(SizeValue.Hug).Bounds.Height.Should().Be(300, "it cannot scroll to what a shorter height would cut");
    }

    [Fact]
    public void ASidewaysView_InAParentOfAStatedHeight_IsThatHeight()
    {
        SidewaysIn(SizeValue.Fixed(150)).Bounds.Height.Should().Be(150);
    }

    [Fact]
    public void ADownwardView_InAParentThatHugs_IsStillNoTallerThanItsRoom()
    {
        var page = new Column(gap: 0) { Width = SizeValue.Fill };
        page.Add(new Primitives.Box(new BoxStyle { Width = SizeValue.Fill }, new ScrollView(TallContent())));

        var view = Layout(page).Children[0].Children[0];

        view.Bounds.Height.Should().Be(100, "it scrolls to the rest");
        view.ScrollRange.Should().Be(140);
    }

    [Fact]
    public void ASidewaysView_IsAsTallAsWhatFillsIt_NotAsTheContentWasBeforeItWrappedLess()
    {
        // The grid says how narrow it can be only by being measured, so it is measured at 60 first and at the view's width after.
        var words = new Grid([GridTrack.Flex(1, 60)]) { Width = SizeValue.Fill };
        words.Add(new Text("one two three four five six"));
        var page = new Column(gap: 0) { Width = SizeValue.Fill };
        page.Add(new Primitives.Box(new BoxStyle { Width = SizeValue.Fill },
            new ScrollView(words, ScrollAxis.Horizontal) { Width = SizeValue.Fill, FillViewport = true }));

        var view = Layout(page, 400).Children[0].Children[0];

        view.Children[0].Bounds.Width.Should().Be(400);
        view.Bounds.Height.Should().Be(view.Children[0].Bounds.Height);
        view.Bounds.Height.Should().BeLessThan(Layout(page, 60).Children[0].Children[0].Bounds.Height, "at 60 the same words take more lines");
    }

    /// <summary>A box that fills the view and states its least width is as wide as the wider of the two, as it is in a browser: a
    /// long text in it wraps at the view, and there is nothing to scroll to.</summary>
    [Theory]
    [InlineData(400, 400)]
    [InlineData(200, 300)]
    public void InASidewaysView_ABoxThatFills_IsAsWideAsTheView_OrAsItsLeastWidth(float room, float wide)
    {
        var words = new Primitives.Box(new BoxStyle { Width = SizeValue.Fill, MinWidth = 300 },
            new Text(string.Join(' ', Enumerable.Repeat("words", 60))));

        var view = Layout(new ScrollView(words, ScrollAxis.Horizontal) { Width = SizeValue.Fill, FillViewport = true }, room, 900);

        view.Children[0].Bounds.Width.Should().Be(wide);
        view.ScrollRange.Should().Be(wide - room);
        view.Bounds.Height.Should().BeGreaterThan(40, "the text takes several lines");
    }

    /// <summary>What runs past the width such a box states is scrolled to, and changes nothing beside it: the box keeps its
    /// width and a text in it still wraps there, as in a browser. Measured again with no bound, the text took one line of its
    /// whole length (#2722).</summary>
    [Fact]
    public void InASidewaysView_WhatRunsPastTheBox_IsScrolledTo_AndLeavesTheTextBesideItWrapped()
    {
        var page = new Column(gap: 0) { Width = SizeValue.Fill };
        page.Add(new Text(string.Join(' ', Enumerable.Repeat("words", 60))));
        page.Add(new Primitives.Box(new BoxStyle { Width = 900, Height = 20 }));

        var view = Filled(page);

        view.Children[0].Bounds.Width.Should().Be(400);
        view.Children[0].Children[0].Children[0].Bounds.Height.Should().BeGreaterThan(40, "the text takes several lines");
        view.ScrollRange.Should().Be(500);
    }

    public static TheoryData<string, VisualNode> CutOrFloating => new()
    {
        { "a box that clips", new Primitives.Box(new BoxStyle { Width = SizeValue.Fill, Clip = true }, Wide()) },
        { "a view that scrolls by itself", new ScrollView(Wide(), ScrollAxis.Horizontal) { Width = SizeValue.Fill } },
        { "a bar that floats over the window", new Pinned(Wide()) { Float = true } },
        { "a cell far across a table's viewport", new TableViewport(new UniformTableSpans(1, 20), new UniformTableSpans(9, 100), new TableScroll(),
            height: 20)
            { Cells = { new TableViewCell(0, 8, new Primitives.Box(new BoxStyle { Width = 100, Height = 20 })) } } },
    };

    [Theory]
    [MemberData(nameof(CutOrFloating))]
    public void InASidewaysView_WhatIsCutOrFloats_LeavesNothingToScrollTo(string what, VisualNode content) =>
        Filled(content).ScrollRange.Should().Be(0, what);

    private static Primitives.Box Wide() => new(new BoxStyle { Width = 900, Height = 20 });

    /// <summary>A sideways view 400 wide around a box that fills it and states 300 as its least width.</summary>
    private static LayoutNode Filled(VisualNode content) => Layout(
        new ScrollView(new Primitives.Box(new BoxStyle { Width = SizeValue.Fill, MinWidth = 300 }, content), ScrollAxis.Horizontal)
        {
            Width = SizeValue.Fill,
            FillViewport = true,
        }, 400, 900);

    // ---- content that fills its viewport (#1143) -------------------------------------------------

    [Fact]
    public void AViewportFilledByItsChild_StretchesAShortChildToIt()
    {
        var node = Layout(new ScrollView(TallContent(2)) { Height = SizeValue.Fixed(100), Width = SizeValue.Fill, FillViewport = true });

        node.Children[0].Bounds.Height.Should().Be(100, "content shorter than its viewport is as tall as the viewport");
        node.ScrollRange.Should().Be(0, "and leaves nothing to scroll");
    }

    [Fact]
    public void AViewportFilledByItsChild_StillScrollsALongOne()
    {
        var node = Layout(new ScrollView(TallContent()) { Height = SizeValue.Fixed(100), Width = SizeValue.Fill, FillViewport = true });

        node.Children[0].Bounds.Height.Should().Be(240, "content longer than its viewport keeps its length");
        node.ScrollRange.Should().Be(140);
    }

    /// <summary>A size the content states stands on both axes, as under any stretch and as the web's flex
    /// line keeps it. Its bounds alone were raised to the viewport on the scroll axis, so what it held
    /// stayed laid out for the size it stated (found by Copilot reviewing #1158).</summary>
    [Fact]
    public void AViewportFilledByItsChild_KeepsASizeTheChildStates()
    {
        var node = Layout(new ScrollView(new Primitives.Box(new BoxStyle { Width = 30, Height = 40 }))
        {
            Height = SizeValue.Fixed(100), Width = SizeValue.Fixed(120), FillViewport = true,
        });

        node.Children[0].Bounds.Height.Should().Be(40, "its own height stands");
        node.Children[0].Bounds.Width.Should().Be(30, "and so does its own width");
    }

    /// <summary>A <see cref="Pinned"/> is as tall as its content whatever holds it, a viewport that is filled included, as on
    /// the web (#2590).</summary>
    [Fact]
    public void AViewportFilledByAPinned_LeavesItAsTallAsItsContent()
    {
        var content = new Primitives.Box(new BoxStyle { Height = SizeValue.Fill }, new Primitives.Box(new BoxStyle { Width = 30, Height = 24 }));
        var node = Layout(new ScrollView(new Pinned(content)) { Height = SizeValue.Fixed(100), Width = SizeValue.Fixed(120), FillViewport = true });

        node.Children[0].Bounds.Height.Should().Be(24);
        node.Children[0].Children[0].Bounds.Height.Should().Be(24, "and so is a child that fills it");
    }

    /// <summary>A scroller of its own height inside one that fills keeps that height, and scrolls by what
    /// its content runs past IT: raised to the outer viewport, it kept the range of the height it stated, and
    /// showed blank room past its content (found by Copilot reviewing #1158).</summary>
    [Fact]
    public void AScrollerOfItsOwnHeightInsideAFilledViewport_KeepsItsHeightAndItsRange()
    {
        var inner = new ScrollView(TallContent()) { Height = SizeValue.Fixed(40), Width = SizeValue.Fill };
        var node = Layout(new ScrollView(inner) { Height = SizeValue.Fixed(100), Width = SizeValue.Fill, FillViewport = true });

        var scroller = node.Children[0];
        scroller.Bounds.Height.Should().Be(40);
        scroller.ScrollRange.Should().Be(200, "240 of content in a viewport of 40");
    }

    /// <summary>
    /// A text sizes itself to its lines and takes no stretch while it measures: across a sideways viewport
    /// that fills, it is given the viewport's height as a row's stretch gives it the line's, through a
    /// wrapper that takes its size, which the web's flex line does to the element (found by Copilot reviewing
    /// #1158).
    /// </summary>
    [Fact]
    public void ATextInASidewaysViewportThatFills_IsAsTallAsTheViewport()
    {
        var node = Layout(new ScrollView(new Pressable(new Primitives.Text("row", TypeRole.BodyM), () => { }), ScrollAxis.Horizontal)
        {
            Width = SizeValue.Fixed(120), Height = SizeValue.Fixed(80), FillViewport = true,
        });

        node.Children[0].Bounds.Height.Should().Be(80, "the wrapper is as tall as the viewport");
        node.Children[0].Children[0].Bounds.Height.Should().Be(80, "and so is the text whose size it takes");
    }

    /// <summary>And through a value for its subtree, which is an attribute of the text's own element on the web.</summary>
    [Fact]
    public void ATextUnderAThemeInASidewaysViewportThatFills_IsAsTallAsTheViewport()
    {
        var node = Layout(new ScrollView(new Theme(PhotonTheme.Instance, new Primitives.Text("row", TypeRole.BodyM)), ScrollAxis.Horizontal)
        {
            Width = SizeValue.Fixed(120), Height = SizeValue.Fixed(80), FillViewport = true,
        });

        node.Children[0].Bounds.Height.Should().Be(80);
        node.Children[0].Children[0].Bounds.Height.Should().Be(80, "the text is as tall as the theme around it");
    }

    [Fact]
    public void ASidewaysViewportFilledByItsChild_StretchesItBothWays()
    {
        var content = new Primitives.Box(new BoxStyle(), new Primitives.Box(new BoxStyle { Width = 50, Height = 20 }));
        var node = Layout(new ScrollView(content, ScrollAxis.Horizontal)
        {
            Width = SizeValue.Fixed(120), Height = SizeValue.Fixed(80), FillViewport = true,
        });

        node.Children[0].Bounds.Width.Should().Be(120, "as wide as its viewport");
        node.Children[0].Bounds.Height.Should().Be(80, "and as tall, which is its viewport across");
    }

    /// <summary>What fills a sideways view has no width of its own to give it, and the shares of a row in one are as wide as what
    /// they hold together: the web draws both the same (sideways-scroll.spec.ts, #2938).</summary>
    [Fact]
    public void InASidewaysView_APictureThatFillsAddsNoWidth_AndSharesTakeWhatTheyHold()
    {
        var picture = Layout(new ScrollView(new Canvas(_ => { }, height: 40), ScrollAxis.Horizontal)
        {
            Width = SizeValue.Fixed(200), FillViewport = true,
        });
        (picture.Children[0].Bounds.Width, picture.ScrollRange).Should().Be((200f, 0f));

        foreach (var fills in new[] { false, true })
        {
            var row = new Row(gap: 0);
            foreach (var width in new[] { 180, 60 })
                row.Add(new Flexible(new Primitives.Box(new BoxStyle { Width = width, Height = 20 })));
            var shares = Layout(new ScrollView(row, ScrollAxis.Horizontal) { Width = SizeValue.Fixed(200), FillViewport = fills });
            (shares.Children[0].Bounds.Width, shares.ScrollRange).Should().Be((240f, 40f));
        }
    }

    /// <summary>
    /// A scroll view stretched by its row is as tall as the row, as its `height: 100%` is on the web, so
    /// what fills it fills the row. It kept its content's height, and the row only moved its bounds after it
    /// had measured its content against that height: a code editor's code stopped where its file did.
    /// </summary>
    [Fact]
    public void AScrollViewStretchedByItsRow_FillsTheRow()
    {
        var content = new Primitives.Box(new BoxStyle(), new Primitives.Box(new BoxStyle { Width = 50, Height = 20 }));
        var row = new Row(gap: 0) { Width = SizeValue.Fill, Height = SizeValue.Fixed(90), Cross = CrossAlign.Stretch };
        row.Add(new Flexible(new ScrollView(content, ScrollAxis.Horizontal) { FillViewport = true }));

        var node = Layout(row, 200, 300);

        var scroll = Find(node, n => n.Source is ScrollView)!;
        scroll.Bounds.Height.Should().Be(90, "the row stretches it");
        scroll.Children[0].Bounds.Height.Should().Be(90, "and its content fills what it was given");
    }

    /// <summary>A stack a viewport that fills stretches aligns what it holds in the stretched box, as the web's
    /// grid does in its flex line: it measured at its content's size and was only made larger afterwards, so
    /// a centred box stood at the corner (found by Copilot reviewing #1158).</summary>
    [Fact]
    public void AStackInAViewportThatFills_AlignsWhatItHoldsInTheViewport()
    {
        var stack = new Stack(Alignment.Center);
        stack.Add(new Primitives.Box(new BoxStyle { Width = 20, Height = 20 }));
        var node = Layout(new ScrollView(stack, ScrollAxis.Horizontal)
        {
            Width = SizeValue.Fixed(120), Height = SizeValue.Fixed(80), FillViewport = true,
        });

        (node.Children[0].Bounds.Width, node.Children[0].Bounds.Height).Should().Be((120f, 80f));
        var box = node.Children[0].Children[0].Bounds;
        (box.X, box.Y).Should().Be((50f, 30f), "centred in the viewport it fills");
    }

    /// <summary>A cap stands in a viewport that fills, as the web's `max-height` holds a growing flex item: the
    /// box measured at its cap and was then made as tall as the viewport, with what it held arranged for the
    /// cap (found by Copilot reviewing #1158).</summary>
    [Fact]
    public void ACappedBoxInAViewportThatFills_KeepsItsCap()
    {
        var capped = new Primitives.Box(new BoxStyle { MaxHeight = 40 }, new Primitives.Box(new BoxStyle { Width = 10, Height = 20 }));
        var node = Layout(new ScrollView(capped) { Height = SizeValue.Fixed(100), Width = SizeValue.Fill, FillViewport = true });

        node.Children[0].Bounds.Height.Should().Be(40);
    }

    /// <summary>A grid a viewport that fills stretches is as large as the viewport, as the web's grid is in its
    /// flex item; its tracks stay where they were laid (found by Copilot reviewing #1158).</summary>
    [Fact]
    public void AGridInAViewportThatFills_IsAsLargeAsTheViewport()
    {
        var grid = new Grid([GridTrack.Fixed(20)]);
        grid.Add(new Primitives.Box(new BoxStyle { Width = 20, Height = 20 }));
        var node = Layout(new ScrollView(grid, ScrollAxis.Horizontal)
        {
            Width = SizeValue.Fixed(120), Height = SizeValue.Fixed(80), FillViewport = true,
        });

        (node.Children[0].Bounds.Width, node.Children[0].Bounds.Height).Should().Be((120f, 80f));
        (node.Children[0].Children[0].Bounds.X, node.Children[0].Children[0].Bounds.Y).Should().Be((0f, 0f));
    }

    /// <summary>A component that builds a text is a text to a viewport that fills, as it is to the web's flex
    /// line, which lays out the element it built: its node wrapped the text, and the text stayed one line high
    /// (found by Copilot reviewing #1158).</summary>
    [Fact]
    public void AComponentThatBuildsATextInASidewaysViewportThatFills_IsAsTallAsTheViewport()
    {
        var host = new PhotonHost(new ScrollView(new BuildsAText(), ScrollAxis.Horizontal)
        {
            Width = SizeValue.Fixed(120), Height = SizeValue.Fixed(80), FillViewport = true,
        }, PhotonTheme.Instance, TestSettings.Light, 200, 200);

        var frame = host.RenderFrame(new DisplayListBuilder());

        Find(frame.Root, n => n.Source is BuildsAText)!.Bounds.Height.Should().Be(80);
        Find(frame.Root, n => n.Source is Primitives.Text)!.Bounds.Height.Should().Be(80);
    }

    private sealed class BuildsAText : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => new Primitives.Text("row", TypeRole.BodyM);
    }

    private static LayoutNode? Find(LayoutNode node, Func<LayoutNode, bool> predicate)
    {
        if (predicate(node)) return node;
        foreach (var child in node.Children)
            if (Find(child, predicate) is { } found) return found;
        return null;
    }

    /// <summary>
    /// The viewport is reported as a <see cref="Size"/>, both extents of the room inside the scroller (#2066): a sliver
    /// that lays tiles across a vertical view needs its width, so a view made wider and no taller reports the new width.
    /// The web twin of this case is in <c>scroll-viewport.spec.ts</c>.
    /// </summary>
    [Fact]
    public void AVerticalView_ReportsItsSize_AndItsNewWidthWhenOnlyTheWidthChanges()
    {
        var seen = new List<Size>();
        var scroll = new ScrollView(TallContent())
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            OnViewportChanged = seen.Add,
        };
        var host = new PhotonHost(scroll, PhotonTheme.Instance, TestSettings.Light, 300, 400);

        host.RenderFrame(new DisplayListBuilder());
        seen.Should().NotBeEmpty("the realized frame reports the viewport it laid out");
        seen[^1].Should().Be(new Size(300, 400));

        host.Resize(500, 400);
        host.RenderFrame(new DisplayListBuilder(), 16);

        seen[^1].Should().Be(new Size(500, 400), "a wider viewport is a new size, though its height did not move");
    }

    [Fact]
    public void ScrolledViewport_Golden()
    {
        var scroll = new ScrollView(TallContent()) { Height = SizeValue.Fixed(100), Width = SizeValue.Fill, Offset = 45 };
        var root = new Primitives.Box(new BoxStyle { Padding = EdgeInsets.All(10) }, scroll);

        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(140, 120);
        var host = new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, 140, 120);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        backend.Render(builder.Build(), surface);
        GoldenImage.Match(surface, "scrollview-offset");
    }
}
