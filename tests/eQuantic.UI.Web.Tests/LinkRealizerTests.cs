using eQuantic.UI.Web;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The write-once <see cref="Link"/> on the WEB realizer: a REAL <c>&lt;a href&gt;</c> —
/// SSR-crawlable, intercepted by the SPA router — with UA chrome neutralized by the generated
/// <c>.eq-link</c> (the child owns all visuals, the Pressable contract). The client lowering mirror
/// is pinned in vitest.
/// </summary>
public class LinkRealizerTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    [Fact]
    public void Link_LowersToARealAnchor_ChildInside()
    {
        var node = WebRealizer.Lower(
            new Link("/users/2", new Text("Open", TypeRole.Label), label: "Open user 2"), Theme).Render();

        node.Tag.Should().Be("a");
        node.Attributes["href"].Should().Be("/users/2");
        node.Attributes["class"].Should().Be("eq-link");
        node.Attributes["aria-label"].Should().Be("Open user 2");
        node.Children.Should().NotBeEmpty();
    }

    /// <summary>
    /// A link may ask to KEEP THE READER'S POSITION, and the router reads it off the anchor.
    /// <para>
    /// Arriving at the top is right for a link that takes you somewhere else, and wrong for one that
    /// swaps a panel beside a list you were half-way down: the whole shell survives the navigation,
    /// a couple of hundred nodes are patched, and then everything jumps to the top — which reads,
    /// to the person looking at it, exactly like the page reloaded.
    /// </para>
    /// </summary>
    [Fact]
    public void ALinkCanAskToKeepTheReadersPosition()
    {
        var plain = WebRealizer.Lower(new Link("/docs/b", new Text("B", TypeRole.Label)), Theme).Render();
        var keeps = WebRealizer.Lower(
            new Link("/docs/b", new Text("B", TypeRole.Label), keepsPosition: true), Theme).Render();

        plain.Attributes.Should().NotContainKey("data-eq-keep-position", "a new page starts at its top");
        keeps.Attributes.Should().ContainKey("data-eq-keep-position");
    }

    /// <summary>
    /// An app-internal link INVITES the router to warm it on hover, and an external one does not.
    /// <para>
    /// The router has always had a prefetch seam and nothing ever marked a link for it, so it was
    /// dead code: every navigation paid the module import in full, which is most of what a click
    /// costs. The router asks once per link and swallows failures, so the worst case is work the
    /// click was about to do anyway, done slightly earlier.
    /// </para>
    /// </summary>
    [Fact]
    public void AnAppLinkInvitesPrefetch_AnExternalOneDoesNot()
    {
        var internalLink = WebRealizer.Lower(new Link("/docs/b", new Text("B", TypeRole.Label)), Theme).Render();
        var external = WebRealizer.Lower(
            new Link("https://example.test/x", new Text("X", TypeRole.Label)), Theme).Render();

        internalLink.Attributes.Should().ContainKey("data-prefetch");
        external.Attributes.Should().NotContainKey("data-prefetch",
            "an absolute URL belongs to somebody else's server");
    }

    [Fact]
    public void FillChild_GetsThePassThroughChain()
    {
        var fill = new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill, Background = Theme.Surface });
        var node = WebRealizer.Lower(new Link("/x", fill), Theme).Render();

        node.Attributes["style"].Should().Contain("width: 100%").And.Contain("height: 100%");
    }

    /// <summary>What states a width of its own, 60.</summary>
    private static VisualNode Drawn() => new Box(new BoxStyle { Width = 60, Height = 24 });

    /// <summary>A link around a row, which is as wide as what it holds until something gives it a width.</summary>
    private static Link Around(VisualNode? child = null) => new("/one", child ?? InARow(Drawn()));

    private static Box InABox(VisualNode child) => new(new BoxStyle { Width = 240 }, child);

    private static Column InAColumn(VisualNode child)
    {
        var column = new Column(gap: 0) { Width = SizeValue.Fill };
        column.Add(child);
        return column;
    }

    private static Row InARow(VisualNode child)
    {
        var row = new Row(gap: 0);
        row.Add(child);
        return row;
    }

    private static Grid InAGrid(VisualNode child)
    {
        var grid = new Grid([GridTrack.Flex(), GridTrack.Flex()]);
        grid.Add(child);
        return grid;
    }

    private static Stack InAStack(VisualNode child)
    {
        var stack = new Stack { Width = SizeValue.Fixed(240) };
        stack.Add(child);
        return stack;
    }

    private static TableViewport InATable(VisualNode child)
    {
        var viewport = new TableViewport(new UniformTableSpans(4, 28), new UniformTableSpans(4, 96), new TableScroll());
        viewport.Add(new TableViewCell(1, 1, child));
        return viewport;
    }

    private sealed class Built(VisualNode node) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => node;
    }

    /// <summary>The declarations of the one link in a tree.</summary>
    private static string[] StyleOfTheLink(VisualNode tree)
    {
        static IEnumerable<HtmlNode> Walk(HtmlNode node) => node.Children.SelectMany(Walk).Prepend(node);

        var link = Walk(WebRealizer.Lower(tree, Theme).Render()).Should().ContainSingle(node => node.Tag == "a").Which;
        return link.Attributes.GetValueOrDefault("style", "")!.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    }

    /// <summary>Where nothing gives a link a width: what holds it lays it out as a block does, or it states its own.</summary>
    public static TheoryData<string, VisualNode> Hugging => new()
    {
        { "in a box", InABox(Around()) },
        { "in a box in a column", InAColumn(new Box(new BoxStyle(), Around())) },
        { "in a box, around a line of text", InABox(Around(new Text("Terms", TypeRole.BodyM) { MaxLines = 1 })) },
        { "in a box, through a wrapper", InABox(new Hoverable(Around(), _ => { })) },
        { "in a box, through a component", InABox(new Built(Around())) },
        { "in a box, through an adaptive node", InABox(new AdaptiveNode(Around())) },
        { "in a stack", InAStack(Around()) },
        { "in a scroller", new ScrollView(Around()) },
        { "in the panel of an anchor in a column", InAColumn(new Anchored(new Text("Open"), Around(), open: true)) },
        { "around what states its width, in a column", InAColumn(Around(Drawn())) },
        { "around a control, in a column", InAColumn(Around(new Pressable(Drawn(), () => { }, "Press"))) },
    };

    /// <summary>The browser's twin of this is <c>link.spec.ts</c>, the same cases by the same names, and
    /// <c>a-links-width.spec.ts</c> measures them where a browser lays them out.</summary>
    [Theory]
    [MemberData(nameof(Hugging))]
    public void ALink_IsAsWideAsWhatItHolds_AndNoWiderThanItsRoom(string where, VisualNode tree) =>
        StyleOfTheLink(tree).Should().Contain("width: fit-content", where).And.Contain("max-width: 100%", where);

    /// <summary>Where what holds a link gives it a width, a declaration of its own would keep it from it.</summary>
    public static TheoryData<string, VisualNode> Given => new()
    {
        { "in a column", InAColumn(Around()) },
        { "in a row", InARow(Around()) },
        { "in a grid", InAGrid(Around()) },
        { "in a share", InARow(new Flexible(Around())) },
        { "in a table's cell", InATable(Around()) },
        { "in a scroller its content fills", new ScrollView(Around()) { FillViewport = true } },
        { "in a column, through a wrapper", InAColumn(new Hoverable(Around(), _ => { })) },
        { "in a column, through a safe area", InAColumn(new SafeArea(Around())) },
        { "in a column, through a component", InAColumn(new Built(Around())) },
        { "in a column, through an adaptive node", InAColumn(new AdaptiveNode(Around())) },
        { "in a column, through a theme", InAColumn(new Theme(Theme, Around())) },
        { "in a column, through an anchor", InAColumn(new Anchored(Around(), new Text("The tip"))) },
        { "in a grid, through a component", InAGrid(new Built(Around())) },
        { "in a column, around text", InAColumn(Around(new Text("Terms", TypeRole.BodyM))) },
    };

    [Theory]
    [MemberData(nameof(Given))]
    public void ALink_LeavesItsWidthToWhatGivesItOne(string where, VisualNode tree) =>
        StyleOfTheLink(tree).Should().NotContain(declaration => declaration.StartsWith("width:", StringComparison.Ordinal), where);

    /// <summary>What fills a link fills it wherever the link stands, up to its own greatest width, and a component says so
    /// only once it has built: a link that read the component as it is written would draw it as narrow as its words.</summary>
    [Fact]
    public void ALinkAroundWhatFills_IsAsWideAsItsRoom_ThroughAComponentToo()
    {
        var card = new Box(new BoxStyle { Width = SizeValue.Fill, MaxWidth = 180 }, new Text("Card", TypeRole.BodyM));
        foreach (var child in (VisualNode[])[card, new Built(card)])
            foreach (var tree in (VisualNode[])[InABox(Around(child)), InAColumn(Around(child))])
                StyleOfTheLink(tree).Should().Contain("width: 100%").And.Contain("max-width: 180px");

        // The page holds every arm and shows one, which the link cannot know.
        StyleOfTheLink(InABox(Around(new AdaptiveNode(Drawn(), card)))).Should().Contain("width: 100%");
    }

    /// <summary>A greatest width of what it holds is a link's too, and never past its room.</summary>
    [Fact]
    public void ALinkAroundWhatIsCapped_IsNoWiderThanTheCapNorItsRoom() =>
        StyleOfTheLink(InABox(Around(new Box(new BoxStyle { MaxWidth = 180 }, new Text("Card", TypeRole.BodyM)))))
            .Should().Contain("width: fit-content").And.Contain("max-width: min(180px, 100%)");

    [Fact]
    public void Stylesheet_NeutralizesTheAnchorChrome()
    {
        ThemeStylesheet.Generate(Theme).Should()
            .Contain(".eq-link { display: block; text-decoration: none; color: inherit; }");
    }
}
