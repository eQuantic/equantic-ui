using System.Text.RegularExpressions;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using eQuantic.UI.Web;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A GLYPH SLOT TAKES THE DEVELOPER'S NODE (#2091): a button's leading slot, an icon button's icon and selected icon, a
/// field's leading slot and a revealed action's icon each take a <see cref="VisualNode"/>, and the component states, on
/// the box around it, the size and the colour it gave the glyph the member took. Read on Photon through its draw list
/// and on the web through the markup the server writes.
/// <para>
/// The oracle is the same icon NAMING the look the component gave its glyph: an <see cref="Icon"/> that names no size
/// and no colour must draw exactly as one that names the slot's size and colour, and one that names another look must
/// draw differently, or the case proves nothing. The slot's size comes from the component's own style here, so the
/// value the box must state is the one the test wrote, and it is not an icon's own default, so a box that stated no
/// size would be seen.
/// </para>
/// </summary>
public class GlyphSlotsTakeTheDevelopersNodeTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;
    private static readonly ColorToken Own = new(Color.FromRgb(0xC0, 0x20, 0x20));
    private const float Step = IconSize.Sm;
    private const float Other = IconSize.Lg;

    private static DrawCommand[] Drawn(VisualNode root)
    {
        var host = new PhotonHost(root, Theme, TestSettings.Light, 400, 300);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        return builder.Build().Commands.ToArray();
    }

    /// <summary>The declarations an element's classes and its own style carry, in the order they are written.</summary>
    private static IEnumerable<(string Property, string Value)> Declarations(HtmlNode node, string css) =>
        (node.Attributes.GetValueOrDefault("class") ?? "")
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .SelectMany(name => Regex.Matches(css, $@"\.{Regex.Escape(name)}\{{([^}}]*)\}}").Select(rule => rule.Groups[1].Value))
            .Append(node.Attributes.GetValueOrDefault("style") ?? "")
            .SelectMany(block => block.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Select(declaration => declaration.Split(':', 2))
            .Where(pair => pair.Length == 2)
            .Select(pair => (pair[0].Trim(), pair[1].Trim()));

    /// <summary>The elements from the root down to the first that matches, both included.</summary>
    private static List<HtmlNode>? PathTo(HtmlNode node, Func<HtmlNode, bool> match)
    {
        if (match(node)) return [node];
        foreach (var child in node.Children)
            if (PathTo(child, match) is { } path)
            {
                path.Insert(0, node);
                return path;
            }
        return null;
    }

    /// <summary>The look the server gives the one icon of a tree, as a browser computes it: the svg's own width and
    /// height, and the colour it is drawn in, its own or the nearest one an element around it states, since an svg
    /// paints in the current colour.</summary>
    private static string LookOnTheWeb(VisualNode root)
    {
        using var tester = new ComponentTester(Theme);
        tester.Pump(root);
        var css = tester.Css;
        var path = PathTo(tester.Root, node => node.Tag == "svg")!;
        var own = Declarations(path[^1], css).ToArray();
        var colour = path.AsEnumerable().Reverse()
            .Select(node => Declarations(node, css).LastOrDefault(pair => pair.Property == "color").Value)
            .FirstOrDefault(value => value is not null);
        var width = own.LastOrDefault(pair => pair.Property == "width").Value;
        var height = own.LastOrDefault(pair => pair.Property == "height").Value;
        // A look this reader failed to find would be the same empty string on both sides, and every comparison
        // would pass over it.
        width.Should().NotBeNullOrEmpty("the svg carries the width it is drawn at");
        height.Should().NotBeNullOrEmpty("and its height");
        colour.Should().NotBeNullOrEmpty("and an element states the colour it paints in");
        return $"width:{width};height:{height};color:{colour}";
    }

    private static string HtmlOf(VisualNode root)
    {
        using var tester = new ComponentTester(Theme);
        tester.Pump(root);
        return tester.Html;
    }

    private static IEnumerable<LayoutNode> Walk(LayoutNode node) => node.Children.SelectMany(Walk).Prepend(node);

    private static LayoutNode Laid(VisualNode root) =>
        LayoutEngine.Layout(root, 400, 300, new LayoutContext(Theme, ApproximateTextMeasurer.Instance));

    /// <summary>Each target's reading, the same three trees: the bare icon, the icon naming the slot's look, and the icon
    /// naming another.</summary>
    private static void TheBareIconDrawsAsTheNamedOne(Func<Icon, VisualNode> build, Icon named, Icon other)
    {
        var bare = new Icon(named.Glyph);

        Drawn(build(bare)).Should().Equal(Drawn(build(named)),
            "an icon that names no look is drawn in the size and the colour the box around it states, on Photon");
        Drawn(build(bare)).Should().NotEqual(Drawn(build(other)), "another look draws otherwise, or the case proves nothing");

        LookOnTheWeb(build(bare)).Should().Be(LookOnTheWeb(build(named)),
            "and the server writes the same look on its svg");
        LookOnTheWeb(build(bare)).Should().NotBe(LookOnTheWeb(build(other)), "another look is written otherwise");
    }

    [Fact]
    public void AFieldsLeadingIcon_TakesTheSlotsSizeInTheMutedColour_OnBothTargets()
    {
        var style = new InputTheme { Rest = new FieldParts { Leading = new PartStyle { IconSize = Step } } };
        TheBareIconDrawsAsTheNamedOne(
            icon => new TextInput("ana", _ => { }, title: "Email", leading: icon, style: style),
            new Icon(Icons.Mail, Step, Theme.TextMuted),
            new Icon(Icons.Mail, Other, Own));
    }

    [Fact]
    public void AnIconButtonsIcon_TakesItsStepInItsKindsTint_OnBothTargets()
    {
        var style = new IconButtonTheme { Container = IconButtonStyles.Every(new PartStyle { IconSize = Step, Foreground = Theme.TextPrimary }) };
        TheBareIconDrawsAsTheNamedOne(
            icon => new IconButton(icon, "Close", style: style),
            new Icon(Icons.Close, Step, Theme.TextPrimary),
            new Icon(Icons.Close, Other, Own));
    }

    [Fact]
    public void ARevealedActionsIcon_TakesTheSlotsSizeInTheActionsColour_OnBothTargets()
    {
        var style = new ListTheme { SwipeIconSize = Step };
        TheBareIconDrawsAsTheNamedOne(
            icon => new SwipeableRow(new Text("Marcos"), "Dispute", icon, style: style) { Open = true },
            new Icon(Icons.Warning, Step, Theme.Colors(Variant.Destructive).OnBase),
            new Icon(Icons.Warning, Other, Own));
    }

    [Fact]
    public void AButtonsLeadingIcon_TakesTheLabelsColour_OnBothTargets()
    {
        // The size is the size table's, which ControlsTakeTheDevelopersContentTests holds: here the icon names it from
        // the other side, an icon in the button's child, so only the colour is the leading slot's.
        var row = new Row(gap: Space.S2);
        row.Add(new Icon(Icons.Plus));
        var size = Walk(Laid(new Button(row, size: SizeVariant.Small))).Single(node => node.Source is Icon).Bounds.Width;

        TheBareIconDrawsAsTheNamedOne(
            icon => new Button("New", size: SizeVariant.Small, leading: icon),
            new Icon(Icons.Plus, size, Theme.Colors(Variant.Primary).OnBase),
            new Icon(Icons.Plus, size, Own));
    }

    [Fact]
    public void AnIconThatNamesItsOwnColour_KeepsIt_OnBothTargets()
    {
        // The icon button used to take the node apart for its glyph and draw it in its own tint: a colour the
        // developer named was thrown away.
        var style = new IconButtonTheme { Container = IconButtonStyles.Every(new PartStyle { IconSize = Step, Foreground = Theme.TextPrimary }) };
        var own = () => new IconButton(new Icon(Icons.Close, Step, Own), "Close", style: style);
        var tinted = () => new IconButton(new Icon(Icons.Close, Step, Theme.TextPrimary), "Close", style: style);

        Drawn(own()).Should().NotEqual(Drawn(tinted()), "the icon's own colour is drawn on Photon");
        LookOnTheWeb(own()).Should().NotBe(LookOnTheWeb(tinted()), "and written on the web");
    }

    [Fact]
    public void ASelectedIconButton_DrawsItsSelectedNodeWhole_AndItsIconOtherwise()
    {
        IconButton Built(bool selected) =>
            new(new Icon(Icons.Heart), "Favourite", selectedIcon: new Text("Liked"), selected: selected);

        Walk(Laid(Built(true))).Should().Contain(node => node.Source is Text, "the selected node is drawn whole");
        Walk(Laid(Built(true))).Should().NotContain(node => node.Source is Icon);
        Walk(Laid(Built(false))).Should().Contain(node => node.Source is Icon, "and the icon while it is not selected");
        Walk(Laid(Built(false))).Should().NotContain(node => node.Source is Text);

        HtmlOf(Built(true)).Should().Contain("Liked").And.NotContain("<svg");
        HtmlOf(Built(false)).Should().Contain("<svg").And.NotContain("Liked");
    }

    [Fact]
    public void ALoadingButton_ShowsItsSpinnerInTheLeadingSlot_AndNotTheNode()
    {
        Button Built(bool loading) => new("Save", leading: new Text("Lead"), loading: loading);

        Walk(Laid(Built(true))).Should().Contain(node => node.Source is Spinner);
        Walk(Laid(Built(true))).Select(node => node.Source).OfType<Text>().Select(text => text.PlainContent)
            .Should().NotContain("Lead", "the spinner takes the slot while the button loads");
        Walk(Laid(Built(false))).Select(node => node.Source).OfType<Text>().Select(text => text.PlainContent)
            .Should().Contain("Lead");

        HtmlOf(Built(true)).Should().NotContain("Lead");
        HtmlOf(Built(false)).Should().Contain("Lead");
    }

    /// <summary>Where a word stands, laid out on Photon and written on the web, so that one before another reads the
    /// same way on both targets.</summary>
    private static (float X, int Index) Placed(VisualNode root, string words)
    {
        var laid = Walk(Laid(root)).Single(node => node.Source is Text text && text.PlainContent == words);
        return (laid.Bounds.X, HtmlOf(root).IndexOf(words, StringComparison.Ordinal));
    }

    [Fact]
    public void ACultureSwitcher_HandsItsIconToItsMenuButton_BeforeTheLanguage_OnBothTargets()
    {
        // The icon was the button's Leading through an initializer, and moved into its constructor: a switcher that
        // stopped handing it on would draw its menu with no mark and say nothing.
        CultureSwitcher Built(VisualNode? icon) =>
            new([new CultureOption("en", "English"), new CultureOption("pt-BR", "Português")], icon: icon)
            {
                Shape = CultureSwitcherShape.Menu,
            };

        var mark = Placed(Built(new Text("Globe")), "Globe");
        var language = Placed(Built(new Text("Globe")), "English");
        mark.X.Should().BeLessThan(language.X, "the switcher's icon leads its menu button, on Photon");
        mark.Index.Should().BeGreaterThanOrEqualTo(0).And.BeLessThan(language.Index, "and on the web");

        HtmlOf(Built(null)).Should().NotContain("Globe").And.Contain("English");
    }

    [Fact]
    public void AFormField_HandsItsLeadingNodeToItsField_BeforeTheEntry_OnBothTargets()
    {
        var form = new FormController();
        form.Add("phone");
        var field = new FormInput(form, "phone", "Phone", leading: new Text("+55"));

        var laid = Walk(Laid(field)).ToArray();
        laid.Single(node => node.Source is Text { PlainContent: "+55" }).Bounds.X
            .Should().BeLessThan(laid.Single(node => node.Source is TextEntry).Bounds.X,
                "the form field hands its leading node to the field it builds, which draws it before the entry");

        var html = HtmlOf(field);
        html.IndexOf("+55", StringComparison.Ordinal).Should().BeGreaterThanOrEqualTo(0);
        html.IndexOf("<input", StringComparison.Ordinal).Should().BeGreaterThan(html.IndexOf("+55", StringComparison.Ordinal),
            "and the server writes it before the entry");
    }

    [Fact]
    public void AFieldLedByARow_DrawsTheRowBeforeTheEntry_OnBothTargets()
    {
        var code = new Row(gap: 4);
        code.Add(new Text("+55"));
        var field = new TextInput("21 99999 0000", _ => { }, title: "Phone", leading: code);

        var laid = Walk(Laid(field)).ToArray();
        var lead = laid.Single(node => node.Source is Text { PlainContent: "+55" });
        var entry = laid.Single(node => node.Source is TextEntry);
        lead.Bounds.X.Should().BeLessThan(entry.Bounds.X, "the row is drawn where the leading glyph was, before the entry");

        var html = HtmlOf(field);
        html.IndexOf("+55", StringComparison.Ordinal).Should().BeGreaterThanOrEqualTo(0);
        html.IndexOf("<input", StringComparison.Ordinal).Should().BeGreaterThan(html.IndexOf("+55", StringComparison.Ordinal),
            "and the server writes it before the entry");
    }
}
