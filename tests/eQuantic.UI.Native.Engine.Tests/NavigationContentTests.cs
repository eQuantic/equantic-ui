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

    /// <summary>How many glyphs are drawn in this tint. With no platform icon service a glyph draws as a disc in its
    /// tint at 30% (the placeholder <c>EmitIcon</c> documents): a square filled with a corner radius of half its side,
    /// which a text's bars, drawn in the same 30% of their ink, never are.</summary>
    private static int Glyphs(DisplayList list, ColorToken token)
    {
        var color = token.Resolve(ThemeMode.Light, ContrastLevel.Standard).WithOpacity(0.30f);
        return list.Commands.ToArray().Count(c => c.Kind == DrawCommandKind.FillRRect && c.Paint.Color == color && IsGlyphDisc(c));
    }

    private static bool IsGlyphDisc(DrawCommand command) =>
        command.Shape.Rect.Width > 0 && MathF.Abs(command.Shape.Rect.Width - command.Shape.Rect.Height) < 0.5f
        && MathF.Abs(command.Shape.Radii.TopLeft - command.Shape.Rect.Width / 2) < 0.5f;

    /// <summary>Whether a TEXT is drawn in this ink: with no platform text service a text draws as bars in its ink at
    /// 30%. A glyph's disc in the same 30% is left out, so a glyph that took the ink cannot pass for a text that did not,
    /// and within <paramref name="area"/> only, when one is given, so one text is told from another in the same ink.</summary>
    private static bool Inks(DisplayList list, ColorToken token, Rect? area = null)
    {
        var color = token.Resolve(ThemeMode.Light, ContrastLevel.Standard).WithOpacity(0.30f);
        return list.Commands.ToArray().Any(c => c.Kind == DrawCommandKind.FillRRect && c.Paint.Color == color
            && !IsGlyphDisc(c) && (area is not { } inside || Within(c.Shape.Rect, inside)));
    }

    private static bool Within(Rect drawn, Rect area) =>
        drawn.Left >= area.Left - 0.5f && drawn.Right <= area.Right + 0.5f
        && drawn.Top >= area.Top - 0.5f && drawn.Bottom <= area.Bottom + 0.5f;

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
        Glyphs(frame, Brand).Should().Be(1, "and so is the glyph beside it, which named no colour");
        Layouts(bar, 240).Where(layout => layout.Source is Icon).Should().ContainSingle()
            .Which.Bounds.Width.Should().Be(24, "the bar's icon size");
        var lines = Layouts(bar, 240).Where(layout => layout.Source is Text).Select(layout => layout.Bounds.Height).ToList();
        lines.Should().ContainSingle().Which.Should().Be(26, "one line of the title's 26dp line height, cut rather than wrapped");
    }

    /// <summary>The heading merge sizes to its title (the variant matrix's <c>MergeSemantics</c> line), and a title
    /// longer than the bar is still cut at the bar's edge: the merge takes the bar's maximum, as Flutter's proxy box
    /// takes its parent's, so the text ends before the action, on one line.</summary>
    [Fact]
    public void ALongTitle_IsCutBeforeTheActions_OnOneLine()
    {
        var bar = new AppBar("A very long screen title that cannot fit in the bar",
            actions: [new IconButton(new Icon(Icons.Search), "Search")]);
        var layouts = Layouts(bar, 240);

        var text = layouts.Where(layout => layout.Source is Text).Should().ContainSingle().Subject.Bounds;
        var action = layouts.First(layout => layout.Source is IconButton).Bounds;
        (text.Left + text.Width).Should().BeLessThanOrEqualTo(action.Left, "the title is cut before the action, never under it");
        text.Height.Should().Be(26, "one line, cut rather than wrapped");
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
        Inks(frame, Brand, stops.Single(node => node.Label == "Help").Bounds).Should()
            .BeTrue("an action that names no colour takes the bar's ink, read where the action is drawn and not the title");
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
        Glyphs(first, onSubtle).Should().Be(1, "the selected destination's glyph takes the selection's tint");
        Glyphs(first, Theme.TextMuted).Should().Be(1, "and the other one that names no colour the quiet one");
        Glyphs(first, Brand).Should().Be(1, "a node that names its own colour keeps it");

        var (_, second) = Render(Bar(1));
        Glyphs(second, onSubtle).Should().Be(0, "a node that names its own colour keeps it when it is the selected one");
        Glyphs(second, Brand).Should().Be(1);
        Glyphs(second, Theme.TextMuted).Should().Be(2, "and the two others are quiet now");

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

        string[] Texts(int selected) => Layouts(Bar(selected)).Select(layout => layout.Source).OfType<Text>().Select(text => text.Content).ToArray();
        Texts(0).Should().Contain("3", "the badge stays over the selected icon");
        Texts(1).Should().Contain("3", "and over the outline one");

        var (host, _) = Render(Bar(0));
        var destinations = host.Semantics().Where(node => node.Role == SemanticRole.Destination || node.Label is "Starred" or "Heart" or "Mail").ToList();
        destinations.Select(node => node.Label).Should().Equal("Starred", "Heart", "Mail");
        destinations.Where(node => node.Current).Should().ContainSingle().Which.Label.Should().Be("Starred");
    }

    /// <summary>One list of destinations, written once and built for each arm, is handed to a bar and a rail inside an adaptive
    /// node, as the tabs template does: a node belongs to ONE tree, so each arm gets icon nodes of its own. Photon lays out the
    /// arm the window selects, and each window draws it in its own selection's tint, every destination pressable and named by
    /// its label.</summary>
    [Fact]
    public void OneListForBothArms_EachWindowDrawsItsArmInItsOwnSelectionsTint_AndEveryDestinationIsPressable()
    {
        NavItem[] Items() => [new(new Icon(Outline), "Starred"), new(new Icon(Icons.Heart), "Heart"), new(new Icon(Icons.Mail), "Mail")];
        var chosen = new List<int>();
        VisualNode Shell(int bar, int rail) => new AdaptiveNode(
            new BottomNavigation(Items(), bar, chosen.Add), medium: null, expanded: new NavigationRail(Items(), rail, chosen.Add));
        var onSubtle = Theme.Colors(Variant.Primary).OnSubtle;

        var (phone, phoneFrame) = Render(Shell(bar: 0, rail: 2), width: 400);
        var (wide, wideFrame) = Render(Shell(bar: 0, rail: 2), width: 900);
        foreach (var frame in new[] { phoneFrame, wideFrame })
        {
            Glyphs(frame, onSubtle).Should().Be(1, "the arm the window draws tints its own selection's glyph");
            Glyphs(frame, Theme.TextMuted).Should().Be(2, "and the two others quiet");
        }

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
