using eQuantic.UI.Components;
using eQuantic.UI.Web;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Switch = eQuantic.UI.Components.Switch;
using Variant = eQuantic.UI.Primitives.Variant;

namespace eQuantic.UI.Web.Tests;

/// <summary>Wave-2 write-once components — spec metrics (A13/B2/B5/B11/B12/B13/B16/B17) as CI pins.</summary>
public class Wave2ComponentTests
{
    private static readonly PhotonTheme Theme = PhotonTheme.Instance;

    private static HtmlNode Render(VisualNode node) => WebRealizer.Lower(node, Theme).Render();

    [Fact]
    public void IconButton_SizesAndSelectedIconSwap()
    {
        var node = Render(new IconButton(new Icon(Icons.Heart), "Favorite", IconButtonKind.Filled, SizeVariant.Large, () => { }));
        node.Tag.Should().Be("button");
        node.Attributes["aria-label"].Should().Be("Favorite");
        node.Children[0].Attributes["style"].Should().Contain("width: 48px");

        var selected = Render(new IconButton(new Icon(Icons.Heart), "Favorite", onPressed: () => { },
            selectedIcon: new Icon(Icons.HeartFilled))
        {
            Selected = true,
        });
        // The glyph's path wherever the button draws it: the icon is a node now, in a box that states its look (#2091).
        Walk(selected).Single(element => element.Tag == "path").Attributes["d"]
            .Should().Be(IconRegistry.Path(Icons.HeartFilled), "selected swaps outline → filled glyph");
    }

    [Fact]
    public void Checkbox_CheckedFill_AndErrorBorder()
    {
        var isChecked = Render(new Checkbox(true, () => { }, "Agree"));
        isChecked.Tag.Should().Be("button", "the whole row is the target");
        var box = isChecked.Children[0].Children[0].Children[0]; // button → the title's look → row → box
        box.Attributes["style"].Should().Contain("width: 22px");
        box.Attributes["style"].Should().Contain($"background-color: {TokenCss.Value(Theme.Colors(Variant.Primary).Base)}");

        var error = Render(new Checkbox(false, () => { }) { Error = true });
        error.Children[0].Children[0].Attributes["style"]
            .Should().Contain($"border: 2px solid {TokenCss.Value(Theme.Colors(Variant.Destructive).Base)}");
    }

    [Fact]
    public void Switch_TrackAndThumbPosition()
    {
        var on = Render(new Switch(true, () => { }));
        var stack = on.Children[0];
        stack.Children[0].Children[0].Attributes["style"].Should().Contain("width: 52px");
        stack.Children[1].Attributes["style"].Should().Contain("inset-inline-end: 3px", "on anchors the thumb at the end");

        Render(new Switch(false, () => { })).Children[0].Children[1]
            .Attributes["style"].Should().Contain("inset-inline-start: 3px");
    }

    [Fact]
    public void Button_HoverIsTheDerivedMidpoint_BehindThePointerGate()
    {
        // §10 / A12 Desktop & pointer: filled = Base→Pressed midpoint · quiet = SurfaceSubtle ·
        // Link = underline only (fenced) · inert buttons hover nothing.
        var sink = new StyleSink();
        WebRealizer.Lower(new Button("Continue"), Theme, TypeScale.None, sink).Render();
        // Through its variable, like every theme colour, so it steps up with the fill at More (#340).
        var midpoint = TokenCss.ValueAt(Theme.Colors(Variant.Primary).Hover, ContrastLevel.Standard);
        // The surface sits inside the button, so its hover is the control's (#614), and the whole
        // family stays behind the pointer gate: hover never fires on touch.
        sink.Css.Should().MatchRegex(
            $@"@media \(hover: hover\)\{{:where\(\.eq-pressable:hover\) \.(eq-[0-9a-z]+)\.\1[^{{}}]*\{{background-color:[^{{}}]*{System.Text.RegularExpressions.Regex.Escape(midpoint)}[^{{}}]*\}}\}}");

        var outline = new StyleSink();
        WebRealizer.Lower(new Button("Continue", Variant.Outline), Theme, TypeScale.None, outline).Render();
        outline.Css.Should().MatchRegex(@":where\(\.eq-pressable:hover\) [^{}]*\{background-color:var\(--eq-color-surface-subtle");

        var link = new StyleSink();
        WebRealizer.Lower(new Button("Learn more", Variant.Link), Theme, TypeScale.None, link).Render();
        link.Css.Should().NotContain(":hover");

        var disabled = new StyleSink();
        WebRealizer.Lower(new Button("Continue") { Disabled = true }, Theme, TypeScale.None, disabled).Render();
        disabled.Css.Should().NotContain(":hover");
    }

    [Fact]
    public void RadioGroup_SelectedRingAndDot()
    {
        // The group now wraps in an Adjustable (role=radiogroup, ONE Tab stop) — the selected
        // row is the radio stating aria-checked=true, wherever the wrapper puts it.
        var node = Render(new RadioGroup(["Weekly", "Monthly"], selected: 1, _ => { }));
        HtmlNode? selectedRadio = null;
        void Find(HtmlNode n)
        {
            if (n.Attributes.GetValueOrDefault("aria-checked") == "true") selectedRadio = n;
            foreach (var child in n.Children) Find(child);
        }
        Find(node);
        var circle = selectedRadio!.Children[0].Children[0];
        circle.Attributes["style"].Should().Contain($"border: 2px solid {TokenCss.Value(Theme.Colors(Variant.Primary).Base)}");
        circle.Children[0].Children[0].Attributes["style"].Should().Contain("width: 10px");
    }

    [Fact]
    public void ListItem_MinHeights_And_ListOwnsDividers()
    {
        var list = Render(new List(
        [
            new ListItem("Wi-Fi", "Photon-5G"),
            new ListItem("About"),
        ]));
        list.Children.Should().HaveCount(3, "two items + one leading-inset divider");
        list.Children[0].Attributes["style"].Should().Contain("min-height: 68px", "2-line item");
        list.Children[2].Attributes["style"].Should().Contain("min-height: 52px", "1-line item");
    }

    [Fact]
    public void Tabs_ActiveIndicatorAndWeights()
    {
        // The strip wraps in an Adjustable (role=tablist, ONE Tab stop); the row sits inside it.
        var host = Render(new Tabs(["A", "B"], selected: 0, _ => { }));
        host.Attributes["role"].Should().Be("tablist");
        var node = host.Children[0];
        node.Attributes["style"].Should().Contain("height: 48px");
        var activeCell = node.Children[0];
        activeCell.Attributes["style"].Should().Contain("flex: 1 1 0%", "fixed mode = equal width");
    }

    [Fact]
    public void EmptyState_WellTitleAndAction()
    {
        var node = Render(new EmptyState(new Icon(Icons.Search), "No results", "Try a broader term.",
            action: new Button("Clear filters")));
        var well = node.Children[0];
        well.Attributes["style"].Should().Contain("width: 64px");
        well.Attributes["style"].Should().Contain($"background-color: {TokenCss.Value(Theme.SurfaceSubtle)}");
    }

    [Fact]
    public void Skeleton_ShapesFollowTheSpec()
    {
        Render(new Skeleton(SkeletonShape.Line, 120)).Attributes["style"].Should().Contain("height: 12px");
        Render(new Skeleton(SkeletonShape.Circle, 40)).Attributes["style"].Should().Contain("border-radius: 999px");
        Render(new Skeleton(SkeletonShape.Block, 96, 64)).Attributes["style"].Should().Contain("border-radius: 10px");
    }

    [Fact]
    public void AppBar_TitleActionsAndLimits()
    {
        var node = Render(new AppBar("Portfolio",
            actions: [new IconButton(new Icon(Icons.Search), "Search"), new IconButton(new Icon(Icons.Mail), "Mail")]));
        node.Attributes["style"].Should().Contain("height: 56px");
        node.Attributes["style"].Should().Contain("padding: 0 4px 0 4px");

        // Spec B3 says three, then an overflow menu, as Material's guidance does: it is guidance, and a
        // fourth action draws, in the order given, as Flutter's AppBar takes a List<Widget> of any length.
        var four = Render(new AppBar("X",
            actions:
            [
                new IconButton(new Icon(Icons.Search), "1"), new IconButton(new Icon(Icons.Mail), "2"),
                new IconButton(new Icon(Icons.Close), "3"), new IconButton(new Icon(Icons.Info), "4"),
            ]));
        Walk(four).Where(child => child.Tag == "button").Select(button => button.Attributes["aria-label"])
            .Should().Equal("1", "2", "3", "4");
    }

    [Fact]
    public void BottomNavigation_ActivePill_AndDestinationLimits()
    {
        var node = Render(new BottomNavigation(
        [
            new NavItem(new Icon(Icons.Person), "Home"),
            new NavItem(new Icon(Icons.Mail), "Cards") { BadgeCount = 2 },
            new NavItem(new Icon(Icons.Search), "Search"),
        ], selected: 0, _ => { }));

        node.Attributes["style"].Should().Contain("height: 56px");
        node.Attributes["style"].Should().Contain($"background-color: {TokenCss.Value(Theme.Surface)}");
        var activeColumn = node.Children[0].Children[0].Children[0];
        activeColumn.Tag.Should().Be("button", "the whole column is the target");

        var tooFew = () => Render(new BottomNavigation([new NavItem(new Icon(Icons.Person), "A"), new NavItem(new Icon(Icons.Mail), "B")], 0));
        tooFew.Should().Throw<ArgumentException>("2 destinations → Tabs per spec B4");
    }

    /// <summary>
    /// The rail is the bar stood on its side, and the web has to agree with Photon about that: 80dp
    /// of leading edge, the same destination list, the same pill. The header slot sits ABOVE the
    /// destinations rather than among them, which is what keeps a FAB from counting as one.
    /// </summary>
    [Fact]
    public void NavigationRail_IsTheBarOnItsSide_AndTakesTwoMoreDestinations()
    {
        NavItem[] four =
        [
            new(new Icon(Icons.Person), "Home"),
            new(new Icon(Icons.Mail), "Cards") { BadgeCount = 2 },
            new(new Icon(Icons.Search), "Transfer"),
            new(new Icon(Icons.Menu), "Profile"),
        ];

        var node = Render(new NavigationRail(four, selected: 0, _ => { }));
        node.Attributes["style"].Should().Contain("width: 80px");
        node.Attributes["style"].Should().Contain($"background-color: {TokenCss.Value(Theme.Surface)}");

        var destinations = Walk(node).Where(child => child.Tag == "button").ToList();
        destinations.Should().HaveCount(4, "the whole item is the target, exactly as in the bar");
        destinations.Select(button => button.Attributes["aria-label"])
            .Should().Equal("Home", "Cards", "Transfer", "Profile");

        // A header is not a destination: it rides above them and never joins the count.
        var withHeader = Render(new NavigationRail(four, selected: 0, _ => { },
            leading: new IconButton(new Icon(Icons.Plus), "Compose")));
        Walk(withHeader).Count(child => child.Tag == "button").Should().Be(5);

        var tooFew = () => Render(new NavigationRail([new NavItem(new Icon(Icons.Person), "A"), new NavItem(new Icon(Icons.Mail), "B")], 0));
        tooFew.Should().Throw<ArgumentException>("2 destinations → Tabs per spec B4");
    }

    private static IEnumerable<HtmlNode> Walk(HtmlNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var descendant in Walk(child))
                yield return descendant;
    }

    [Fact]
    public void ClosedFences_AvatarImage_And_BannerDismiss()
    {
        var avatar = Render(new Avatar("AB", SizeVariant.Large, name: "Ana", imageSource: "/ana.jpg"));
        avatar.Tag.Should().Be("img");
        avatar.Attributes["style"].Should().Contain("border-radius: 999px");

        var dismissed = false;
        var banner = Render(new Banner(Variant.Info, "Maintenance", onDismiss: () => dismissed = true));
        // region → surface → content row → the dismiss button. The region is B18's announcement
        // wrapper; everything the banner paints is still inside it.
        var dismiss = banner.Children[0].Children[0].Children[2];
        dismiss.Tag.Should().Be("button");
        dismiss.Attributes["aria-label"].Should().Be("Dismiss");
        ((Action)dismiss.Events["click"])();
        dismissed.Should().BeTrue("the dismiss button's click reaches the banner's OnDismiss");
    }
}
