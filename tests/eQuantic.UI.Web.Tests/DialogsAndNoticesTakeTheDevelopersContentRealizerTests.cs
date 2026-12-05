using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The web's half of <c>DialogsAndNoticesTakeTheDevelopersContentTests</c> (#1613): the markup a browser receives for a
/// dialog named by its title's part, a notice whose content is a node of the app's own, an empty state's picture, an
/// avatar's child and a tooltip's message. Each component states the look its text was drawn in on the box around the
/// content, so what the app hands is written inside that box and takes it, as the string did.
/// </summary>
public class DialogsAndNoticesTakeTheDevelopersContentRealizerTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static HtmlNode Lowered(VisualNode node) => WebRealizer.Lower(node, Theme).Render();

    private static IEnumerable<HtmlNode> All(HtmlNode node) => node.Children.SelectMany(All).Prepend(node);

    private static string TextOf(HtmlNode node) => string.Concat(All(node).Where(n => n.Tag == "#text").Select(n => n.TextContent));

    /// <summary>The parent of every node of a tree.</summary>
    private static Dictionary<HtmlNode, HtmlNode> Parents(HtmlNode tree)
    {
        var parents = new Dictionary<HtmlNode, HtmlNode>(ReferenceEqualityComparer.Instance);
        foreach (var node in All(tree))
            foreach (var child in node.Children)
                parents[child] = node;
        return parents;
    }

    /// <summary>The colour the nearest box around the text <paramref name="words"/> states.</summary>
    private static string? ColourOf(HtmlNode tree, string words)
    {
        var parents = Parents(tree);
        var text = All(tree).Single(n => n.Tag == "#text" && n.TextContent == words);
        for (var at = parents.GetValueOrDefault(text); at is not null; at = parents.GetValueOrDefault(at))
            if (at.Attributes.TryGetValue("style", out var style)
                && style!.Split(';').Select(d => d.Trim()).FirstOrDefault(d => d.StartsWith("color:", StringComparison.Ordinal)) is { } found)
                return found["color:".Length..].Trim();
        return null;
    }

    /// <summary>The type role class the element holding the text <paramref name="words"/> is written in.</summary>
    private static string? RoleOf(HtmlNode tree, string words)
    {
        var parents = Parents(tree);
        var text = All(tree).Single(n => n.Tag == "#text" && n.TextContent == words);
        var holder = parents[text];
        return (holder.Attributes.GetValueOrDefault("class") ?? "").Split(' ').FirstOrDefault(c => c.StartsWith("eq-type-", StringComparison.Ordinal));
    }

    private static string? StyleOf(HtmlNode node, string property) =>
        node.Attributes.TryGetValue("style", out var style)
            ? style!.Split(';').Select(d => d.Trim()).FirstOrDefault(d => d.StartsWith(property + ":", StringComparison.Ordinal))
                is { } found ? found[(property.Length + 1)..].Trim() : null
            : null;

    private sealed class Words(string words, TypeRole role = TypeRole.BodyM) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => new Text(words, role);
    }

    [Fact]
    public void ADialogsLayer_IsNamedByItsTitlesId_AndStatesNoLabel()
    {
        // A string title draws as it always did, and the layer moves from an aria-label that was the title's words to
        // an aria-labelledby that names the element holding them.
        var tree = Lowered(new Dialog("Sign out?", "You can sign back in anytime.", [new DialogAction("OK")]));

        var layer = All(tree).Single(node => node.Attributes.ContainsKey("aria-modal"));
        layer.Attributes.ContainsKey("aria-label").Should().BeFalse();
        var named = All(tree).Single(node => node.Attributes.TryGetValue("id", out var id) && id == layer.Attributes["aria-labelledby"]);
        TextOf(named).Should().Be("Sign out?");
        RoleOf(tree, "Sign out?").Should().Be("eq-type-title");
    }

    [Fact]
    public void ADialogsLayer_IsNamedByItsTitle_WhenTheTitleIsAComponent()
    {
        var tree = Lowered(new Dialog(new Words("Delete card?", TypeRole.Title), "Gone.", [new DialogAction("OK")]));

        var layer = All(tree).Single(node => node.Attributes.ContainsKey("aria-modal"));
        var named = All(tree).Single(node => node.Attributes.TryGetValue("id", out var id) && id == layer.Attributes["aria-labelledby"]);
        TextOf(named).Should().Be("Delete card?");
    }

    [Fact]
    public void TheGhostActionStillCarriesTheInitialFocusMarker_AndADestructiveOneMakesTheLayerAnAlert()
    {
        var tree = Lowered(new Dialog("Delete card?", "Gone.", [new DialogAction(new Words("Keep"), null, Variant.Ghost),
            new DialogAction("Delete", null, Variant.Destructive)]));

        var marked = All(tree).Where(node => node.Attributes.ContainsKey("data-eq-initial-focus")).ToArray();
        marked.Should().ContainSingle();
        TextOf(marked[0]).Should().Be("Keep", "the safe action takes the focus, and a component's words name it");
        All(tree).Single(node => node.Attributes.ContainsKey("aria-modal")).Attributes["role"].Should().Be("alertdialog");
    }

    [Fact]
    public void AToastsContentKeepsItsStyledParts_OnTheWeb()
    {
        // "Sent " names no look and takes the toast's (BodyM, inverse); the amount names its role and keeps it, and takes
        // the colour.
        var content = new Row(gap: 0);
        content.Add(new Text("Sent "));
        content.Add(new Text("€120.00", TypeRole.Label));
        var tree = Lowered(new Toast(content));

        RoleOf(tree, "Sent ").Should().Be("eq-type-bodym");
        RoleOf(tree, "€120.00").Should().Be("eq-type-label");
        ColourOf(tree, "Sent ").Should().Be(TokenCss.Value(Theme.TextInverse));
        ColourOf(tree, "€120.00").Should().Be(TokenCss.Value(Theme.TextInverse));
    }

    [Fact]
    public void AToastsAction_IsWrittenInTheLabelRole_AndNamedByItsWords()
    {
        var tree = Lowered(new Toast("Card removed", Variant.Info, new Words("Undo", TypeRole.Label), () => { }));

        var button = All(tree).Single(node => node.Tag == "button");
        button.Attributes.ContainsKey("aria-label").Should().BeFalse("the button is named by the words inside it");
        TextOf(button).Should().Be("Undo");
        ColourOf(tree, "Undo").Should().Be(TokenCss.Value(Theme.TextInverse));
    }

    [Fact]
    public void ABannersContentWithALink_KeepsTheLinksLook_AndTheRestTakesTheBanners()
    {
        var content = new Row(gap: 0);
        content.Add(new Text("See the "));
        content.Add(new Link("/terms", new Text("Terms", TypeRole.Label, Theme.Colors(Variant.Primary).Base)));
        var tree = Lowered(new Banner(Variant.Info, "Notice", content));

        ColourOf(tree, "See the ").Should().Be(TokenCss.Value(Theme.Colors(Variant.Info).OnSubtle));
        RoleOf(tree, "See the ").Should().Be("eq-type-caption");
        ColourOf(tree, "Terms").Should().Be(TokenCss.Value(Theme.Colors(Variant.Primary).Base), "the link's own colour");
        RoleOf(tree, "Terms").Should().Be("eq-type-label", "and its own role");
    }

    private sealed class FakeConsent : IConsent
    {
        public ConsentState State => ConsentState.Unknown;
        public void Grant() { }
        public void Deny() { }
    }

    [Fact]
    public void AConsentCardsContentWithALink_KeepsTheLinksLook_AndTheRestTakesTheCards()
    {
        var content = new Row(gap: 0);
        content.Add(new Text("We use cookies. "));
        content.Add(new Link("/terms", new Text("Terms", TypeRole.Label, Theme.Colors(Variant.Primary).Base)));
        var outer = CapabilityScope.Current;
        CapabilityScope.Current = type => type == typeof(IConsent) ? new FakeConsent() : null;
        HtmlNode tree;
        try { tree = Lowered(new CookieConsent(content: content)); }
        finally { CapabilityScope.Current = outer; }

        ColourOf(tree, "We use cookies. ").Should().Be(TokenCss.Value(Theme.TextSecondary));
        RoleOf(tree, "We use cookies. ").Should().Be("eq-type-bodym");
        ColourOf(tree, "Terms").Should().Be(TokenCss.Value(Theme.Colors(Variant.Primary).Base), "the link's own colour");
        RoleOf(tree, "Terms").Should().Be("eq-type-label", "and its own role");
    }

    [Fact]
    public void AnEmptyStatesIcon_TakesTheWellsSize_ThatNamesNone_AndKeepsOneThatNamesItsOwn()
    {
        static string? WidthOfTheGlyph(HtmlNode tree) =>
            StyleOf(All(tree).Single(node => node.Tag == "svg"), "width");

        WidthOfTheGlyph(Lowered(new EmptyState(new Icon(Icons.Search), "Inbox zero"))).Should().Be("32px");
        WidthOfTheGlyph(Lowered(new EmptyState(new Icon(Icons.Search, IconSize.Sm), "Inbox zero"))).Should().Be("16px");

        // The glyph names no colour of its own: it is drawn in the current colour of the box the well states.
        var tree = Lowered(new EmptyState(new Icon(Icons.Search), "Inbox zero"));
        var svg = All(tree).Single(node => node.Tag == "svg");
        svg.Attributes["fill"].Should().Be("currentColor");
        var parents = Parents(tree);
        var box = parents[svg];
        while (StyleOf(box, "color") is null && parents.ContainsKey(box)) box = parents[box];
        StyleOf(box, "color").Should().Be(TokenCss.Value(Theme.TextMuted), "the well's muted colour on a glyph that names none");
        var own = Lowered(new EmptyState(new Icon(Icons.Search, IconSize.Sm, Theme.Colors(Variant.Success).Base), "Inbox zero"));
        StyleOf(All(own).Single(node => node.Tag == "svg"), "color").Should().Be(TokenCss.Value(Theme.Colors(Variant.Success).Base),
            "and a glyph that names a colour keeps it");
    }

    [Fact]
    public void AnAvatarsChild_IsWrittenWhole_AndNoChildIsThePersonGlyph()
    {
        TextOf(Lowered(new Avatar("ABC", SizeVariant.Large))).Should().Be("ABC");
        var none = Lowered(new Avatar(size: SizeVariant.Large));
        All(none).Count(node => node.Tag == "svg").Should().Be(1, "the person glyph");
        TextOf(none).Should().BeEmpty();
    }

    [Fact]
    public void ATooltipsMessage_ThatIsAComponent_IsWrittenInThePanel()
    {
        var tree = Lowered(new Tooltip(new Text("Save"), new Words("Saves the draft", TypeRole.Label)));

        var panel = All(tree).Single(node => node.Attributes.GetValueOrDefault("role") == "tooltip");
        TextOf(panel).Should().Be("Saves the draft");
        ColourOf(panel, "Saves the draft").Should().Be(TokenCss.Value(Theme.TextInverse), "on the inverse pill");
    }
}
