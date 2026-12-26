using System.Text.RegularExpressions;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A navigation component draws the developer's own content in its own chrome (#1611, the content half of #1549): an
/// app bar's title, leading and actions are nodes, and the title is the screen's one level-1 heading whatever it
/// holds; a destination's icon and selected icon are nodes the bar and the rail tint with the selection. The web's
/// half, on the markup the server writes; the browser's lowering is held to the same trees by
/// <c>navigation-content.spec.ts</c>, and Photon's half is <c>NavigationContentTests</c>.
/// </summary>
public class NavigationContentRealizerTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static readonly ColorToken Brand = new(Color.FromRgb(0x20, 0x77, 0xC3));

    /// <summary>A glyph no curated set has, so the markup says which one was drawn by its path.</summary>
    private static IconGlyph Pack(string name, string path) => new(name, path);

    private static readonly IconGlyph Outline = Pack("pack-outline", "M1 1h3v3H1z");
    private static readonly IconGlyph Filled = Pack("pack-filled", "M2 2h5v5H2z");

    private static ComponentTester Pumped(VisualNode node, float width = 1280f)
    {
        var tester = new ComponentTester(Theme, width: width);
        tester.Pump(node);
        return tester;
    }

    private static IEnumerable<(HtmlNode Node, List<HtmlNode> Above)> Walk(HtmlNode node, List<HtmlNode>? above = null)
    {
        above ??= [];
        yield return (node, above);
        var inside = new List<HtmlNode>(above) { node };
        foreach (var child in node.Children)
            foreach (var found in Walk(child, inside))
                yield return found;
    }

    private static Dictionary<string, string> Declarations(ComponentTester tester) =>
        Regex.Matches(tester.Css, @"\.(eq-[a-z0-9]+)\{([^}]*)\}")
            .GroupBy(m => m.Groups[1].Value).ToDictionary(g => g.Key, g => g.First().Groups[2].Value);

    private static string[] Classes(HtmlNode node) => (node.Attributes.GetValueOrDefault("class") ?? "").Split(' ');

    /// <summary>The colour the element is drawn in: its own class's, or the nearest one above it, as the DOM inherits it.</summary>
    private static string? ColorOf(Dictionary<string, string> rules, HtmlNode node, List<HtmlNode> above)
    {
        foreach (var at in above.AsEnumerable().Reverse().Prepend(node))
            foreach (var name in Classes(at))
                if (rules.TryGetValue(name, out var declaration) && declaration.StartsWith("color:", StringComparison.Ordinal))
                    return declaration["color:".Length..];
        return null;
    }

    private static (HtmlNode Node, List<HtmlNode> Above) Writing(ComponentTester tester, string text) =>
        Walk(tester.Root).First(found => found.Node.Children.Any(child => child.Tag == "#text" && child.TextContent == text));

    /// <summary>A colour as the atomizer writes it: a theme's colour through the theme's variable, whose declaration
    /// at More is its More pair (#2013, #2021), and any other colour as the token writes it.</summary>
    private static string TokenValue(ColorToken token) => ThemeVarMap.For(Theme).Rewrite(TokenCss.Value(token));

    private static IEnumerable<(HtmlNode Node, List<HtmlNode> Above)> Glyphs(ComponentTester tester) =>
        Walk(tester.Root).Where(found => found.Node.Tag == "svg");

    // -- the app bar's title ---------------------------------------------------------------------------------

    [Fact]
    public void AStringTitle_IsExactlyOneH1_NamedByTheTitle()
    {
        using var tester = Pumped(new AppBar("Portfolio", leading: new IconButton(new Icon(Icons.ChevronLeft), "Back")));

        Walk(tester.Root).Count(found => found.Node.Tag == "h1").Should().Be(1);
        Walk(tester.Root).Count(found => found.Node.Attributes.GetValueOrDefault("role") == "heading").Should().Be(0,
            "a text title is the h1 itself, with no role written over it");
        var heading = tester.Semantics.Where(stop => stop.HeadingLevel > 0).Should().ContainSingle().Subject;
        (heading.Name, heading.HeadingLevel).Should().Be(("Portfolio", 1));
        Walk(Walk(tester.Root).Single(found => found.Node.Tag == "h1").Node).Should().NotContain(found => found.Node.Tag == "button",
            "the back button is beside the heading, not inside it");
    }

    [Fact]
    public void ARowTitle_IsOneAriaHeading_NamedByWhatItHolds_AndNoH1()
    {
        using var tester = Pumped(new AppBar(new Row(gap: Space.S1)
            .With(new Text("Acme")).With(new Text("beta", TypeRole.Caption))));

        Walk(tester.Root).Should().NotContain(found => found.Node.Tag == "h1");
        var headings = Walk(tester.Root).Where(found => found.Node.Attributes.GetValueOrDefault("role") == "heading").ToList();
        var host = headings.Should().ContainSingle().Subject.Node;
        host.Tag.Should().Be("div");
        host.Attributes["aria-level"].Should().Be("1");
        var heard = tester.Semantics.Where(stop => stop.HeadingLevel > 0).Should().ContainSingle("exactly one heading, not one per text").Subject;
        (heard.Name, heard.HeadingLevel).Should().Be(("Acme beta", 1));
    }

    [Fact]
    public void AnImageTitle_IsOneH1_NamedByTheImagesLabel()
    {
        using var tester = Pumped(new AppBar(new Image("logo.png", 96, 24, label: "Acme")));

        Walk(tester.Root).Count(found => found.Node.Tag == "h1").Should().Be(1, "an img is phrasing content");
        var heard = tester.Semantics.Where(stop => stop.HeadingLevel > 0).Should().ContainSingle().Subject;
        (heard.Name, heard.HeadingLevel).Should().Be(("Acme", 1));
    }

    [Fact]
    public void ATitleIsDrawnInTheTitleLook_AndInTheBarsInk()
    {
        using var plain = Pumped(new AppBar("Portfolio"));
        var rules = Declarations(plain);
        var (title, above) = Writing(plain, "Portfolio");

        var own = string.Join(";", Classes(title).Where(rules.ContainsKey).Select(name => rules[name]));
        own.Should().Contain("font-size:clamp(10px, calc(1.25 * var(--eq-rem)), 26px)").And.Contain("font-weight:600").And.Contain("line-height:1.3")
            .And.Contain("text-overflow:ellipsis", "one line, cut with an ellipsis");
        Classes(title).Should().Contain("eq-type-title");
        ColorOf(rules, title, above).Should().Be(TokenValue(Theme.TextPrimary));

        using var branded = Pumped(new AppBar("Portfolio", style: new NavigationTheme { TitleColor = Brand }));
        var (tinted, tintedAbove) = Writing(branded, "Portfolio");
        ColorOf(Declarations(branded), tinted, tintedAbove).Should().Be(TokenValue(Brand), "the bar's own title colour");
    }

    /// <summary>The heading host hugs its title and never grows past the line it sits on. A one-line title's text
    /// cannot wrap (<c>white-space: pre</c>), so a host that is only <c>fit-content</c> grows to the whole text: in
    /// Chrome, a long title in a 320px bar measured 409px wide, past the bar and under its action, with no ellipsis,
    /// where main's <c>h1</c> cut it at 252px. Capped at <c>100%</c>, it cuts at 252px again.</summary>
    [Theory]
    [InlineData("text")]
    [InlineData("row")]
    public void ALongTitle_IsCutAtTheBarsEdge_ItsHeadingHostCappedAtTheLine(string kind)
    {
        const string Long = "A very long screen title that cannot fit in the bar";
        VisualNode title = kind == "text" ? new Text(Long) : new Row(gap: Space.S1).With(new Text(Long)).With(new Text("beta", TypeRole.Caption));
        using var tester = Pumped(new AppBar(title, actions: [new IconButton(new Icon(Icons.Search), "Search")]), width: 320);
        var rules = Declarations(tester);

        var host = Walk(tester.Root).Single(found => found.Node.Tag == "h1" || found.Node.Attributes.GetValueOrDefault("role") == "heading").Node;
        var own = Classes(host).Where(rules.ContainsKey).Select(name => rules[name]).ToList();
        own.Should().Contain("width:fit-content", "the host hugs a short title");
        own.Should().Contain("max-width:100%", "and stops at the line, so the title's own ellipsis cuts it");
    }

    // -- the app bar's actions -------------------------------------------------------------------------------

    [Fact]
    public void FourActions_DrawInOrder_OutsideTheHeading_AndATextTakesTheBarsInk()
    {
        using var tester = Pumped(new AppBar("Inbox", actions:
        [
            new IconButton(new Icon(Icons.Search), "Search"), new IconButton(new Icon(Icons.Mail), "Mail"),
            new Text("Help"), new IconButton(new Icon(Icons.Close), "Close"),
        ], style: new NavigationTheme { TitleColor = Brand }));

        var html = tester.Html;
        new[] { "aria-label=\"Search\"", "aria-label=\"Mail\"", ">Help<", "aria-label=\"Close\"" }
            .Select(marker => html.IndexOf(marker, StringComparison.Ordinal)).Should().BeInAscendingOrder().And.NotContain(-1);
        var heading = Walk(tester.Root).Single(found => found.Node.Tag == "h1").Node;
        Walk(heading).Should().NotContain(found => found.Node.Tag == "button", "the actions stay outside the heading");
        heading.Children.Should().NotContain(child => child.Tag == "#text" && child.TextContent == "Help");

        var (help, above) = Writing(tester, "Help");
        ColorOf(Declarations(tester), help, above).Should().Be(TokenValue(Brand), "an action that names no colour takes the bar's ink");
    }

    // -- a destination's icon --------------------------------------------------------------------------------

    [Theory]
    [InlineData("BottomNavigation")]
    [InlineData("NavigationRail")]
    public void ANodeGlyph_IsDrawnInThePill_InTheSelectionsTint_AndOneThatNamesItsColourKeepsIt(string kind)
    {
        NavItem[] items =
        [
            new(new Icon(Outline), "Starred"), new(new Icon(Icons.Heart, color: Brand), "Brand"), new(new Icon(Icons.Mail), "Mail"),
        ];
        VisualNode Bar(int selected) => kind == "BottomNavigation"
            ? new BottomNavigation(items, selected, _ => { })
            : new NavigationRail(items, selected, _ => { });

        var onSubtle = TokenValue(Theme.Colors(Variant.Primary).OnSubtle);
        var muted = TokenValue(Theme.TextMuted);
        foreach (var selected in new[] { 0, 1, 2 })
        {
            using var tester = Pumped(Bar(selected));
            var rules = Declarations(tester);
            var tints = Glyphs(tester).Select(glyph => ColorOf(rules, glyph.Node, glyph.Above)).ToList();

            tints.Should().HaveCount(3);
            tints[0].Should().Be(selected == 0 ? onSubtle : muted, "a pack glyph takes the selection's tint, from the pill");
            tints[1].Should().Be(TokenValue(Brand), "a node that names its own colour keeps it, selected or not");
            tints[2].Should().Be(selected == 2 ? onSubtle : muted);
            tester.Semantics.Where(stop => stop.Role == SemanticRole.Button).Select(stop => stop.Name)
                .Should().Equal(new[] { "Starred", "Brand", "Mail" }, "the destination's name is its label in every case");
            tester.Html.Should().Contain(Outline.Path);
        }
    }

    [Theory]
    [InlineData("BottomNavigation")]
    [InlineData("NavigationRail")]
    public void ASelectedIcon_IsDrawnOnlyWhenSelected_AndTheBadgeStaysOverTheNode(string kind)
    {
        NavItem[] items =
        [
            new(new Icon(Outline), "Starred", new Icon(Filled)) { BadgeCount = 3 }, new(new Icon(Icons.Heart), "Heart"), new(new Icon(Icons.Mail), "Mail"),
        ];
        VisualNode Bar(int selected) => kind == "BottomNavigation"
            ? new BottomNavigation(items, selected)
            : new NavigationRail(items, selected);

        using (var selected = Pumped(Bar(0)))
        {
            selected.Html.Should().Contain(Filled.Path).And.NotContain(Outline.Path);
            selected.Html.Should().Contain(">3<", "the count is the destination's, over whichever node it draws");
            Glyphs(selected).Should().HaveCount(3);
        }
        using (var other = Pumped(Bar(1)))
        {
            other.Html.Should().Contain(Outline.Path).And.NotContain(Filled.Path);
            other.Html.Should().Contain(">3<");
            Glyphs(other).Should().HaveCount(3);
        }
    }

    /// <summary>One list of destinations, written once and built for each arm, is handed to a bar and a rail in the two
    /// arms of an adaptive node, as the tabs template does: the web mounts both arms and a node belongs to ONE tree, so
    /// each arm gets icon nodes of its own, and each arm draws its own selection's tint.</summary>
    private sealed class TwoArms(Func<NavItem[]> items) : StatefulComponent
    {
        public int Bar;
        public int Rail = 2;

        public override VisualNode Build(ComponentContext context) => new AdaptiveNode(
            new BottomNavigation(items(), Bar, index => SetState(() => Bar = index)),
            medium: null,
            expanded: new NavigationRail(items(), Rail, index => SetState(() => Rail = index)));
    }

    [Fact]
    public void OneListForBothArmsOfAnAdaptiveNode_EachArmKeepsItsOwnTint_AfterTheSelectionChangesInOne()
    {
        NavItem[] Items() => [new(new Icon(Outline), "Starred"), new(new Icon(Icons.Heart), "Heart"), new(new Icon(Icons.Mail), "Mail")];
        var shell = new TwoArms(Items);
        using var tester = Pumped(shell);

        var onSubtle = TokenValue(Theme.Colors(Variant.Primary).OnSubtle);
        var muted = TokenValue(Theme.TextMuted);
        // Both arms are in the markup, the one the window selects shown: the bar's glyphs first, then the rail's.
        string?[] Tints()
        {
            var rules = Declarations(tester);
            return Glyphs(tester).Select(glyph => ColorOf(rules, glyph.Node, glyph.Above)).ToArray();
        }
        Tints().Should().Equal(onSubtle, muted, muted, muted, muted, onSubtle);

        // The window is wide, so the rail is the arm a reader can press: change ITS selection.
        tester.Tap(SemanticRole.Button, "Starred");
        tester.Pump();

        Tints().Should().Equal(new[] { onSubtle, muted, muted, onSubtle, muted, muted },
            "the rail follows its own selection and the bar keeps the one it had");
        tester.Semantics.Where(stop => stop.Role == SemanticRole.Button).Select(stop => stop.Name)
            .Should().Equal(new[] { "Starred", "Heart", "Mail" }, "every destination of the arm shown is pressable and named by its label");
    }
}
