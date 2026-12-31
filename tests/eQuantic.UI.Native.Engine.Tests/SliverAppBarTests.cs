using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The app bar that collapses into its toolbar (#1558): <see cref="SliverAppBar"/> occupies its expanded height and
/// collapses to its toolbar's, which is the theme's navigation slot's (the view hands the sliver its theme beside its
/// constraints). Asserted on its own: the header's geometry at the offsets of the spec, then the tree it builds, whole,
/// because the web and Photon realize that tree and read the title, the toolbar and the background from it. The same
/// scenarios run through the transpiled twins in <c>sliver-app-bar.spec.ts</c>.
/// </summary>
public class SliverAppBarTests
{
    private const float Viewport = 600f;

    /// <summary>The view's width, the extent across its axis every sliver is handed.</summary>
    private const float Width = 600f;

    private static readonly IAppTheme Photon = PhotonTheme.Instance;
    private static readonly SliverContext Context = new(Photon);

    private static SliverConstraints At(float offset, float overlap = 0, float cache = 250) =>
        new(offset, overlap, Viewport, Viewport + cache, Viewport, cache, Width);

    private static SliverAppBar Bar(bool pinned = true, float expandedHeight = 200, FlexibleSpaceBar? flexibleSpace = null,
        VisualNode? title = null, VisualNode? leading = null, NavigationTheme? style = null) =>
        new(title ?? "Field guide", leading, null, flexibleSpace, expandedHeight, pinned, style);

    private static IconButton Button(string label) => new(new Icon(Icons.ChevronLeft), label);

    private static VisualNode Cover() =>
        new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill, Background = Photon.SurfaceSubtle });

    private static Pinned BuiltPinned(SliverAppBar bar, float overlap = 0) => (Pinned)bar.Build(At(0, overlap), Context);

    private static Box TheBar(Pinned pinned) => (Box)pinned.Child;

    private static Stack TheStack(Pinned pinned) => (Stack)TheBar(pinned).Child!;

    private static Column TheColumn(Pinned pinned) => (Column)TheStack(pinned).Children[^1];

    private static Row ToolbarRow(Pinned pinned) => (Row)((Box)((Pinned)TheColumn(pinned).Children[0]).Child).Child!;

    private static IEnumerable<VisualNode> Walk(VisualNode node)
    {
        yield return node;
        switch (node)
        {
            case Pinned pinned:
                foreach (var below in Walk(pinned.Child)) yield return below;
                break;
            case Box { Child: { } child }:
                foreach (var below in Walk(child)) yield return below;
                break;
            case Flexible flexible:
                foreach (var below in Walk(flexible.Child)) yield return below;
                break;
            case MergeSemantics merge:
                foreach (var below in Walk(merge.Child)) yield return below;
                break;
            case Stack stack:
                foreach (var child in stack.Children)
                foreach (var below in Walk(child)) yield return below;
                break;
            case FlexNode flex:
                foreach (var child in flex.Children)
                foreach (var below in Walk(child)) yield return below;
                break;
        }
    }

    // ---- the geometry, by arithmetic -----------------------------------------------------------

    [Theory]
    [InlineData(0f, 200f)]
    [InlineData(100f, 100f)]
    [InlineData(144f, 56f)]
    [InlineData(2000f, 56f)]
    public void APinnedBar_OccupiesItsExpandedHeight_AndCollapsesToItsToolbar(float offset, float paint)
    {
        var geometry = Bar().Layout(At(offset), Context);

        geometry.Should().Be(new SliverGeometry(200, paint, 0, 0, MaxScrollObstructionExtent: 56),
            "its header's: it keeps its toolbar over the start, and is built whenever its parent builds");
    }

    [Theory]
    [InlineData(0f, 200f, 0, 0)]
    [InlineData(100f, 100f, 0, 0)]
    [InlineData(144f, 56f, 0, 0)]
    [InlineData(2000f, 0f, 0, -1)]
    public void ABarThatIsNotPinned_ScrollsAwayWithTheContent_AndLeavesTheBuildPastTheCache(float offset, float paint,
        int first, int last)
    {
        var geometry = Bar(pinned: false).Layout(At(offset), Context);

        geometry.Should().Be(new SliverGeometry(200, paint, first, last), "it keeps nothing over the viewport's start");
    }

    [Fact]
    public void AnExpandedHeightBelowTheToolbar_IsTheToolbarsHeight_AndThereIsNothingToCollapse()
    {
        var bar = Bar(expandedHeight: 40);

        bar.Layout(At(0), Context).Should().Be(new SliverGeometry(56, 56, 0, 0, MaxScrollObstructionExtent: 56));
        var pinned = BuiltPinned(bar);
        pinned.CollapseExtent.Should().Be(0);
        TheBar(pinned).Style.Height.Should().Be(SizeValue.Fixed(56));
    }

    /// <summary>No extent to collapse is a bar that has collapsed already, as Flutter draws it: its
    /// <c>FlexibleSpaceBar</c> takes <c>clampDouble(1 - (current - min) / delta, 0, 1)</c>, and <c>clampDouble</c> answers the
    /// maximum for NaN, which is what a delta of zero makes of the quotient. The title is the toolbar's, at its own size and
    /// as the screen's one heading, and the flexible region and the background, whose look fades out at the end of a
    /// collapse in every mode, are not drawn: there is no fraction to publish for them to follow.</summary>
    [Theory]
    [InlineData(0f, CollapseMode.Parallax)]
    [InlineData(0f, CollapseMode.Pin)]
    [InlineData(0f, CollapseMode.None)]
    [InlineData(40f, CollapseMode.Parallax)]
    [InlineData(56f, CollapseMode.Parallax)]
    public void ABarWithNothingToCollapse_IsDrawnFullyCollapsed_ItsTitleTheToolbarsAtScaleOne(float expandedHeight,
        CollapseMode mode)
    {
        var bar = Bar(expandedHeight: expandedHeight, flexibleSpace: new FlexibleSpaceBar(Cover(), mode));

        var pinned = BuiltPinned(bar);

        pinned.CollapseExtent.Should().Be(0);
        var drawn = Walk(pinned).ToList();
        var heading = drawn.OfType<MergeSemantics>().Should().ContainSingle("one level-1 heading").Subject;
        heading.HeadingLevel.Should().Be(1);
        ToolbarRow(pinned).Children.Should().Contain(node => Walk(node).Contains(heading), "the heading is the toolbar's");
        TheColumn(pinned).Children.Should().ContainSingle("the toolbar, and no flexible region under it")
            .Which.Should().BeOfType<Pinned>();
        drawn.OfType<Box>().Should().OnlyContain(box => box.Style.Transform == null, "nothing is scaled: the title is at 1");
        TheStack(pinned).Children.Should().ContainSingle().Which.Should().BeOfType<Column>("no background is drawn");
    }

    [Fact]
    public void ABarWithNothingToCollapse_DrawsTheSameTreeWithOrWithoutAFlexibleSpace()
    {
        var plain = BuiltPinned(Bar(expandedHeight: 0));
        var flexible = BuiltPinned(Bar(expandedHeight: 0, flexibleSpace: new FlexibleSpaceBar(Cover())));

        Walk(flexible).Select(node => node.GetType()).Should().Equal(Walk(plain).Select(node => node.GetType()));
    }

    [Fact]
    public void ABarWhoseExpandedHeightIsNotAHeight_IsRefusedWhereItIsWritten()
    {
        var nan = () => new SliverAppBar("Field guide", expandedHeight: float.NaN);
        var negative = () => new SliverAppBar("Field guide", expandedHeight: -1);
        var infinite = () => new SliverAppBar("Field guide", expandedHeight: float.NegativeInfinity);

        nan.Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("expandedHeight");
        negative.Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("expandedHeight");
        infinite.Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("expandedHeight");
        new SliverAppBar("Field guide", expandedHeight: 0).ExpandedHeight.Should().Be(0, "zero is a bar with nothing to collapse");
    }

    [Fact]
    public void ABarThatIsNotPinned_BuildsASpacerOfItsExtent_WherePastTheCache()
    {
        Bar(pinned: false).Build(At(2000), Context).Should().BeOfType<Spacer>().Which.FixedLength.Should().Be((Space)200);
    }

    // ---- the theme's toolbar -------------------------------------------------------------------

    private static IAppTheme TallBars { get; } = Photon.With(navigation: new NavigationTheme { AppBarHeight = 64 });

    [Fact]
    public void UnderAThemeWhoseSlotSetsAppBarHeight64_TheBarCollapsesTo64_AsAnAppBarUnderItIs64Tall()
    {
        var context = new SliverContext(TallBars);
        var bar = Bar();

        bar.Layout(At(2000), context).Should().Be(new SliverGeometry(200, 64, 0, 0, MaxScrollObstructionExtent: 64));
        var pinned = (Pinned)bar.Build(At(0), context);
        pinned.CollapseExtent.Should().Be(136, "200 less the toolbar's 64");
        var toolbar = (Box)((Pinned)TheColumn(pinned).Children[0]).Child;
        toolbar.Style.Height.Should().Be(SizeValue.Fixed(64));
        ((Box)new AppBar("Field guide").Build(new ComponentContext(TallBars))).Style.Height.Should().Be(SizeValue.Fixed(64));
    }

    [Fact]
    public void ABarsOwnStyle_WinsOverTheThemesSlot_AsAnAppBarsDoes()
    {
        var context = new SliverContext(TallBars);

        Bar(style: new NavigationTheme { AppBarHeight = 72 }).Layout(At(2000), context).PaintExtent.Should().Be(72);
    }

    // ---- the tree ------------------------------------------------------------------------------

    [Fact]
    public void APinnedBar_IsAPinnedNodeAtTheOverlap_CollapsingByTheDifferenceOfItsHeights()
    {
        var pinned = BuiltPinned(Bar(), overlap: 40);

        pinned.Offset.Should().Be((Space)40, "it pins under the headers before it");
        pinned.CollapseExtent.Should().Be(144);
        pinned.ScrolledStyle.Should().BeNull("the bar's boxes follow its collapse, not a threshold");
    }

    [Fact]
    public void ABarThatIsNotPinned_IsThatPinnedNodeInABoxOfExactlyItsHeight_SoItHasNoRoomToMove()
    {
        var box = (Box)Bar(pinned: false).Build(At(0, 40), Context);

        box.Style.Height.Should().Be(SizeValue.Fixed(200));
        var pinned = box.Child.Should().BeOfType<Pinned>().Subject;
        pinned.Offset.Should().Be((Space)40);
        pinned.CollapseExtent.Should().Be(144);
    }

    [Fact]
    public void TheBarsBox_IsTheSurfaceUnderTheContent_AndGainsItsElevationAsItCollapses()
    {
        var box = TheBar(BuiltPinned(Bar()));

        box.Style.Height.Should().Be(SizeValue.Fixed(200));
        box.Style.Background.Should().Be(Brush.Solid(Photon.Surface));
        box.Style.Collapsed.Should().Be(new StyleDiff { Elevation = 2 });
    }

    [Fact]
    public void TheSlotsFillAndElevation_AreTheBarsOwn()
    {
        var fill = new ColorToken(Color.FromRgb(0x12, 0x34, 0x56));
        var box = TheBar(BuiltPinned(Bar(style: new NavigationTheme { Background = fill, ScrolledElevation = 4 })));

        box.Style.Background.Should().Be(Brush.Solid(fill));
        box.Style.Collapsed.Should().Be(new StyleDiff { Elevation = 4 });
    }

    [Fact]
    public void TheToolbar_IsAPinnedHeaderNestedInTheBar_AtTheOverlap_SoItStaysAtTheTopByGeometry()
    {
        var back = Button("Back");
        var bar = new SliverAppBar("Field guide", back, [Button("Search")], new FlexibleSpaceBar(Cover()), 200, true);

        var pinned = BuiltPinned(bar, overlap: 40);

        var toolbar = TheColumn(pinned).Children[0].Should().BeOfType<Pinned>().Subject;
        toolbar.Offset.Should().Be((Space)40, "under the headers before the bar, as the bar is");
        toolbar.CollapseExtent.Should().Be(0, "it collapses nothing: the bar's boxes still follow the bar's fraction through it");
        var box = toolbar.Child.Should().BeOfType<Box>().Subject;
        box.Style.Height.Should().Be(SizeValue.Fixed(56));
        box.Style.Padding.Should().Be(EdgeInsets.Symmetric(4, 0));
        var row = box.Child.Should().BeOfType<Row>().Subject;
        row.Children[0].Should().BeSameAs(back);
        row.Children.Should().HaveCount(3, "the leading, a spacer where the title would be, and the action");
    }

    [Fact]
    public void WithAFlexibleSpace_TheTitleIsNotTheToolbars_AndTheActionsStillStandAtTheEnd()
    {
        var search = Button("Search");
        var bar = new SliverAppBar("Field guide", null, [search], new FlexibleSpaceBar(Cover()), 200, true);

        var row = ToolbarRow(BuiltPinned(bar));

        row.Children.Should().HaveCount(2);
        row.Children[0].Should().BeOfType<Spacer>("it takes what the actions leave");
        row.Children[1].Should().BeSameAs(search);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheBarsTitle_IsOneLevelOneHeading_WithAFlexibleSpaceOrWithout(bool withFlexibleSpace)
    {
        var bar = Bar(flexibleSpace: withFlexibleSpace ? new FlexibleSpaceBar(Cover()) : null);

        var headings = Walk(BuiltPinned(bar)).OfType<MergeSemantics>().Where(merge => merge.HeadingLevel is > 0).ToList();

        headings.Should().ContainSingle().Which.HeadingLevel.Should().Be(1);
        headings[0].Child.Should().BeOfType<Text>().Which.Content.Should().Be("Field guide");
        Walk(BuiltPinned(bar)).OfType<Text>().Should().ContainSingle("the plausible wrong tree draws a toolbar title and a flexible one");
    }

    [Fact]
    public void WithoutAFlexibleSpace_TheTitleIsTheToolbarsAsAnAppBarsIs()
    {
        var pinned = BuiltPinned(Bar(leading: Button("Back")));

        var row = ToolbarRow(pinned);
        var titled = (Box)((Flexible)row.Children[1]).Child;
        titled.Style.Padding.Should().Be(new EdgeInsets(Space.S2, 0, Space.S2, 0));
        titled.Style.Content!.MaxLines.Should().Be(1, "the title's look is stated by its box, as the app bar's is");
        var heading = titled.Child.Should().BeOfType<MergeSemantics>().Subject;
        heading.HeadingLevel.Should().Be(1);
        heading.Child.Should().BeOfType<Text>().Which.HeadingLevel.Should().Be(0, "the semantics node is the heading, not the text");
        TheColumn(pinned).Children.Should().HaveCount(1, "nothing under the toolbar");
    }

    [Fact]
    public void AnyTitle_IsTheBarsHeading_AsAnAppBarsIs_ASemanticsNodeAroundItDrawnAsGiven()
    {
        // Since #2157 the heading is a semantics node around the title, for a text and for a node of the app's own alike,
        // and no text carries the level itself.
        var own = new Row(gap: 4) { new Icon(Icons.Search), new Text("Search") };
        var plain = new Text("Plain");

        foreach (var title in new VisualNode[] { plain, own })
        {
            var drawn = Walk(BuiltPinned(Bar(title: title))).ToList();

            var heading = drawn.OfType<MergeSemantics>().Should().ContainSingle().Subject;
            heading.HeadingLevel.Should().Be(1);
            heading.Child.Should().BeSameAs(title, "the title is drawn as it was given");
            drawn.OfType<Text>().Should().OnlyContain(text => text.HeadingLevel == 0, "the level is the semantics node's");
        }
    }

    [Theory]
    [InlineData(false, 16f)]
    [InlineData(true, 72f)]
    public void TheFlexibleTitle_IsBottomStart_PaddedAsFlutterPadsIt(bool withLeading, float start)
    {
        var bar = Bar(flexibleSpace: new FlexibleSpaceBar(Cover()), leading: withLeading ? Button("Back") : null);

        var region = TheColumn(BuiltPinned(bar)).Children[1].Should().BeOfType<Flexible>().Subject;

        var stack = region.Child.Should().BeOfType<Stack>().Subject;
        stack.Align.Should().Be(Alignment.BottomStart);
        var padded = stack.Children.Should().ContainSingle().Which.Should().BeOfType<Box>().Subject;
        padded.Style.Padding.Should().Be(new EdgeInsets(start, 0, 0, 16));
    }

    [Theory]
    [InlineData(1.5f)]
    [InlineData(2f)]
    public void TheFlexibleTitle_IsScaledFromTheExpandedScale_AnchoredAtItsBottomStart(float scale)
    {
        var bar = Bar(flexibleSpace: new FlexibleSpaceBar(Cover(), expandedTitleScale: scale));

        var padded = (Box)((Stack)((Flexible)TheColumn(BuiltPinned(bar)).Children[1]).Child).Children[0];
        var scaled = padded.Child.Should().BeOfType<Box>().Subject;

        var shift = (scale - 1) / 2;
        scaled.Style.Transform.Should().Be(Transform2D.Scale(scale).WithFractionalTranslate(shift, -shift),
            "the scale is about the box's centre, and the translate brings its bottom-start corner back");
        scaled.Style.Collapsed.Should().Be(new StyleDiff { Transform = Transform2D.Scale(1) });
        scaled.Style.Content!.MaxLines.Should().Be(1, "the title's look is stated by its box, as the app bar's is");
        scaled.Child.Should().BeOfType<MergeSemantics>().Which.HeadingLevel.Should().Be(1);
    }

    // ---- the background and its collapse mode --------------------------------------------------

    /// <summary>The box that cuts the background at the bar's edges.</summary>
    private static Box TheCut(SliverAppBar bar) => (Box)TheStack(BuiltPinned(bar)).Children[0];

    private static Box TheBackground(SliverAppBar bar) => (Box)TheCut(bar).Child!;

    [Fact]
    public void TheBackground_FillsTheBar_BehindTheToolbar_AndFadesAsTheBarCollapses()
    {
        var cover = Cover();

        var background = TheBackground(Bar(flexibleSpace: new FlexibleSpaceBar(cover, CollapseMode.Pin)));

        background.Child.Should().BeSameAs(cover);
        background.Style.Width.Should().Be(SizeValue.Fill);
        background.Style.Height.Should().Be(SizeValue.Fill);
        background.Style.Collapsed!.Opacity.Should().Be(0f, "the surface shows through once the bar has collapsed");
        TheStack(BuiltPinned(Bar(flexibleSpace: new FlexibleSpaceBar(cover)))).Children[^1].Should().BeOfType<Column>(
            "the toolbar and the title are above the background");
    }

    /// <summary>Flutter's <c>FlexibleSpaceBar</c> cuts its background with a <c>ClipRect</c>. Here the cut is a box around
    /// the background, the bar's size, and not the bar's own: the bar draws its shadow outside its edges.</summary>
    [Fact]
    public void TheBackground_IsCutAtTheBarsEdges_AndTheBarItselfIsNot()
    {
        var bar = Bar(flexibleSpace: new FlexibleSpaceBar(Cover()));

        var cut = TheCut(bar);

        cut.Style.Clip.Should().BeTrue("the background moves down past the bar's end as the bar collapses");
        (cut.Style.Width, cut.Style.Height).Should().Be((SizeValue.Fill, SizeValue.Fill));
        cut.Style.Collapsed.Should().BeNull("the cut stays where the bar is, and the background moves inside it");
        TheBar(BuiltPinned(bar)).Style.Clip.Should().BeFalse("the bar's shadow is drawn outside its edges");
    }

    [Fact]
    public void ABarWithNoBackground_HasNoLayerForIt()
    {
        var stack = TheStack(BuiltPinned(Bar(flexibleSpace: new FlexibleSpaceBar())));

        stack.Children.Should().ContainSingle().Which.Should().BeOfType<Column>();
    }

    /// <summary>The background's translate in the collapsed look, by mode: the bar's top is at <c>-c</c> once it has
    /// collapsed by <c>c</c>, so a translate of <c>t</c> puts the background's top at <c>t - c</c>. Flutter's
    /// <c>_getCollapsePadding</c> puts it at <c>-c</c> for <c>pin</c> (it goes up with the bar), at <c>-c / 4</c> for
    /// <c>parallax</c>, and at <c>0</c> for <c>none</c> (it stays where the viewport starts).</summary>
    [Theory]
    [InlineData(CollapseMode.Pin, -144f)]
    [InlineData(CollapseMode.Parallax, -36f)]
    [InlineData(CollapseMode.None, 0f)]
    public void TheBackgrounds_TopOnceTheBarHasCollapsed_IsWhereFlutterPlacesItForTheMode(CollapseMode mode, float top)
    {
        var background = TheBackground(Bar(flexibleSpace: new FlexibleSpaceBar(Cover(), mode)));

        var translate = background.Style.Collapsed!.Transform?.TranslateY ?? 0;
        const float barTop = -144f;
        (barTop + translate).Should().Be(top);
    }

    [Fact]
    public void ParallaxMovesTheBackgroundDownByThreeQuartersOfTheCollapse_NoneByAllOfIt_PinByNone()
    {
        TheBackground(Bar(flexibleSpace: new FlexibleSpaceBar(Cover(), CollapseMode.Parallax)))
            .Style.Collapsed!.Transform.Should().Be(Transform2D.Translate(0, 108));
        TheBackground(Bar(flexibleSpace: new FlexibleSpaceBar(Cover(), CollapseMode.None)))
            .Style.Collapsed!.Transform.Should().Be(Transform2D.Translate(0, 144));
        TheBackground(Bar(flexibleSpace: new FlexibleSpaceBar(Cover(), CollapseMode.Pin)))
            .Style.Collapsed!.Transform.Should().BeNull("the background goes up with the bar, which is the collapse");
    }

    [Fact]
    public void TheCollapsedLooksOfTheBarAreAcceptedByTheBoxStyle()
    {
        // BoxStyle.Collapsed refuses a gradient and a border width where it is written: building a bar of every mode
        // is the proof that none of the looks the bar declares is one.
        foreach (var mode in Enum.GetValues<CollapseMode>())
            Bar(flexibleSpace: new FlexibleSpaceBar(Cover(), mode)).Build(At(0), Context).Should().NotBeNull();
    }

    // ---- through the view, drawn on Photon -----------------------------------------------------

    private static PhotonHost Open(params Sliver[] slivers)
    {
        var host = new PhotonHost(new CustomScrollView(slivers) { Height = SizeValue.Fixed(Viewport) }, Photon,
            TestSettings.Light, 600, Viewport)
        {
            SmoothScroll = false,
        };
        host.RenderFrame(new DisplayListBuilder());
        host.RenderFrame(new DisplayListBuilder(), 16);
        return host;
    }

    private static List<SemanticNode> Headings(PhotonHost host) => host.Semantics().Where(node => node.HeadingLevel > 0).ToList();

    [Theory]
    [InlineData(0f)]
    [InlineData(100f)]
    [InlineData(2000f)]
    public void TheView_DrawsTheBarsTitleOnce_AtEveryStageOfTheCollapse(float offset)
    {
        var host = Open(
            new SliverAppBar("Field guide", Button("Back"), [Button("Search")], new FlexibleSpaceBar(Cover()), 200, true),
            new SliverList(100, i => new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fixed(50) }, new Text($"Item {i}")),
                itemExtent: 50));
        host.ScrollBy(300, 200, 0, offset);
        host.RenderFrame(new DisplayListBuilder(), 32);
        host.RenderFrame(new DisplayListBuilder(), 48);

        var heading = Headings(host).Should().ContainSingle().Subject;
        (heading.Label, heading.HeadingLevel).Should().Be(("Field guide", 1));
    }

    /// <summary>A collapsing bar over a pane beside the one that names the screen says so, and keeps the level it was
    /// given while its title moves from the flexible space into the toolbar (#2675).</summary>
    [Theory]
    [InlineData(0f)]
    [InlineData(2000f)]
    public void ABarOverAPartOfTheScreen_KeepsItsLevel_WhileItCollapses(float offset)
    {
        var host = Open(
            new SliverAppBar("Field guide", flexibleSpace: new FlexibleSpaceBar(Cover()), expandedHeight: 200, pinned: true, headingLevel: 2),
            new SliverList(100, i => new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fixed(50) }, new Text($"Item {i}")),
                itemExtent: 50));
        host.ScrollBy(300, 200, 0, offset);
        host.RenderFrame(new DisplayListBuilder(), 32);
        host.RenderFrame(new DisplayListBuilder(), 48);

        var heading = Headings(host).Should().ContainSingle().Subject;
        (heading.Label, heading.HeadingLevel).Should().Be(("Field guide", 2));
    }

    /// <summary>The background goes down inside the bar as it collapses, by three quarters of the collapse or by all of it, so
    /// its end would go past the bar's (#2774). The background here takes presses: what is under the bar's end is the
    /// row's, and what is over it the background's.</summary>
    [Theory]
    [InlineData(CollapseMode.Pin, 72f)]
    [InlineData(CollapseMode.Parallax, 72f)]
    [InlineData(CollapseMode.None, 72f)]
    [InlineData(CollapseMode.Pin, 2000f)]
    [InlineData(CollapseMode.Parallax, 2000f)]
    [InlineData(CollapseMode.None, 2000f)]
    public void ARowUnderTheBar_TakesItsPress_WhateverTheBackgroundDoes(CollapseMode mode, float offset)
    {
        var pressed = new List<string>();
        var cover = new Pressable(new Box(new BoxStyle
        {
            Width = SizeValue.Fill, Height = SizeValue.Fill, Background = new ColorToken(CoverInk),
        }), () => pressed.Add("background"));
        var host = Open(
            new SliverAppBar("Field guide", null, null, new FlexibleSpaceBar(cover, mode), 200, true),
            new SliverList(100, i => new Pressable(
                new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fixed(50) }), () => pressed.Add("row")),
                itemExtent: 50));
        host.ScrollBy(300, 300, 0, offset);
        host.RenderFrame(new DisplayListBuilder(), 32);
        var frame = new DisplayListBuilder();
        var bar = Nodes(host.RenderFrame(frame, 48).Root).Single(node => node.Source is Pinned { CollapseExtent: > 0 });
        var end = bar.Bounds.Y + bar.Bounds.Height;
        end.Should().Be(200 - Math.Min(offset, 144), "the bar ends where its collapse has brought it");

        // Down the 108 points a parallax background would reach once the bar has collapsed, and the 144 of one that stays.
        for (var y = end + 2; y < end + 144; y += 10)
        {
            pressed.Clear();
            host.Tap(300, y).Should().BeTrue();
            pressed.Should().Equal(["row"], $"{y} is under the bar, which ends at {end}");
        }

        // Halfway through the collapse the background still shows, so what it paints ends with the bar too.
        var fill = frame.Build().Commands.ToArray()
            .Single(c => c.Kind == DrawCommandKind.FillRRect && c.Paint.Color == CoverInk);
        fill.Clip.Should().NotBeNull();
        (fill.Clip!.Value.Rect.Y + fill.Clip.Value.Rect.Height).Should().BeApproximately(end, 0.01f,
            "the background is cut at the bar's end");
    }

    private static readonly Color CoverInk = Color.FromRgb(0x12, 0x34, 0x56);

    // ---- a bar that is the whole content --------------------------------------------------------

    /// <summary>Every node of a frame, in tree order; a frame's bounds are absolute, from the window's origin.</summary>
    private static IEnumerable<LayoutNode> Nodes(LayoutNode node)
    {
        yield return node;
        foreach (var child in node.Children)
        foreach (var below in Nodes(child)) yield return below;
    }

    /// <summary>A pinned bar that is the whole content has no room to move: it goes with the content, on the web (measured,
    /// in chromium and in firefox) and on Photon alike. What it still owes is how far it has collapsed, which the web
    /// publishes from where the bar is drawn and Photon published only for a header held by a node of the content, never
    /// for the content itself: a lone bar kept its expanded title and its background however far it went up.</summary>
    [Fact]
    public void ALoneBarInAViewShorterThanItself_PublishesTheFractionItIsDrawnAt_AndKeepsItsToolbarAtTheStart()
    {
        // 200 tall in a view of 100: it scrolls by 100, which is all there is, and a wheel asking for 300 gets that.
        var host = new PhotonHost(
            new CustomScrollView([new SliverAppBar("Inbox", null, null, new FlexibleSpaceBar(Cover()), 200, true)])
            {
                Height = SizeValue.Fixed(100),
            }, Photon, TestSettings.Light, 600, 100)
        {
            SmoothScroll = false,
        };
        host.RenderFrame(new DisplayListBuilder());
        host.RenderFrame(new DisplayListBuilder(), 16);
        host.ScrollBy(300, 50, 0, 300);
        host.RenderFrame(new DisplayListBuilder(), 32);
        host.RenderFrame(new DisplayListBuilder(), 48);

        var drawn = Nodes(host.RenderFrame(new DisplayListBuilder(), 64).Root).ToList();
        var bar = drawn.Single(node => node.Source is Pinned { CollapseExtent: > 0 });
        bar.Bounds.Y.Should().Be(-100, "it goes with the content: nothing follows it for it to be held against");
        bar.CollapseFraction.Should().BeApproximately(100f / 144, 1e-4f, "the fraction the web publishes from where it is drawn");
        var toolbar = drawn.Single(node => node.Source is Pinned { CollapseExtent: 0 });
        toolbar.Bounds.Y.Should().Be(0, "the toolbar stays at the viewport's start, pinned inside the bar");
    }
}
