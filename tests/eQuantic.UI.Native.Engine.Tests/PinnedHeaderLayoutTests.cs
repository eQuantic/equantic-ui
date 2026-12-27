using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Where a <see cref="Pinned"/> is drawn on Photon (#1558), as the web's <c>position: sticky</c> draws it:
/// at <c>max(flow, min(Offset - CollapseExtent, end - extent))</c> from the viewport's start, <c>end</c> being the
/// end of the parent's content box, at every scroll offset and inside a header that is itself pinned. Each test
/// reads the frame's ABSOLUTE bounds with the scroll view at the origin of a 300 x 600 window, so a header's
/// <c>Bounds.Y</c> is its top from the viewport's start.
/// </summary>
public class PinnedHeaderLayoutTests
{
    private const float Viewport = 600f;

    private static Box Block(float height) => new(new BoxStyle { Width = SizeValue.Fill, Height = height });

    /// <summary>A column of <paramref name="children"/> that fills the width, with the height and the padding it is given.</summary>
    private static Column Content(float? height, EdgeInsets? padding, params VisualNode[] children)
    {
        var column = new Column(gap: 0, padding: padding)
        {
            Width = SizeValue.Fill,
            Height = height is { } fixedHeight ? SizeValue.Fixed(fixedHeight) : default,
        };
        foreach (var child in children) column.Add(child);
        return column;
    }

    /// <summary>The tops of every header in the frame of <paramref name="content"/> scrolled to <paramref name="offset"/>, in tree order.</summary>
    private static List<float> TopsAt(VisualNode content, float offset)
    {
        var host = new PhotonHost(
            new ScrollView(content) { Width = SizeValue.Fill, Height = Viewport, Offset = offset },
            PhotonTheme.Instance, TestSettings.Light, 300, Viewport)
        {
            SmoothScroll = false,
        };
        var frame = host.RenderFrame(new DisplayListBuilder());
        var tops = new List<float>();
        void Walk(LayoutNode node)
        {
            if (node.Source is Pinned) tops.Add(node.Bounds.Y);
            foreach (var child in node.Children) Walk(child);
        }
        Walk(frame.Root);
        return tops;
    }

    /// <summary>A section 600 tall that starts 200 into the content, its header first, with <paramref name="bottomPadding"/> kept below its content.</summary>
    private static Column PageWithASection(float bottomPadding) =>
        Content(null, null,
            Block(200),
            Content(600, new EdgeInsets(0, 0, 0, bottomPadding),
                new Pinned(Block(40), offset: 56),
                Block(540 - bottomPadding)),
            Block(1200));

    [Theory]
    [InlineData(400f, 56f)]
    [InlineData(730f, 30f)]
    [InlineData(800f, -40f)]
    public void AHeaderIsPushedOffAtTheEndOfItsSection(float offset, float top)
    {
        // Pinned under the 56 points above it, then pushed up by its column's end at 800, then gone.
        TopsAt(PageWithASection(bottomPadding: 0), offset).Should().Equal(top);
    }

    [Fact]
    public void AHeaderIsReleasedAtTheContentBoxOfItsSection_NotAtItsOuterEdge()
    {
        // The column ends at 800 but keeps 20 of padding below its content: the web's sticky stops at the content
        // box, so at 710 the header's bottom meets 780 and its top is 740 - 710. The outer edge would say 50.
        TopsAt(PageWithASection(bottomPadding: 20), 710).Should().Equal(30);
    }

    [Fact]
    public void AHeaderAComponentBuilds_PinsAgainstItsSection_NotAgainstTheComponent()
    {
        // A component and a wrapper that draws no box (InView is display: contents on the web) take their child's
        // size, so to the web's sticky they are not a containing block: the section is. Read as the header's parent,
        // either one would leave it no room to move, and it would scroll away at 400 instead of pinning at 56.
        var content = Content(null, null,
            Block(200),
            Content(600, null,
                new SectionHeader(new InView(new Pinned(Block(40), offset: 56), _ => { })),
                Block(560)),
            Block(1200));

        TopsAt(content, 400).Should().Equal(56);
        TopsAt(content, 730).Should().Equal(30);
    }

    [Fact]
    public void AHeaderDirectlyInsideAHeader_IsHeldByIt()
    {
        // A header is the sticky box, so it is the containing block of what it holds, through a component too: the
        // inner one, 40 tall in a header 40 tall, has no room to move toward its Offset of 100 and stays at the outer
        // one's top. Read through the outer header to the column, it would stand at 100.
        var content = Content(null, null,
            Block(100),
            new Pinned(new SectionHeader(new Pinned(Block(40), offset: 100))),
            Block(1500));

        TopsAt(content, 200).Should().Equal(0, 0);
    }

    private sealed class SectionHeader(VisualNode header) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => header;
    }

    [Fact]
    public void AHeaderNestedInAPinnedHeader_PinsInsideIt()
    {
        // The outer header is 300 tall at 100 in flow, scrolled to 200: it pins at 0. The one inside it stands at 50
        // in the outer, and its own Offset of 100 sits below that, so it pins there, inside the outer.
        var content = Content(null, null,
            Block(100),
            new Pinned(Content(300, null, Block(50), new Pinned(Block(40), offset: 100), Block(210))),
            Block(1500));

        TopsAt(content, 200).Should().Equal(0, 100);
    }

    [Fact]
    public void AHeaderWhoseOffsetIsBelowItsPlaceInFlow_SitsAtItsOffsetBeforeAnyScroll()
    {
        var content = Content(null, null, new Pinned(Block(40), offset: 56), Block(2000));

        TopsAt(content, 0).Should().Equal(56);
    }

    [Theory]
    [InlineData(0f, 100f)]
    [InlineData(50f, 50f)]
    public void AHeaderTallerThanTheBoxThatHoldsIt_StaysWhereItStandsInFlow(float offset, float top)
    {
        // The box is 30 tall and the header 40, so the box ends 10 points before the header does. The web's sticky box
        // is shifted toward its line only as far as its containing block lets it, and never against it: the header
        // stays in flow, where releasing it at the box's end would draw it 10 points above its place.
        var content = Content(null, null,
            Block(100),
            new Box(new BoxStyle { Width = SizeValue.Fill, Height = 30 }, new Pinned(Block(40))),
            Block(1200));

        TopsAt(content, offset).Should().Equal(top);
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(72f, -72f)]
    [InlineData(144f, -144f)]
    [InlineData(1000f, -144f)]
    public void ACollapsingHeader_PinsAtItsOffsetLessItsCollapseExtent(float offset, float top)
    {
        // 200 tall, 144 of it collapsing: it goes up with the content for 144 points, then sticks with its last 56.
        var content = Content(null, null, new Pinned(Block(200)) { CollapseExtent = 144 }, Block(1800));

        TopsAt(content, offset).Should().Equal(top);
    }

    [Theory]
    [InlineData(72f, -72f)]
    [InlineData(300f, -300f)]
    public void ACollapsingHeaderWithNoRoomToMove_ScrollsWithTheContent(float offset, float top)
    {
        // In a box of exactly its extent the release leaves it no room, so it scrolls with the content: the way a
        // header that does not pin is built.
        var content = Content(null, null,
            new Box(new BoxStyle { Width = SizeValue.Fill, Height = 200 }, new Pinned(Block(200)) { CollapseExtent = 144 }),
            Block(1800));

        TopsAt(content, offset).Should().Equal(top);
    }

    [Theory]
    [InlineData(0f, 0f, 0f)]
    [InlineData(300f, 0f, -300f)]
    [InlineData(300f, 144f, -300f)]
    [InlineData(1000f, 144f, -400f)]
    public void AHeaderThatIsTheWholeContent_GoesWithTheContent_AsTheWebsStickyDoes(float offset, float collapse, float top)
    {
        // Measured in chromium and in firefox: a sticky box that is the scroll view's only child is its own containing
        // block, so it has no room to move and scrolls away, whatever its Offset and its collapse extent. Photon holds to it:
        // pinning it would draw a lone header where the browser does not (the content is 1000 tall in a view of 600, which
        // scrolls by 400).
        TopsAt(new Pinned(Block(1000)) { CollapseExtent = collapse }, offset).Should().Equal(top);
    }
}
