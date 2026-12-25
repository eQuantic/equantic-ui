using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A container as wide as what it holds stops at the room it stands in, and a word wider than that room breaks in it
/// (#2930). It is what Photon always did, held here because the web follows it: the same trees are the scenes of
/// <c>tests/e2e/tests/long-word.spec.ts</c>.
/// </summary>
public class AWordWiderThanItsContainerTests
{
    private const float Room = 342;

    private static Text Word() => new("Datenschutzerklärungsformularübersicht", TypeRole.Display);
    private static Box Padded(VisualNode child) => new(new BoxStyle { Padding = EdgeInsets.All(8) }, child);
    private static Box Block(float width) => new(new BoxStyle { Width = width, Height = 20 });

    private static VisualNode Into(FlexNode line, params VisualNode[] children)
    {
        foreach (var child in children) line.Add(child);
        return line;
    }

    private static VisualNode Over(Stack stack, params VisualNode[] children)
    {
        stack.Children.AddRange(children);
        return stack;
    }

    private static VisualNode Starting(params VisualNode[] children) =>
        Into(new Column(cross: CrossAlign.Start) { Width = SizeValue.Fill }, children);

    private static VisualNode Hugging(params VisualNode[] children) => Into(new Column(cross: CrossAlign.Start), children);

    private static VisualNode Cells(params VisualNode[] children) => Cells([GridTrack.Flex(), GridTrack.Fixed(40)], children);

    private static VisualNode Cells(GridTrack[] tracks, params VisualNode[] children)
    {
        var grid = new Grid(tracks);
        foreach (var child in children) grid.Add(child);
        return grid;
    }

    private static readonly Dictionary<string, Func<VisualNode>> Containers = new()
    {
        ["column"] = () => Starting(Into(new Column(), Word()), Block(20)),
        ["padded"] = () => Starting(Padded(Word()), Block(20)),
        ["pressed"] = () => Starting(new Pressable(Padded(Word()), () => { }), Block(20)),
        ["stacked"] = () => Starting(Over(new Stack(), Word()), Block(20)),
        ["centred"] = () => Starting(Over(new Stack(Alignment.Center), Word()), Block(20)),
        ["placed"] = () => Over(new Stack { Width = SizeValue.Fill, Height = 200 }, new Positioned(Padded(Word()), top: 0, start: 0)),
        ["alone"] = () => Into(new Row(), Padded(Word())),
        ["wrapped"] = () => Into(new Row(gap: 8, wrap: true), Padded(Word()), Block(40)),
        ["share"] = () => Into(new Row(), Block(40), new Flexible(Starting(Padded(Word())))),
        ["fixed"] = () => Into(new Row(), Block(40), new Box(new BoxStyle { Width = 280 }, new Pressable(Padded(Word()), () => { }))),
        ["cell"] = () => Cells(Starting(Padded(Word())), Block(40)),
        ["window"] = () => Into(new Row(), Block(40), new Box(new BoxStyle { Width = 270 }, Hugging(Padded(Word())))),
        ["capped"] = () => Into(new Row(), Block(40), new Box(new BoxStyle { MaxWidth = 200 }, Hugging(Padded(Word())))),
        ["cappedStack"] = () => Into(new Row(), Block(40), new Box(new BoxStyle { MaxWidth = 200 }, Hugging(Over(new Stack(Alignment.Center), Padded(Word()))))),
        ["pressedShare"] = () => Into(new Row(), Block(40), new Flexible(Hugging(new Pressable(Padded(Word()), () => { })))),
        ["stackedShare"] = () => Into(new Row(), Block(40), new Flexible(Hugging(Over(new Stack(Alignment.Center), Padded(Word()))))),
        ["wrappedShare"] = () => Into(new Row(), Block(40), new Flexible(Into(new Row(gap: 8, wrap: true), Padded(Word()), Block(40)))),
        ["labelled"] = () => Cells([GridTrack.Fixed(60), GridTrack.Auto, GridTrack.Flex()], Block(60), Block(40), Hugging(Padded(Word()))),
    };

    public static TheoryData<string> Names() => new(Containers.Keys);

    [Theory]
    [MemberData(nameof(Names))]
    public void AContainer_StopsAtItsRoom_AndTheWordBreaksInIt(string name)
    {
        var root = LayoutEngine.Layout(Containers[name](), Room, 800,
            new LayoutContext(PhotonTheme.Instance, ApproximateTextMeasurer.Instance));

        var drawn = Within(root).ToList();
        drawn.Should().OnlyContain(node => node.Bounds.X + node.Bounds.Width <= Room + 0.5f, "nothing passes the room");
        drawn.Single(node => node.Text is not null).Text!.Lines.Should().HaveCountGreaterThan(1, "the word breaks in {0}", name);
    }

    /// <summary>A container of something of a width of its own is as wide as it, past the room.</summary>
    [Fact]
    public void AContainer_OfSomethingWiderThanTheRoom_IsAsWideAsIt()
    {
        var root = LayoutEngine.Layout(Starting(Padded(Block(500)), Block(20)), Room, 800,
            new LayoutContext(PhotonTheme.Instance, ApproximateTextMeasurer.Instance));

        root.Children[0].Bounds.Width.Should().Be(516);
    }

    /// <summary>A column as wide as what it holds keeps a word whole, with no room for all of them too.</summary>
    [Fact]
    public void AColumnAsWideAsItsWord_KeepsItWhole()
    {
        var grid = new Grid([GridTrack.Auto, GridTrack.Auto, GridTrack.Auto]);
        for (var i = 0; i < 3; i++) grid.Add(new Text("Bruttoinlandsprodukt", TypeRole.Display));

        var root = LayoutEngine.Layout(grid, Room, 800, new LayoutContext(PhotonTheme.Instance, ApproximateTextMeasurer.Instance));

        Within(root).Where(node => node.Text is not null).Should().OnlyContain(node => node.Text!.Lines.Count == 1);
    }

    private static IEnumerable<LayoutNode> Within(LayoutNode node) => node.Children.SelectMany(Within).Prepend(node);
}
