using eQuantic.UI.Components;
using eQuantic.UI.Web;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// WHERE YOU ARE, stated rather than painted.
/// <para>
/// A navigation announced its three destinations identically — "Activity, button", "Search,
/// button", "Profile, button" — because the active one was a pill and a tint, which is nothing at
/// all to a screen reader. It is the one piece of state a navigation exists to carry, and the three
/// spellings the vocabulary already had could not say it: a destination is not PRESSED (it does not
/// toggle), not CHECKED (nothing is being chosen), and not SELECTED (a tab switches a panel; a
/// destination changes where you are).
/// </para>
/// </summary>
public class DestinationSemanticsTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static IEnumerable<HtmlNode> Walk(HtmlNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var descendant in Walk(child))
                yield return descendant;
    }

    private static IReadOnlyList<HtmlNode> Destinations(VisualNode node) =>
        Walk(WebRealizer.Lower(node, Theme).Render())
            .Where(candidate => candidate.Attributes.ContainsKey("aria-label"))
            .ToList();

    private static NavItem[] Items() =>
    [
        new(new Icon(Icons.Notifications), "Activity"),
        new(new Icon(Icons.Search), "Search"),
        new(new Icon(Icons.Person), "Profile"),
    ];

    /// <summary>What a screen reader announces for the three destinations, in reading order, read
    /// through eQuantic.UI.Testing, the package an app's own tests read it through.</summary>
    private static IReadOnlyList<Announcement> Announced(VisualNode node)
    {
        using var tester = new ComponentTester(Theme);
        tester.Pump(node);
        return tester.Semantics.Where(stop => Items().Any(item => item.Label == stop.Name)).ToList();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void OnlyTheCurrentDestinationCarriesTheAttribute(int selected)
    {
        var bar = new BottomNavigation(Items(), selected);
        Announced(bar).Select(stop => stop.Current).Should().Equal(Enumerable.Range(0, 3).Select(index => index == selected),
            "a reader hears where the user is on the one destination that is it");

        var destinations = Destinations(bar);
        destinations.Should().HaveCount(3);
        for (var index = 0; index < destinations.Count; index++)
        {
            if (index == selected)
                destinations[index].Attributes["aria-current"].Should().Be("page");
            else
                destinations[index].Attributes.Should().NotContainKey("aria-current",
                    "aria-current=\"false\" is legal and pure noise — every destination announcing "
                    + "\"not current\" is worse than silence");
        }
    }

    /// <summary>The rail is the bar's twin in this too — a wider window must not be a quieter one.</summary>
    [Fact]
    public void TheRailSaysExactlyWhatTheBarSays()
    {
        // Everything a reader hears of the destinations, compared whole: one attribute pair at one
        // index could agree while the rest differed.
        Announced(new NavigationRail(Items(), 1)).Should().Equal(Announced(new BottomNavigation(Items(), 1)));
    }

    /// <summary>A destination keeps its Tab stop, unlike a tab or a radio: a navigation is a list of
    /// links, not a composite with one entry point, and a keyboard user expects to walk it.</summary>
    [Fact]
    public void ADestinationStaysInTheTabOrder()
    {
        var destination = Destinations(new BottomNavigation(Items(), 0))[0];

        destination.Attributes.GetValueOrDefault("tabindex", "0").Should().NotBe("-1");
        destination.Attributes.Should().NotContainKey("aria-pressed",
            "a destination does not toggle, and aria-pressed would say it does");
        destination.Attributes.Should().NotContainKey("aria-selected");
    }

    /// <summary>
    /// The rail's destinations sit where the app says. It takes the vocabulary's own MainAlign and
    /// forwards it into the laying-out column — the case that needed a component's enum property to
    /// reach the twin as a union, which is why the knob waited for that work and not for a design.
    /// </summary>
    [Theory]
    [InlineData(MainAlign.Start, "flex-start")]
    [InlineData(MainAlign.Center, "safe center")]
    [InlineData(MainAlign.End, "safe flex-end")]
    public void TheRailsDestinationsSitWhereTheAppSays(MainAlign alignment, string css)
    {
        var html = WebRealizer.Lower(new NavigationRail(Items(), 0) { Alignment = alignment },
            Theme).Render();

        // The alignment rides the column that owns the rail's full height — the only one with slack.
        Walk(html).Select(node => node.Attributes.GetValueOrDefault("style", ""))
            .Should().Contain(style => style.Contains($"justify-content: {css}")
                && style.Contains("flex-direction: column"));
    }

    /// <summary>A sidebar of LINKS is the web's own navigation idiom, and the case
    /// <c>aria-current="page"</c> was invented for. Same claim, third shape.</summary>
    [Fact]
    public void ALinkToTheCurrentPageSaysSo()
    {
        static HtmlNode Anchor(bool current) =>
            Walk(WebRealizer.Lower(
                    new Link("/payments", new Text("Payments")) { Current = current }, Theme).Render())
                .Single(node => node.Tag == "a");

        Anchor(true).Attributes["aria-current"].Should().Be("page");
        Anchor(false).Attributes.Should().NotContainKey("aria-current",
            "the other nine links in a sidebar have nothing to announce");
    }

    /// <summary>A10: a labelled glyph announces as an IMAGE. An aria-label with no role gives the node
    /// a NAME the accessibility tree cannot place — and the native bridges have reported
    /// SemanticRole.Image for a labelled glyph since the a11y pass, so the web was also disagreeing
    /// with its own twin.</summary>
    [Fact]
    public void ALabelledGlyphAnnouncesAsAnImage()
    {
        var labelled = Walk(WebRealizer.Lower(
                new Icon(Icons.Heart, IconSize.Md, label: "Favourite"), Theme).Render())
            .Single(node => node.Tag == "svg");
        var decorative = Walk(WebRealizer.Lower(
                new Icon(Icons.Heart, IconSize.Md), Theme).Render())
            .Single(node => node.Tag == "svg");

        labelled.Attributes["role"].Should().Be("img");
        labelled.Attributes["aria-label"].Should().Be("Favourite");
        // Decoration says nothing and takes no role: an img with no name is a worse answer than
        // being hidden, because a reader stops on it and has nothing to read.
        decorative.Attributes.Should().NotContainKey("role");
        decorative.Attributes["aria-hidden"].Should().Be("true");
    }

    /// <summary>A drawer's nav row is the same fact in a different shape — and an ORDINARY list row
    /// must stay silent about it, or every list in the app grows a claim it never made.</summary>
    [Fact]
    public void AListRowIsADestinationOnlyWhenItSaysSo()
    {
        // A row states no label of its own since #1615, its words naming it, so it is found as the button it lowers to.
        static IReadOnlyList<HtmlNode> Rows(VisualNode node) =>
            Walk(WebRealizer.Lower(node, Theme).Render()).Where(candidate => candidate.Tag == "button").ToList();
        var current = Rows(new ListItem("Activity", onPressed: () => { }) { Selected = true });
        var plain = Rows(new ListItem("Activity", onPressed: () => { }));

        current.Should().ContainSingle().Which.Attributes["aria-current"].Should().Be("page");
        plain.Should().ContainSingle().Which.Attributes.Should().NotContainKey("aria-current");
    }

    /// <summary>A link that opens beside the page (#941) is a new tab cut from this one, written by the
    /// server exactly as the browser's lowering writes it (<c>destination-semantics.spec.ts</c>), so the
    /// first hydration rewrites nothing; the router leaves a <c>_blank</c> anchor to the browser.</summary>
    [Fact]
    public void ALinkThatOpensBeside_IsANewTabCutFromThePage()
    {
        var beside = WebRealizer.Lower(Components.UI.Link("/terms", new Text("Terms of use", TypeRole.Label), opensBeside: true), Theme).Render();
        var inPlace = WebRealizer.Lower(new Link("/terms", new Text("Terms of use", TypeRole.Label)), Theme).Render();

        beside.Tag.Should().Be("a");
        beside.Attributes.Should().Contain("target", "_blank").And.Contain("rel", "noopener noreferrer");
        inPlace.Attributes.Should().NotContainKey("target").And.NotContainKey("rel");
    }
}
