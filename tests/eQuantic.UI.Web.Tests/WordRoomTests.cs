using System.Text.RegularExpressions;
using eQuantic.UI.Code;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// What the shared stylesheet says of a word's room (#2930) finds each declaration by the class the atomizer gives it. One the
/// realizer writes in other words, <c>align-items:start</c> say, would have another class, and the rule would say nothing to
/// anyone. What the rules do in a browser is <c>tests/e2e/tests/long-word.spec.ts</c>.
/// </summary>
public partial class WordRoomTests
{
    /// <summary>Each declaration the rules name, and the smallest trees that write it: one for each node that has a writer of its
    /// own, so that what one of them says in other words is not found in what another says.</summary>
    private static readonly Dictionary<string, VisualNode[]> Writers = new()
    {
        ["flex-direction:row"] = [new Row()],
        ["flex-wrap:wrap"] = [new Row(wrap: true)],
        ["min-width:0"] = [In(new Row(), new Flexible(new Text("a share"))), In(new Row(), new Box(new BoxStyle { Width = SizeValue.Fill }))],
        ["grid-area:1 / 1"] = [In(new Stack(), new Text("a layer"))],
        ["align-items:flex-start"] = [new Column(cross: CrossAlign.Start), new Row(cross: CrossAlign.Start)],
        ["align-items:center"] = [new Column(cross: CrossAlign.Center), new Row(cross: CrossAlign.Center)],
        ["align-items:flex-end"] = [new Column(cross: CrossAlign.End), new Row(cross: CrossAlign.End)],
        ["align-items:stretch"] = [new Column(cross: CrossAlign.Stretch), new Row(cross: CrossAlign.Stretch)],
        ["align-self:flex-start"] = [.. ThatAligns(CrossAlign.Start)],
        ["align-self:center"] = [.. ThatAligns(CrossAlign.Center)],
        ["align-self:flex-end"] = [.. ThatAligns(CrossAlign.End)],
        ["align-self:stretch"] = [.. ThatAligns(CrossAlign.Stretch)],
        ["width:100%"] =
        [
            new Column { Width = SizeValue.Fill }, new Row { Width = SizeValue.Fill }, new Stack { Width = SizeValue.Fill },
            new Box(new BoxStyle { Width = SizeValue.Fill }),
        ],
        ["width:fit-content"] = [new MergeSemantics(new Text("one stop"))],
        ["flex:1 0 max-content"] = [new ScrollView(new Text("what it scrolls to"), ScrollAxis.Horizontal)],
        ["position:absolute"] = [In(new Stack(), new Positioned(new Text("a corner"), top: 0, start: 0))],
        ["position:fixed"] = [new Pinned(new Text("a header")) { Float = true }],
    };

    public static TheoryData<string> Declarations => [.. Writers.Keys];

    [Theory]
    [MemberData(nameof(Declarations))]
    public void EachDeclarationTheRulesName_IsWrittenByEveryNodeThatSaysIt(string declaration)
    {
        var written = $"eq-{StyleAtomizer.Hash(declaration)}";
        foreach (var node in Writers[declaration])
            ClassesOf(WebRealizer.Lower(node, PhotonTheme.Instance, TypeScale.None, new StyleSink()).Render())
                .Should().Contain(written, "a {0} writes {1}", node.GetType().Name, declaration);
    }

    [Fact]
    public void EveryClassTheRulesName_IsOneOfThose() =>
        AClass().Matches(WordRoom.Rules()).Select(match => match.Value).Distinct()
            .Should().BeEquivalentTo(Writers.Keys.Select(declaration => $"eq-{StyleAtomizer.Hash(declaration)}"));

    /// <summary>
    /// An element with none of the SDK's classes is taken for markup of the app's own, which may be a line, and a word in it is
    /// whole. So an element the SDK writes says whose it is, one that says nothing else of how it is drawn among them: what
    /// stands around a word is every wrapper the vocabulary has, and a container of each kind.
    /// </summary>
    [Fact]
    public void EveryElementTheSdkWritesAroundAWord_HasAClassOfItsOwn()
    {
        var declared = typeof(SingleChildNode).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(SingleChildNode)) && !type.IsAbstract);
        Around(new Text("a word")).OfType<SingleChildNode>().Select(node => node.GetType()).Should().BeEquivalentTo(declared, "each wrapper is asked");

        string.Join(", ", Around(new Text("a word")).Where(node =>
                HoldersOfAWord(WebRealizer.Lower(node, PhotonTheme.Instance, TypeScale.None, new StyleSink()).Render()).Any(TheAppsOwn))
            .Select(node => node.NodeKind)).Should().BeEmpty();

        static bool TheAppsOwn(HtmlNode element) => !(element.Attributes.GetValueOrDefault("class") ?? "").Contains("eq-", StringComparison.Ordinal);
    }

    /// <summary>What may stand around <paramref name="word"/>.</summary>
    private static IEnumerable<VisualNode> Around(VisualNode word) =>
    [
        new Adjustable(word, _ => { }), new Progress(word), new CodeSurface(word, new CodeEditorController()), new Control(word),
        new DragDismiss(word), new Draggable(word), new DropTarget(word, _ => { }), new ContextTarget(word, _ => { }), new Listener(word),
        new RawGestureDetector(word, []), new Focus(word), new FocusScope(word), new Sortable(word, "list", _ => { }), new SortableItem(word, "item"),
        new DropZone(word, "zone", _ => { }), new DragItem(word, "item"), new Flexible(word), new Hoverable(word, _ => { }), new InFlow(word),
        new InView(word, _ => { }), new Measured(word, _ => { }), new LayoutId("x", word), new CustomSingleChildLayout(new PlacedAtOrigin(), word),
        new Link("#", word), new LiveRegion(word), new eQuantic.UI.Primitives.Group(word), new MergeSemantics(word), new ExcludeSemantics(word), new LabelPart(word),
        new DescriptionPart(word), new Semantics(word) { Label = "x" }, new LoopMotion(word, LoopEffect.SlideX, 0, 1, 100),
        new OpacityMask(new LinearOpacityGradient(90, [new(0, 1), new(1, 0)]), word), new Overlay(word), new Pinned(word),
        new Positioned(word, top: 0), new Presence(word), new Pressable(word), new SafeArea(word), new ScrollView(word),
        new SheetSurface(word, new SheetController()), new Shortcut(word, new KeyChord("a"), () => { }), new Simulated(new SimulatedState(), word),
        new TableViewCell(0, 0, word),
        new Box(new BoxStyle(), word), In(new Row(), word), In(new Column(), word), In(new Stack(), word),
        new Navigable(_ => { }, [In(new Row(), word)]), new Navigable(_ => { }, [word], role: NavigableRole.Tree), new AnimatedBuilder(1, _ => word), new Anchored(word, new Text("a panel")),
        new Directionality(TextDirection.RightToLeft, word), new Theme(PhotonTheme.Instance, word),
    ];

    /// <summary>The elements that hold the word, down to its text.</summary>
    private static IEnumerable<HtmlNode> HoldersOfAWord(HtmlNode element) =>
        element.Children.FirstOrDefault(Says) is { } next && element.Tag is not null ? HoldersOfAWord(next).Prepend(element) : [];

    private static bool Says(HtmlNode element) => element.TextContent == "a word" || element.Children.Any(Says);

    private sealed class PlacedAtOrigin : SingleChildLayoutDelegate;

    private static IEnumerable<VisualNode> ThatAligns(CrossAlign cross) =>
        [In(new Column(), new Column { AlignSelf = cross }), In(new Column(), new Row { AlignSelf = cross })];

    private static VisualNode In(FlexNode flex, VisualNode child)
    {
        flex.Add(child);
        return flex;
    }

    private static VisualNode In(Stack stack, VisualNode child)
    {
        stack.Add(child);
        return stack;
    }

    private static IEnumerable<string> ClassesOf(HtmlNode node) =>
        (node.Attributes.GetValueOrDefault("class") ?? "").Split(' ').Concat(node.Children.SelectMany(ClassesOf));

    [GeneratedRegex(@"(?<=\.)eq-[a-z0-9]+(?![a-z0-9-])")]
    private static partial Regex AClass();
}
