using eQuantic.UI.Components;
using eQuantic.UI.Web;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The list-detail pane. The first catalog component that is itself ADAPTIVE, so what is pinned here
/// is the rule: which panes exist at which width, and what the compact half does with a back
/// affordance that must not appear beside a detail the reader can already see.
/// </summary>
public class ListDetailTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static IEnumerable<HtmlNode> Walk(HtmlNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var descendant in Walk(child))
                yield return descendant;
    }

    private static HtmlNode Render(VisualNode node) => WebRealizer.Lower(node, Theme).Render();

    private static IReadOnlyList<string> TextsIn(HtmlNode node) =>
        Walk(node)
            .Select(candidate => candidate.TextContent)
            .Where(text => text is { Length: > 0 })
            .Select(text => text!)
            .ToList();

    private static VisualNode Inbox() => new ScrollView(new Column(gap: 0)
    {
        new ListItem("First message", "Someone", onPressed: () => { }),
        new ListItem("Second message", "Someone else", onPressed: () => { }),
    });

    /// <summary>
    /// BOTH panes exist in the markup, gated by media queries rather than chosen at runtime: that is
    /// what makes the right one already on screen at first paint, before any JavaScript runs.
    /// </summary>
    [Fact]
    public void TheWebEmitsBothShapes()
    {
        var html = Render(new ListDetail(Inbox, () => new Text("The message body"),
            title: () => "Message detail", listTitle: () => "Inbox", onBack: () => { }));

        var texts = TextsIn(html);
        // The detail's title appears in BOTH variants' bars — the compact one beside the back
        // affordance and the wide one over the right pane.
        texts.Count(text => text == "Message detail").Should().Be(2,
            "the compact tree and the wide tree are both emitted");
        // The list only exists in the wide tree here: compact shows one pane, and something is chosen.
        texts.Count(text => text == "First message").Should().Be(1);
        texts.Should().Contain("Inbox", "the list pane keeps its own bar beside the detail");
        // The variants are GATED, not branched: the atomizer mints one media class per range, so the
        // browser picks the shape with no JavaScript and no measurement.
        var sink = new StyleSink();
        var element = WebRealizer.Lower(
            new ListDetail(Inbox, () => new Text("The message body"), title: () => "Message detail"),
            Theme, TypeScale.None, sink);

        element.Children.Should().HaveCount(2);
        ((HtmlElement)element.Children[0]).ClassName.Should()
            .StartWith(AdaptiveGates.CompactUntil(WindowSizeClasses.ExpandedMinDp));
        ((HtmlElement)element.Children[1]).ClassName.Should()
            .StartWith(AdaptiveGates.ExpandedFrom(WindowSizeClasses.ExpandedMinDp));
        sink.Css.Should().Contain("@media (min-width: 840px)");
    }

    /// <summary>
    /// Nothing chosen, the list is on screen in BOTH shapes — the compact screen and the wide left
    /// pane — and each shape builds its own. The contract this replaces handed ONE list node to both
    /// and pinned that it rendered twice. It did, and for a stateful list that was one instance
    /// mounted at two places: one state driving two copies.
    /// </summary>
    [Fact]
    public void EachShapeBuildsItsOwnList()
    {
        var built = 0;
        var html = Render(new ListDetail(() =>
        {
            built++;
            return Inbox();
        }, listTitle: () => "Inbox"));

        built.Should().Be(2, "one list per shape that shows it");
        var texts = TextsIn(html);
        texts.Count(text => text == "First message").Should().Be(2,
            "nothing is chosen, so the list is the compact screen AND the wide left pane");
        texts.Count(text => text == "Inbox").Should().Be(2);
    }

    /// <summary>
    /// The built tree, walked through every node-typed property: no instance is reachable by two
    /// paths, in either state. Under the AdaptiveNode two paths are two mounts on the web.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NoNodeIsReachableByTwoPaths(bool chosen)
    {
        var built = new ListDetail(Inbox, chosen ? () => new Text("The message body") : null,
            title: () => "Message detail", listTitle: () => "Inbox", onBack: () => { },
            placeholder: new Text("Pick a message")).BuildContainedAlone(Context());

        NodePlacements.Shared(built).Should().BeEmpty("a node belongs to ONE tree, so each shape builds its own");
    }

    /// <summary>
    /// The symptom itself, on the realizer that produced it: every stateful pane the app builds is
    /// built — and so mounted — exactly once. With the list handed over as one node, the web built
    /// it twice (once per shape) and the browser then kept one instance at two paths.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OnTheWeb_EveryStatefulPaneIsBuiltOnce(bool chosen)
    {
        var lists = new List<Probe>();
        var details = new List<Probe>();

        VisualNode NewList()
        {
            var probe = new Probe("the list");
            lists.Add(probe);
            return probe;
        }

        VisualNode NewDetail()
        {
            var probe = new Probe("the detail");
            details.Add(probe);
            return probe;
        }

        WebRealizer.Lower(new ListDetail(NewList, chosen ? NewDetail : null), Theme).Render();

        lists.Concat(details).Should().OnlyContain(probe => probe.Builds == 1,
            "each shape mounts its own instance, and mounts it once");
        lists.Should().HaveCount(chosen ? 1 : 2,
            "the list is in the wide shape, and in the compact one while nothing is chosen");
        details.Should().HaveCount(chosen ? 2 : 0, "a chosen detail is a pane in both shapes");
    }

    private sealed class Probe(string marker) : StatefulComponent
    {
        public int Builds { get; private set; }

        public override VisualNode Build(ComponentContext context)
        {
            Builds++;
            return new Text(marker, TypeRole.BodyM);
        }
    }

    /// <summary>
    /// The titles take the panes' door, for the panes' reason (#2086, extending #366): each title is drawn in both
    /// shapes, so each shape builds its own, and a title of the app's own that keeps state (a count that updates) is
    /// built, and mounted, once per shape that shows it. A title built once and handed to both shapes is one instance
    /// at two paths, built twice, and this fails on it.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OnTheWeb_EveryStatefulTitleIsBuiltOncePerShape(bool chosen)
    {
        var listTitles = new List<Probe>();
        var detailTitles = new List<Probe>();

        VisualNode Track(List<Probe> built, string marker)
        {
            var probe = new Probe(marker);
            built.Add(probe);
            return probe;
        }

        WebRealizer.Lower(new ListDetail(Inbox, chosen ? () => new Text("The message body") : null,
            listTitle: () => Track(listTitles, "Inbox"),
            title: () => Track(detailTitles, "Message detail")), Theme).Render();

        listTitles.Concat(detailTitles).Should().OnlyContain(probe => probe.Builds == 1,
            "each shape mounts its own title, and mounts it once");
        listTitles.Should().HaveCount(chosen ? 1 : 2,
            "the list's bar is in the wide shape, and in the compact one while nothing is chosen");
        detailTitles.Should().HaveCount(chosen ? 2 : 1,
            "the detail's bar is in the wide shape, and in the compact one once something is chosen");
    }

    /// <summary>
    /// In each shape a pane is built before its title, so a title may say what its pane's builder just found (#2675):
    /// here the list counts its rows, and the bar over it reads that count and not the one of the build before.
    /// </summary>
    [Theory]
    [InlineData(false, "list 1, over list 1, list 2, over list 2, over nothing")]
    [InlineData(true, "detail 1, over detail 1, list 1, over list 1, detail 2, over detail 2")]
    public void InEachShape_APaneIsBuiltBeforeItsTitle(bool chosen, string expected)
    {
        var order = new List<string>();
        var (lists, details) = (0, 0);

        VisualNode Built(string name)
        {
            order.Add(name);
            return new Text(name);
        }

        new ListDetail(() => Built($"list {++lists}"), chosen ? () => Built($"detail {++details}") : null,
            listTitle: () => Built($"over list {lists}"),
            title: () => Built(details == 0 ? "over nothing" : $"over detail {details}")).BuildContainedAlone(Context());

        string.Join(", ", order).Should().Be(expected);
    }

    /// <summary>
    /// A title of the app's own, a glyph beside the words, is the bar's title in each shape, and the bar makes it
    /// the screen's one heading, named by its words: a row is a box, so the heading is a <c>div</c> with
    /// <c>role="heading"</c> at level 1 holding the glyph and the words.
    /// </summary>
    [Fact]
    public void ATitleOfTheAppsOwn_IsTheBarsTitle_AndItsHeading_InEachShape()
    {
        var html = Render(new ListDetail(Inbox,
            listTitle: () => new Row(gap: Space.S1) { new Icon(Icons.Mail), new Text("Inbox") }));

        var headings = Walk(html).Where(node => node.Attributes.GetValueOrDefault("role") == "heading").ToList();

        headings.Should().HaveCount(2, "nothing is chosen, so the list's bar is in both shapes");
        headings.Should().OnlyContain(heading => heading.Attributes.GetValueOrDefault("aria-level") == "1"
            && TextsIn(heading).Contains("Inbox")
            && Walk(heading).Any(node => node.Tag == "svg"),
            "the glyph and the words are one level-1 heading, as the bar makes any title");
    }

    /// <summary>A string still reads through the builder: the words are phrasing content, so the bar's heading is
    /// an <c>h1</c> in each shape, as it was when the title was a string.</summary>
    [Fact]
    public void AStringTitle_ThroughItsBuilder_IsAnH1_InEachShape()
    {
        var html = Render(new ListDetail(Inbox, listTitle: () => "Inbox"));

        var headings = Walk(html).Where(node => node.Tag == "h1").ToList();

        headings.Should().HaveCount(2, "nothing is chosen, so the list's bar is in both shapes");
        headings.Should().OnlyContain(heading => TextsIn(heading).SequenceEqual(new[] { "Inbox" }),
            "each shape's bar holds its own heading of the words");
    }

    /// <summary>A builder that returns nothing draws no bar, as a null title did: <c>() =&gt; open?.Subject</c> for an
    /// item with no subject reaches the pane as a null node, and a bar around nothing is an empty heading.</summary>
    [Fact]
    public void ATitleBuilderThatReturnsNothing_DrawsNoBar_InEitherShape()
    {
        string? subject = null;

        var html = Render(new ListDetail(Inbox, listTitle: () => subject));

        Walk(html).Where(node => node.Tag == "h1").Should().BeEmpty("no shape has a title to head it with");
        TextsIn(html).Should().Contain("First message", "the list itself is still drawn");
    }

    /// <summary>
    /// A screen has ONE level-1 heading, and the wide shape has both bars on screen (#2675): each was an <c>h1</c>, so a
    /// reader and a crawler met two names for one page. The list's names it and the detail's is one level under. The compact
    /// shape shows one pane, so its title is the name; so is the detail's where the list has none, a builder that returns
    /// nothing included, or one that returns a text with no words, which is no heading on either target.
    /// </summary>
    [Theory]
    [InlineData("Inbox", 1, "h1 Message detail", "h1 Inbox, h2 Message detail")]
    [InlineData(null, 1, "h1 Message detail", "h1 Message detail")]
    [InlineData("", 1, "h1 Message detail", "h1 Message detail")]
    [InlineData(" ", 1, "h1 Message detail", "h1 Message detail")]
    [InlineData("Inbox", 2, "h2 Message detail", "h2 Inbox, h3 Message detail")]
    [InlineData(null, 2, "h2 Message detail", "h2 Message detail")]
    [InlineData("Inbox", 6, "h6 Message detail", "h6 Inbox, h6 Message detail")]
    public void InEachShape_OneTitleNamesTheScreen_AndTheOtherIsUnderIt(string? listTitle, int level, string compact, string wide)
    {
        var shape = (AdaptiveNode)new ListDetail(Inbox, () => new Text("The message body"), onBack: () => { },
            listTitle: () => listTitle, title: () => "Message detail", headingLevel: level).BuildContainedAlone(Context());

        static string Headings(HtmlNode html) => string.Join(", ", Walk(html)
            .Where(node => node.Tag is ['h', >= '1' and <= '6'])
            .Select(node => $"{node.Tag} {string.Concat(TextsIn(node))}"));

        Headings(Render(shape.Compact)).Should().Be(compact);
        Headings(Render(shape.Expanded!)).Should().Be(wide);
    }

    /// <summary>With no detail title the list's stays the name, and with nothing chosen the detail's bar over the
    /// placeholder is under it as well.</summary>
    [Fact]
    public void TheWideDetailBarIsUnderTheListsTitle_WithNothingChosenToo()
    {
        var wide = ((AdaptiveNode)new ListDetail(Inbox, listTitle: () => "Inbox", title: () => "Nothing open")
            .BuildContainedAlone(Context())).Expanded!;

        Walk(Render(wide)).Where(node => node.Tag is "h1" or "h2").Select(node => $"{node.Tag} {string.Concat(TextsIn(node))}")
            .Should().Equal("h1 Inbox", "h2 Nothing open");
    }

    /// <summary>An <c>onBack</c> passed by position stays the way back. A lambda whose value is a string, such as
    /// <c>() =&gt; _openId = null</c>, also converts to a title's builder, so with the titles before <c>onBack</c> it
    /// became the list's title without an error, and un-chose the item while the list was being built.</summary>
    [Fact]
    public void AnOnBackPassedByPosition_IsTheWayBack_AndNeverATitle()
    {
        string? openId = "first";
        var pane = new ListDetail(Inbox, () => new Text("The message body"), () => openId = null);

        Render(pane);

        pane.ListTitle.Should().BeNull("the lambda is the way back");
        openId.Should().Be("first", "building the shapes chooses nothing and un-chooses nothing");
        pane.OnBack!();
        openId.Should().BeNull();
    }

    /// <summary>Nothing chosen on a phone means the LIST is the screen: no detail bar, and no back
    /// affordance to a place the reader never left.</summary>
    [Fact]
    public void WithNothingChosen_TheCompactShapeIsTheListAlone()
    {
        var compact = ((AdaptiveNode)new ListDetail(Inbox,
            title: () => "Message detail", listTitle: () => "Inbox", onBack: () => { })
            .BuildContainedAlone(Context())).Compact;

        var texts = TextsIn(Render(compact));
        texts.Should().Contain("Inbox");
        texts.Should().NotContain("Message detail", "no detail is open, so its bar has no business here");
    }

    /// <summary>And with something chosen, the detail REPLACES it — one pane at a time is the whole
    /// difference between a phone and a tablet here.</summary>
    [Fact]
    public void WithSomethingChosen_TheCompactShapeIsTheDetail()
    {
        var compact = ((AdaptiveNode)new ListDetail(Inbox, () => new Text("The message body"),
            title: () => "Message detail", listTitle: () => "Inbox", onBack: () => { })
            .BuildContainedAlone(Context())).Compact;

        var texts = TextsIn(Render(compact));
        texts.Should().Contain("The message body");
        texts.Should().NotContain("Second message", "the list is not on screen beside it");
    }

    /// <summary>
    /// The back affordance belongs to the COMPACT pane only. Wide, both panes are already visible, so
    /// a control that returns you to something you can see is how an adaptive layout reads as broken.
    /// </summary>
    [Fact]
    public void TheWideShapeHasNoBackAffordance()
    {
        var shape = (AdaptiveNode)new ListDetail(Inbox, () => new Text("Body"), onBack: () => { },
            title: () => "Message detail").BuildContainedAlone(Context());

        static int BackButtons(HtmlNode html) =>
            Walk(html).Count(node => node.Attributes.GetValueOrDefault("aria-label", "") == SdkStrings.Back);

        BackButtons(Render(shape.Compact)).Should().Be(1);
        BackButtons(Render(shape.Expanded!)).Should().Be(0);
    }

    /// <summary>
    /// The compact detail binds Escape to back (#772): the key a desktop closes a layer with, and the
    /// one Android's shell sends its back gesture to. Wide, there is nowhere to go back to, so the
    /// key is left to whatever else wants it; and with the list on screen there is nothing to leave.
    /// </summary>
    [Fact]
    public void OnlyTheCompactDetailBindsEscapeToBack()
    {
        static int EscapeBindings(HtmlNode html) =>
            Walk(html).Count(node => (node.Attributes.GetValueOrDefault("data-eq-shortcut") ?? "")
                .Split(' ').Contains("escape"));

        var chosen = (AdaptiveNode)new ListDetail(Inbox, () => new Text("Body"), onBack: () => { },
            title: () => "Message detail").BuildContainedAlone(Context());
        var nothingChosen = (AdaptiveNode)new ListDetail(Inbox, onBack: () => { })
            .BuildContainedAlone(Context());
        var noWayBack = (AdaptiveNode)new ListDetail(Inbox, () => new Text("Body"))
            .BuildContainedAlone(Context());

        EscapeBindings(Render(chosen.Compact)).Should().Be(1);
        EscapeBindings(Render(chosen.Expanded!)).Should().Be(0, "both panes are on screen");
        EscapeBindings(Render(nothingChosen.Compact)).Should().Be(0, "the list is the first screen");
        EscapeBindings(Render(noWayBack.Compact)).Should().Be(0, "an app that gave no OnBack has no back");
    }

    /// <summary>A wide window with nothing chosen still shows a DESIGNED screen. The alternative —
    /// choosing the first row on the app's behalf — would fire a handler for a choice nobody made.
    /// </summary>
    [Fact]
    public void AWideWindowWithNothingChosen_ShowsTheEmptyState()
    {
        var own = (AdaptiveNode)new ListDetail(Inbox,
            placeholder: new Text("Pick a message")).BuildContainedAlone(Context());
        var none = (AdaptiveNode)new ListDetail(Inbox).BuildContainedAlone(Context());

        TextsIn(Render(own.Expanded!)).Should().Contain("Pick a message");
        TextsIn(Render(none.Expanded!)).Should().Contain(SdkStrings.NothingSelected,
            "an app that supplied no placeholder still gets a screen, from the SDK's own strings");
    }

    /// <summary>The threshold is the app's to move — a 360dp list beside a detail needs room, and a
    /// design that wants the split earlier or later says so.</summary>
    [Fact]
    public void TheThresholdIsTheAppsToMove()
    {
        var shape = (AdaptiveNode)new ListDetail(Inbox, twoPaneFrom: 1024)
            .BuildContainedAlone(Context());

        shape.ExpandedFrom.Should().Be(1024);
        shape.ResolveWidth(900).Should().BeSameAs(shape.Compact);
        shape.ResolveWidth(1100).Should().BeSameAs(shape.Expanded);
    }

    private static ComponentContext Context() => new(Theme);
}
