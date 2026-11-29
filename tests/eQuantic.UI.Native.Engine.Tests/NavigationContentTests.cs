using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A navigation component draws the developer's own content in its own chrome (#1611, the content half of #1549):
/// an app bar's title, leading and actions are nodes, and the title is the screen's one level-1 heading whatever it
/// holds; a destination's icon and selected icon are nodes the bar and the rail tint with the selection, at the
/// slot's icon size. Photon's half; the web's is <c>NavigationContentRealizerTests</c>.
/// </summary>
public class NavigationContentTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static readonly ColorToken Brand = new(Color.FromRgb(0x20, 0x77, 0xC3));

    private static readonly IconGlyph Outline = new("pack-outline", "M1 1h3v3H1z");
    private static readonly IconGlyph Filled = new("pack-filled", "M2 2h5v5H2z");

    private static (PhotonHost Host, DisplayList Frame) Render(VisualNode root, float width = 400, float height = 600)
    {
        var host = new PhotonHost(root, Theme, ThemeMode.Light, width, height);
        host.RenderFrame(new DisplayListBuilder());
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, 16);
        return (host, builder.Build());
    }

    /// <summary>How many commands are drawn in exactly this colour: a glyph in its tint, or a fill.</summary>
    private static int Count(DisplayList list, ColorToken token)
    {
        var color = token.Resolve(ThemeMode.Light, ContrastLevel.Standard);
        return list.Commands.ToArray().Count(c => c.Paint.Color == color);
    }

    /// <summary>With no platform text service a text draws as bars in its ink at 30%.</summary>
    private static bool Inks(DisplayList list, ColorToken token)
    {
        var color = token.Resolve(ThemeMode.Light, ContrastLevel.Standard).WithOpacity(0.30f);
        return list.Commands.ToArray().Any(c => c.Kind == DrawCommandKind.FillRRect && c.Paint.Color == color);
    }

    private static List<LayoutNode> Layouts(VisualNode root, float width = 400, float height = 600)
    {
        var result = PhotonRealizer.Realize(root, width, height, Theme, ThemeMode.Light, ContrastLevel.Standard, new DisplayListBuilder());
        var found = new List<LayoutNode>();
        Collect(result.Root);
        return found;

        void Collect(LayoutNode layout)
        {
            found.Add(layout);
            foreach (var child in layout.Children) Collect(child);
        }
    }

    private static List<Icon> IconsIn(VisualNode root, float width = 400) =>
        Layouts(root, width).Select(layout => layout.Source).OfType<Icon>().ToList();

    private static List<SemanticNode> Headings(PhotonHost host) => host.Semantics().Where(node => node.HeadingLevel > 0).ToList();

    // -- the app bar's title ---------------------------------------------------------------------------------

    [Fact]
    public void AStringTitle_IsOneLevelOneHeading_NamedByTheTitle()
    {
        var (host, _) = Render(new AppBar("Portfolio", leading: new IconButton(new Icon(Icons.ChevronLeft), "Back")));

        var heading = Headings(host).Should().ContainSingle().Subject;
        (heading.Role, heading.Label, heading.HeadingLevel).Should().Be((SemanticRole.StaticText, "Portfolio", 1));
        host.Semantics().Should().Contain(node => node.Role == SemanticRole.Button && node.Label == "Back");
    }

    [Fact]
    public void ARowTitle_IsOneHeading_NamedByWhatItHolds()
    {
        var title = new Row(gap: Space.S1);
        title.Add(new Text("Acme"));
        title.Add(new Text("beta", TypeRole.Caption));
        var (host, _) = Render(new AppBar(title));

        var heading = Headings(host).Should().ContainSingle("exactly one heading, not one per text").Subject;
        (heading.Label, heading.HeadingLevel).Should().Be(("Acme beta", 1));
    }

    [Fact]
    public void AnImageTitle_IsOneHeading_NamedByTheImagesLabel()
    {
        var (host, _) = Render(new AppBar(new Image("logo.png", 96, 24, label: "Acme")));

        var heading = Headings(host).Should().ContainSingle().Subject;
        (heading.Label, heading.HeadingLevel).Should().Be(("Acme", 1));
    }

    [Fact]
    public void ATitleIsDrawnInTheBarsInk_OnOneLine_AndAGlyphBesideItTakesTheInkAndTheBarsIconSize()
    {
        var title = new Row(gap: Space.S2);
        title.Add(new Icon(Icons.Mail));
        title.Add(new Text("A title long enough that it would take a second line in a bar this narrow, if it were let"));
        var bar = new AppBar(title, style: new NavigationTheme { TitleColor = Brand });
        var (_, frame) = Render(bar, width: 240);

        Inks(frame, Brand).Should().BeTrue("the title's text is drawn in the bar's title colour");
        Count(frame, Brand).Should().BeGreaterThan(0, "and so is the glyph beside it, which named no colour");
        Layouts(bar, 240).Where(layout => layout.Source is Icon).Should().ContainSingle()
            .Which.Bounds.Width.Should().Be(24, "the bar's icon size");
        var lines = Layouts(bar, 240).Where(layout => layout.Source is Text).Select(layout => layout.Bounds.Height).ToList();
        lines.Should().ContainSingle().Which.Should().Be(26, "one line of the title's 26dp line height, cut rather than wrapped");
    }

    [Fact]
    public void FourActions_DrawInOrder_OutsideTheHeading_AndATextTakesTheBarsInk()
    {
        var (host, frame) = Render(new AppBar("Inbox", actions:
        [
            new IconButton(new Icon(Icons.Search), "Search"), new IconButton(new Icon(Icons.Mail), "Mail"),
            new Text("Help"), new IconButton(new Icon(Icons.Close), "Close"),
        ], style: new NavigationTheme { TitleColor = Brand }));

        var stops = host.Semantics().Where(node => node.Label is "Search" or "Mail" or "Help" or "Close").ToList();
        stops.Select(node => node.Label).Should().Equal("Search", "Mail", "Help", "Close");
        stops.Select(node => node.Bounds.Left).Should().BeInAscendingOrder("each action is laid out after the one before it");
        Headings(host).Should().ContainSingle().Which.Label.Should().Be("Inbox", "the actions are no part of the heading");
        Inks(frame, Brand).Should().BeTrue("an action that names no colour takes the bar's ink");
    }

    // -- a destination's icon --------------------------------------------------------------------------------

    [Theory]
    [InlineData("BottomNavigation", IconSize.Md)]
    [InlineData("NavigationRail", IconSize.Dense)]
    public void ANodeGlyph_IsDrawnInThePill_InTheSelectionsTint_AtTheSlotsSize(string kind, float size)
    {
        NavItem[] items =
        [
            new(new Icon(Outline), "Starred"), new(new Icon(Icons.Heart, color: Brand), "Brand"), new(new Icon(Icons.Mail), "Mail"),
        ];
        VisualNode Bar(int selected, NavigationTheme? style = null) => kind == "BottomNavigation"
            ? new BottomNavigation(items, selected, _ => { }, style)
            : new NavigationRail(items, selected, _ => { }, style);
        var onSubtle = Theme.Colors(Variant.Primary).OnSubtle;

        var (_, first) = Render(Bar(0));
        Count(first, onSubtle).Should().BeGreaterThan(0, "the selected destination's glyph takes the selection's tint");
        Count(first, Theme.TextMuted).Should().BeGreaterThan(0, "and the others' the quiet one");
        Count(first, Brand).Should().BeGreaterThan(0);

        var (_, second) = Render(Bar(1));
        Count(second, onSubtle).Should().Be(0, "a node that names its own colour keeps it when it is the selected one");
        Count(second, Brand).Should().Be(Count(first, Brand));
        Count(second, Theme.TextMuted).Should().BeGreaterThan(Count(first, Theme.TextMuted), "and two glyphs are quiet now");

        Layouts(Bar(0)).Where(layout => layout.Source is Icon).Select(layout => layout.Bounds.Width)
            .Should().OnlyContain(side => side == size, "the slot's icon size");
        var large = kind == "BottomNavigation" ? new NavigationTheme { BarIconSize = IconSize.Lg } : new NavigationTheme { RailIconSize = IconSize.Lg };
        Layouts(Bar(0, large)).Where(layout => layout.Source is Icon).Select(layout => layout.Bounds.Width)
            .Should().OnlyContain(side => side == IconSize.Lg, "and a theme's, over it");
    }

    [Theory]
    [InlineData("BottomNavigation")]
    [InlineData("NavigationRail")]
    public void ASelectedIcon_IsDrawnOnlyWhenSelected_TheBadgeStays_AndTheDestinationsAreNamedByTheirLabels(string kind)
    {
        NavItem[] items =
        [
            new(new Icon(Outline), "Starred", new Icon(Filled)) { BadgeCount = 3 }, new(new Icon(Icons.Heart), "Heart"), new(new Icon(Icons.Mail), "Mail"),
        ];
        VisualNode Bar(int selected) => kind == "BottomNavigation" ? new BottomNavigation(items, selected) : new NavigationRail(items, selected);

        string[] Drawn(int selected) => IconsIn(Bar(selected)).Select(icon => icon.Glyph.Name).ToArray();
        Drawn(0).Should().Contain("pack-filled").And.NotContain("pack-outline");
        Drawn(1).Should().Contain("pack-outline").And.NotContain("pack-filled");

        var (host, _) = Render(Bar(0));
        var destinations = host.Semantics().Where(node => node.Role == SemanticRole.Destination || node.Label is "Starred" or "Heart" or "Mail").ToList();
        destinations.Select(node => node.Label).Should().Equal("Starred", "Heart", "Mail");
        destinations.Where(node => node.Current).Should().ContainSingle().Which.Label.Should().Be("Starred");
    }

    /// <summary>The destinations' icon nodes are values: one static list is handed to a bar and a rail, as the tabs template does
    /// inside an adaptive node. Photon lays out the arm the window selects, and each window draws it in its own selection's tint,
    /// every destination pressable and named by its label.</summary>
    [Fact]
    public void OneListInBothArms_EachWindowDrawsItsArmInItsOwnSelectionsTint_AndEveryDestinationIsPressable()
    {
        NavItem[] items = [new(new Icon(Outline), "Starred"), new(new Icon(Icons.Heart), "Heart"), new(new Icon(Icons.Mail), "Mail")];
        var chosen = new List<int>();
        VisualNode Shell(int bar, int rail) => new AdaptiveNode(
            new BottomNavigation(items, bar, chosen.Add), medium: null, expanded: new NavigationRail(items, rail, chosen.Add));
        var onSubtle = Theme.Colors(Variant.Primary).OnSubtle;

        var (phone, phoneFrame) = Render(Shell(bar: 0, rail: 2), width: 400);
        var (wide, wideFrame) = Render(Shell(bar: 0, rail: 2), width: 900);
        Count(phoneFrame, onSubtle).Should().BeGreaterThan(0);
        Count(wideFrame, onSubtle).Should().BeGreaterThan(0);

        foreach (var host in new[] { phone, wide })
        {
            var stops = host.Semantics().Where(node => node.Label is "Starred" or "Heart" or "Mail").ToList();
            stops.Select(node => node.Label).Should().Equal("Starred", "Heart", "Mail");
            host.Activate(stops[1].Id).Should().BeTrue("every destination is pressable");
        }
        chosen.Should().Equal(1, 1);
        phone.Semantics().Where(node => node.Current).Should().ContainSingle().Which.Label.Should().Be("Starred");
        wide.Semantics().Where(node => node.Current).Should().ContainSingle().Which.Label.Should().Be("Mail",
            "the rail's selection is its own, though the list is the bar's");
    }
}
