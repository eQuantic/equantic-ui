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

    private static VisualNode Cells(params VisualNode[] children)
    {
        var grid = new Grid([GridTrack.Flex(), GridTrack.Fixed(40)]);
        foreach (var child in children) grid.Add(child);
        return grid;
    }

    /// <summary>A line whose share holds a container as wide as the word.</summary>
    private static Row Shared(VisualNode? inTheShare = null, CrossAlign? itself = null)
    {
        var line = new Row { AlignSelf = itself };
        line.Add(Block(40));
        line.Add(new Flexible(inTheShare ?? Hugging(Padded(Word()))));
        return line;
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
        ["share"] = () => Shared(Starting(Padded(Word()))),
        ["fixed"] = () => Into(new Row(), Block(40), new Box(new BoxStyle { Width = 280 }, new Pressable(Padded(Word()), () => { }))),
        ["track"] = () => Cells(Starting(Padded(Word())), Block(40)),
        ["window"] = () => Starting(new Box(new BoxStyle { Width = SizeValue.WindowMinus(Room - 270) }, Shared()), Block(20)),
        ["pressedShare"] = () => Shared(Hugging(new Pressable(Padded(Word()), () => { }))),
        ["stackedShare"] = () => Shared(Hugging(Over(new Stack(Alignment.Center), Padded(Word())))),
        ["wrappedShare"] = () => Shared(Into(new Row(gap: 8, wrap: true), Padded(Word()), Block(40))),
        ["filledShare"] = () => Starting(new Box(new BoxStyle { Width = SizeValue.Fill }, Shared())),
        ["stretchedShare"] = () => Starting(Shared(itself: CrossAlign.Stretch)),
        ["pressedRow"] = () => Into(new Column { Width = SizeValue.Fill }, new Pressable(Shared(), () => { })),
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

    /// <summary>A mark that the alignment of its stack places has the width of the stack, an icon's too.</summary>
    [Fact]
    public void AMarkThatItsStackAligns_BreaksAtTheStack()
    {
        var mark = new Box(new BoxStyle { Padding = EdgeInsets.All(2) }, new Text("99+", TypeRole.BodyM));
        var root = LayoutEngine.Layout(Starting(Over(new Stack(Alignment.TopEnd) { Width = 24, Height = 24 }, Block(24), mark)), Room, 800,
            new LayoutContext(PhotonTheme.Instance, ApproximateTextMeasurer.Instance));

        var drawn = Within(root).Single(node => node.Text is not null);
        drawn.Text!.Lines.Should().HaveCount(2);
        drawn.Bounds.Width.Should().BeLessThanOrEqualTo(20);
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
