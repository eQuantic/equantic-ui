using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Every member of the layout vocabulary that takes a distance, given a step (#2468): Photon lays it out, draws it and
/// answers the pointer where it stands, on the scale of the nearest theme. The oracle is the same tree written with the dp
/// the steps come to there: 24 and 27 in a section on a grid of six, 16 and 18 beside it.
/// </summary>
public class LayoutVocabularySpaceNativeTests
{
    private static readonly IAppTheme App = PhotonTheme.Instance;
    private static readonly IAppTheme Six = App.With(spacing: SpaceScale.OnGrid(6));
    private static readonly ColorToken Ink = new(Color.FromRgb(0x20, 0x40, 0x60));

    private static readonly VectorDrawing Desk = new(0, 0, 100, 100,
        [new VectorShape("M0 0h100v100H0z", VectorPaint.Solid(Color.FromRgb(0x20, 0x10, 0x08)))]);

    /// <summary>One rung, and one and a half of another: two distances no literal and no other rung is on both grids.</summary>
    private static readonly Space Step = new(SpaceStep.S4, 1);
    private static readonly Space Part = new(SpaceStep.S3, 1.5f);

    private static Box Leaf(float width = 30, float height = 20) =>
        new(new BoxStyle { Width = width, Height = height, Background = Ink });

    private static Box Stretched() =>
        new(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill, Background = Ink });

    private static Pressable Pressed(VisualNode child) => new(child, () => { });

    private static Grid Cells(Grid grid, params VisualNode[] children)
    {
        foreach (var child in children) grid.Add(child);
        return grid;
    }

    /// <summary>Each member, over a step and a part of one.</summary>
    private static readonly Dictionary<string, Func<Space, Space, VisualNode>> Members = new()
    {
        ["Row.Gap"] = (a, _) => new Row(gap: a) { Leaf(), Leaf(), Leaf() },
        ["Column.Gap"] = (_, b) => new Column(gap: b) { Leaf(), Leaf(), Leaf() },
        ["Row.Gap in a line with a share"] = (a, b) =>
            new Row(gap: a, padding: EdgeInsets.Symmetric(b, 0)) { Leaf(), new Flexible(Leaf()), Leaf() },
        ["Row.RunGap"] = (a, b) => new Box(new BoxStyle { Width = 110 }, new Row(gap: a, wrap: true, runGap: b) { Leaf(), Leaf(), Leaf(), Leaf() }),
        ["Row.RunGap left to the gap"] = (a, _) => new Box(new BoxStyle { Width = 110 }, new Row(gap: a, wrap: true) { Leaf(), Leaf(), Leaf(), Leaf() }),
        ["Row.Padding"] = (a, b) => new Row(padding: new EdgeInsets(a, b, 3, a)) { Leaf(), Leaf() },
        ["Row.Padding of a wrapping line"] = (a, b) =>
            new Box(new BoxStyle { Width = 130 }, new Row(gap: 4, wrap: true, padding: new EdgeInsets(a, b, 3, a)) { Leaf(), Leaf(), Leaf(), Leaf() }),
        ["Column.Padding"] = (a, b) => new Column(padding: new EdgeInsets(b, a, a, 5)) { Leaf(), Leaf() },
        ["BoxStyle.Padding"] = (a, b) => new Box(new BoxStyle { Padding = new EdgeInsets(a, b, 3, a), Border = new Border(2, Ink), Background = Ink }, Leaf()),
        ["BoxStyle.Padding under a pattern of its content"] = (a, b) => new Box(new BoxStyle
        {
            Width = 160, Height = 120, Padding = new EdgeInsets(a, b, 3, a), Border = new Border(2, Ink), CornerRadius = new CornerRadii(9),
            Background = new DrawingPattern(Desk, 50) { Area = BoxArea.Content, ClipTo = BoxArea.Content },
        }),
        ["Grid"] = (a, b) => Cells(new Grid([GridTrack.Fixed(40), GridTrack.Flex(1)], gap: a, rowGap: b,
            padding: new EdgeInsets(b, a, 3, 5)),
            Leaf(), Leaf(), Leaf(), Leaf()),
        ["Grid.RowGap left to the gap"] = (_, b) => Cells(new Grid([GridTrack.Fixed(40), GridTrack.Fixed(40)], gap: b), Leaf(), Leaf(), Leaf(), Leaf()),
        ["Grid that repeats a track"] = (a, _) => Cells(new Grid([GridTrack.AutoFill(60)], gap: a), Leaf(), Leaf(), Leaf(), Leaf(), Leaf()),
        ["Spacer.FixedLength"] = (a, b) => new Column { new Row { Leaf(), Spacer.Fixed(a), Leaf() }, Spacer.Fixed(b), Leaf() },
        ["Positioned from the start"] = (a, b) => new Stack { Children = { Leaf(200, 80), new Positioned(Leaf(), top: a, start: b) } },
        ["Positioned from the end"] = (a, b) => new Stack { Children = { Leaf(200, 80), new Positioned(Leaf(), end: a, bottom: b) } },
        ["Positioned beside a fraction"] = (a, b) =>
            new Stack { Children = { Leaf(200, 80), new Positioned(Leaf(), top: a, start: b,
                topFraction: 0.25f,
                startFraction: 0.5f) } },
        ["Positioned to every edge"] = (a, b) => new Stack
        {
            Children =
            {
                Leaf(200, 80),
                new Positioned(Stretched(), top: 2, end: a, bottom: 3, start: b),
                new Positioned(Stretched(), top: b, end: 2, bottom: a, start: 3),
            },
        },
        ["Pinned.Offset"] = (a, _) => new ScrollView(new Column { new Pinned(Leaf(), a), Leaf(30, 400) },
            height: 100,
            offset: 60),
        ["Pinned.Offset over a padding that ends it"] = (a, b) => new ScrollView(new Column
        {
            new Column(padding: new EdgeInsets(0, 0, 0, b)) { new Pinned(Leaf(), a), Leaf(30, 80) }, Leaf(30, 400),
        },
            height: 100,
            offset: 70),
        ["Pinned.Offset over a box that ends it"] = (a, b) => new ScrollView(new Column
        {
            new Box(new BoxStyle { Padding = new EdgeInsets(0, 0, 0, b), Border = new Border(2, Ink) },
                new Column { new Pinned(Leaf(), a), Leaf(30, 80) }), Leaf(30, 400),
        },
            height: 100,
            offset: 70),
        ["Pinned.Offset that collapses"] = (_, b) => new ScrollView(new Column
            { new Pinned(Leaf(30, 60), b, collapseExtent: 40), Leaf(30, 400) },
            height: 100,
            offset: 25),
        ["Pinned.Offset of a floating header"] = (a, _) => new Column { new Pinned(Pressed(Leaf()), a, @float: true), Leaf() },
        ["Anchored.Gap"] = (a, _) => new Anchored(Leaf(), Pressed(Leaf(60)), gap: a, open: true),
        ["Anchored.Gap above"] = (_, b) => new Anchored(Leaf(), Pressed(Leaf(60)), AnchorPlacement.TopEnd, gap: b, open: true),
        ["Anchored.Gap at a point"] = (a, _) => new Anchored(Leaf(), Pressed(Leaf(60)), at: new Point(4, 6), gap: a, open: true),
        ["SafeArea.Extra"] = (a, b) => new SafeArea(Leaf(), extra: new EdgeInsets(a, b, 3, a)),
        ["Divider.LeadingInset"] = (a, _) => new Divider(DividerInset.Leading, leadingInset: a),
        ["CodeSurface.Notes"] = (a, b) => new CodeSurface(Leaf(120, 60), new CodeEditorController("x")) { Notes = [new Positioned(Leaf(), top: a, start: b)] },
        // The floors a line gives its shares, which the intrinsic walks sum on their own.
        ["the least width of what a line holds"] = (a, b) => new Box(new BoxStyle { Width = 160 }, new Row
        {
            new Flexible(new Box(new BoxStyle { Padding = EdgeInsets.Symmetric(a, 0) },
                new Row(gap: b, padding: EdgeInsets.Symmetric(b, 0)) { Leaf(), Spacer.Fixed(a), new Column(padding: EdgeInsets.Symmetric(a, 0)) { Leaf() } })),
            new Flexible(new Text("words that wrap onto several lines", TypeRole.BodyM)),
        }),
        ["the least height of what a column holds"] = (a, b) => new Column(height: 90)
         .With(new Flexible(new Box(new BoxStyle { Padding = EdgeInsets.Symmetric(0, a), Background = Ink }, Leaf(30, 50))))
         .With(new Flexible(new Column(padding: EdgeInsets.Symmetric(0, b)) { Leaf(30, 50) })),
    };

    public static TheoryData<string> Names
    {
        get
        {
            var names = new TheoryData<string>();
            foreach (var name in Members.Keys) names.Add(name);
            return names;
        }
    }

    /// <summary>What a frame of <paramref name="tree"/> is: where every node stands, what is drawn and what a press hits.</summary>
    private static (List<string> Laid, List<DrawCommand> Drawn, List<Rect> Hit) Frame(VisualNode tree)
    {
        // In from the window's edges, so a panel stands where its placement puts it.
        var root = new Box(new BoxStyle { Padding = EdgeInsets.All(80), Width = SizeValue.Fill, Height = SizeValue.Fill }, tree);
        var host = new PhotonHost(root, App, TestSettings.Light, 480, 1400)
        {
            SmoothScroll = false,
            IconRasterizer = new PortableIconRasterizer(),
        };
        var builder = new DisplayListBuilder();
        var frame = host.RenderFrame(builder);
        var laid = new List<string>();
        void Walk(LayoutNode node, string path)
        {
            // A theme is the only node the two trees do not write alike.
            laid.Add($"{path}{node.Source.NodeKind} {node.Bounds}");
            foreach (var child in node.Children) Walk(child, path + "/");
        }
        Walk(frame.Root, "");
        return (laid, builder.Build().Commands.ToArray().ToList(), frame.HitRegions.Select(region => region.Bounds).ToList());
    }

    /// <summary>The member outside a section, in one on a grid of six and after it, each given its two distances.</summary>
    private static Column Page(Func<Space, Space, VisualNode> member, (Space, Space) outside, (Space, Space) inside) =>
        new(gap: 100)
        {
            member(outside.Item1, outside.Item2),
            new Theme(Six, member(inside.Item1, inside.Item2)),
            member(outside.Item1, outside.Item2),
        };

    [Theory]
    [MemberData(nameof(Names))]
    public void AStepInAMember_IsTheDpOfTheNearestScale_AndTheOneBesideItOfTheOuter(string name)
    {
        var member = Members[name];

        var steps = Frame(Page(member, (Step, Part), (Step, Part)));
        var numbers = Frame(Page(member, (16, 18), (24, 27)));

        steps.Laid.Should().Equal(numbers.Laid, "each node stands where the numbers put it");
        steps.Drawn.Should().Equal(numbers.Drawn, "and is drawn there");
        steps.Hit.Should().Equal(numbers.Hit, "and pressed there");

        // The case is worth nothing where the distance moves nothing.
        var unscaled = Frame(Page(member, (16, 18), (16, 18)));
        (unscaled.Laid.SequenceEqual(numbers.Laid) && unscaled.Drawn.SequenceEqual(numbers.Drawn) && unscaled.Hit.SequenceEqual(numbers.Hit))
            .Should().BeFalse("the section's own scale changes the frame, or this case would pass on any scale");
    }

    /// <summary>What a node laid out keeps for the walks after the measure is resolved, and gone when the node is used again.</summary>
    [Fact]
    public void ANodeUsedAgain_KeepsNoInsetsAndNoDistanceOfTheOneItWas()
    {
        var context = new LayoutContext(Six, ApproximateTextMeasurer.Instance) { Pool = new LayoutNodePool() };
        var first = LayoutEngine.Layout(new Pinned(new Box(new BoxStyle { Padding = EdgeInsets.All(Step) }), Step), 400, 400, context);
        first.Distance.Should().Be(24);
        first.Children[0].Padding.Should().Be(new ResolvedInsets(24, 24, 24, 24));

        context.Pool.RecycleTree(first);
        var again = LayoutEngine.Layout(new InFlow(Leaf()), 400, 400, context);

        again.Distance.Should().Be(0);
        again.Padding.Should().Be(default(ResolvedInsets));
        again.Children[0].Distance.Should().Be(0);
        again.Children[0].Padding.Should().Be(default(ResolvedInsets));
    }
}
