using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Buttons, chips and selection controls take the developer's own content (#1607), on both targets: the web's
/// lowering through <see cref="ComponentTester"/>, and Photon's semantics and layout through <see cref="PhotonHost"/>.
/// A control is named by the words of its content, so a child that is a component of the app's own still names it,
/// where a helper reading the words at the control's build would find none. A radio group is named by its heading's
/// part, and a chip with an avatar keeps its width when it toggles.
/// </summary>
public class ControlsTakeTheDevelopersContentTests
{
    /// <summary>An app's own component, whose words exist only once it is built.</summary>
    private sealed class Words(string words) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => new Text(words, TypeRole.BodyM);
    }

    private static IReadOnlyList<SemanticNode> OnPhoton(VisualNode root)
    {
        var host = new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        return host.Semantics();
    }

    private static IReadOnlyList<Announcement> OnTheWeb(VisualNode root)
    {
        using var tester = new ComponentTester(PhotonTheme.Instance);
        tester.Pump(root);
        return tester.Semantics;
    }

    [Fact]
    public void AButtonWhoseChildIsAComponent_IsNamedByItsWords_OnTheWeb()
    {
        OnTheWeb(new Button(new Words("Pay now"), onPressed: () => { }))
            .Where(stop => stop.Role == SemanticRole.Button).Select(stop => stop.Name)
            .Should().Equal("Pay now");
    }

    [Fact]
    public void AButtonWhoseChildIsAComponent_IsNamedByItsWords_OnPhoton()
    {
        OnPhoton(new Button(new Words("Pay now"), onPressed: () => { }))
            .Where(stop => stop.Role == SemanticRole.Button).Select(stop => stop.Label)
            .Should().Equal("Pay now");
    }

    /// <summary>The width Photon lays out for the one <see cref="Icon"/> in a tree.</summary>
    private static float IconWidthIn(VisualNode root)
    {
        static IEnumerable<LayoutNode> Walk(LayoutNode node) => node.Children.SelectMany(Walk).Prepend(node);
        var laid = LayoutEngine.Layout(root, 800, 600, new LayoutContext(PhotonTheme.Instance, ApproximateTextMeasurer.Instance));
        return Walk(laid).Single(node => node.Source is Icon).Bounds.Width;
    }

    [Fact]
    public void AnIconInAButtonsChild_IsDrawnAtTheSizeItsLeadingIconTakes()
    {
        // The button's look states its icon size for whatever the child holds, so an icon in a row of the
        // developer's own is drawn as the leading icon is, and not at an icon's own default.
        var row = new Row(gap: Space.S2);
        row.Add(new Icon(Icons.Plus));
        row.Add(new Text("New"));
        var inChild = IconWidthIn(new Button(row, size: SizeVariant.Small));
        var leading = IconWidthIn(new Button("New", size: SizeVariant.Small, leading: new Icon(Icons.Plus)));
        var alone = IconWidthIn(new Icon(Icons.Plus));

        inChild.Should().Be(leading);
        inChild.Should().NotBe(alone, "an icon outside the button keeps its own default, or the case proves nothing");
    }

    /// <summary>The width the server writes on the one icon of a tree: the atomic class's rule its svg carries.</summary>
    private static string IconWidthOnTheWeb(VisualNode root)
    {
        static IEnumerable<eQuantic.UI.Web.HtmlNode> All(eQuantic.UI.Web.HtmlNode node) =>
            node.Children.SelectMany(All).Prepend(node);
        using var tester = new ComponentTester(PhotonTheme.Instance);
        tester.Pump(root);
        var svg = All(tester.Root).Single(node => node.Tag == "svg");
        var css = tester.Css;
        return (svg.Attributes["class"] ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(name => System.Text.RegularExpressions.Regex.Match(css,
                $@"\.{System.Text.RegularExpressions.Regex.Escape(name)}\{{width:([^;}}]+)"))
            .Single(rule => rule.Success).Groups[1].Value;
    }

    [Fact]
    public void AnIconInAButtonsChild_IsDrawnAtTheSizeItsLeadingIconTakes_OnTheWeb()
    {
        var row = new Row(gap: Space.S2);
        row.Add(new Icon(Icons.Plus));
        row.Add(new Text("New"));
        var inChild = IconWidthOnTheWeb(new Button(row, size: SizeVariant.Small));
        var leading = IconWidthOnTheWeb(new Button("New", size: SizeVariant.Small, leading: new Icon(Icons.Plus)));
        var alone = IconWidthOnTheWeb(new Icon(Icons.Plus));

        inChild.Should().Be(leading);
        inChild.Should().NotBe(alone, "an icon outside the button keeps its own default, or the case proves nothing");
    }

    [Fact]
    public void ACheckboxWhoseTitleIsAComponent_IsNamedByItsWords_OnBothTargets()
    {
        var checkbox = () => new Checkbox(true, onChanged: () => { }, title: new Words("I accept the terms"));
        OnTheWeb(checkbox()).Where(stop => stop.Role == SemanticRole.Checkbox).Select(stop => stop.Name)
            .Should().Equal("I accept the terms");
        OnPhoton(checkbox()).Where(stop => stop.Role == SemanticRole.Checkbox).Select(stop => stop.Label)
            .Should().Equal("I accept the terms");
    }

    [Fact]
    public void ARadioGroupWhoseTitleIsAComponent_IsNamedByIt_OnTheWeb()
    {
        OnTheWeb(new RadioGroup(["Standard", "Express"], 0, onChanged: _ => { }, title: new Words("Shipping")))
            .Where(stop => stop.Role == SemanticRole.RadioGroup).Select(stop => stop.Name)
            .Should().Equal("Shipping");
    }

    [Fact]
    public void ARadioGroupWhoseTitleIsAComponent_IsNamedByIt_OnPhoton()
    {
        OnPhoton(new RadioGroup(["Standard", "Express"], 0, onChanged: _ => { }, title: new Words("Shipping")))
            .Where(stop => stop.Role == SemanticRole.RadioGroup).Select(stop => stop.Label)
            .Should().Equal("Shipping");
    }

    [Fact]
    public void ADisabledRadioGroup_HasNoGroupToName_AndEachRadioKeepsItsOwnName()
    {
        // A disabled group is no Adjustable, so its title's part stands beside radios that are named already:
        // it reaches nothing, as the text the title was, and refuses nothing.
        var group = () => new RadioGroup(["Standard", "Express"], 0, onChanged: _ => { }, title: "Shipping")
        {
            Disabled = true,
        };
        var web = OnTheWeb(group());
        web.Should().NotContain(stop => stop.Role == SemanticRole.RadioGroup);
        web.Where(stop => stop.Role == SemanticRole.Radio).Select(stop => stop.Name).Should().Equal("Standard", "Express");
        var photon = OnPhoton(group());
        photon.Should().NotContain(stop => stop.Role == SemanticRole.RadioGroup);
        photon.Where(stop => stop.Role == SemanticRole.Radio).Select(stop => stop.Label).Should().Equal("Standard", "Express");
    }

    /// <summary>A section of the developer's own: a heading part, and the controls below it, inside a group.</summary>
    private static VisualNode Section(string heading, params VisualNode[] controls)
    {
        var column = new Column(gap: Space.S2);
        column.Add(new LabelPart(new Text(heading, TypeRole.Label)));
        foreach (var control in controls) column.Add(control);
        return new Group(column);
    }

    private static Checkbox Titled(string title) => new(false, onChanged: () => { }, title: title);

    [Fact]
    public void TitledCheckboxesNameThemselves_SoAHeadingBesideThemNamesTheirGroup_OnBothTargets()
    {
        // A titled checkbox is named by its title, so the heading beside two of them is no label either could take:
        // it names the group around them, as it did when the checkbox carried its words in a string.
        var section = () => Section("Notifications", Titled("Email"), Titled("SMS"));
        var web = OnTheWeb(section());
        web.Where(stop => stop.Role == SemanticRole.Checkbox).Select(stop => stop.Name).Should().Equal("Email", "SMS");
        web.Where(stop => stop.Role == SemanticRole.Group).Select(stop => stop.Name).Should().Equal("Notifications");
        var photon = OnPhoton(section());
        photon.Where(stop => stop.Role == SemanticRole.Checkbox).Select(stop => stop.Label).Should().Equal("Email", "SMS");
        photon.Where(stop => stop.Role == SemanticRole.Group).Select(stop => stop.Label).Should().Equal("Notifications");
    }

    [Fact]
    public void ATitledCheckbox_KeepsItsTitlesName_BesideAHeading_OnBothTargets()
    {
        var section = () => Section("Terms", Titled("I agree"));
        OnTheWeb(section()).Where(stop => stop.Role == SemanticRole.Checkbox).Select(stop => stop.Name)
            .Should().Equal("I agree");
        OnPhoton(section()).Where(stop => stop.Role == SemanticRole.Checkbox).Select(stop => stop.Label)
            .Should().Equal("I agree");
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void ARadioGroupThatIsNoGroup_LeavesTheGroupAroundItItsOwnName_OnBothTargets(bool disabled, bool changes)
    {
        // A disabled group, or one nothing changes, is no radio group, so its heading names nothing: it does not leak
        // up to the group around it.
        var section = () => Section("Delivery", new RadioGroup(["Standard", "Express"], 0,
            changes ? _ => { } : null, title: "Shipping") { Disabled = disabled });
        OnTheWeb(section()).Where(stop => stop.Role == SemanticRole.Group).Select(stop => stop.Name)
            .Should().Equal("Delivery");
        OnPhoton(section()).Where(stop => stop.Role == SemanticRole.Group).Select(stop => stop.Label)
            .Should().Equal("Delivery");
    }

    [Fact]
    public void ARadioGroupWithNoOptions_LeavesTheGroupAroundItItsOwnName_OnBothTargets()
    {
        // With no options there is no radio group either, and no control beside the heading to stop it: it would
        // reach the group around it as a second heading.
        var section = () => Section("Delivery", new RadioGroup([], 0, _ => { }, title: "Shipping"));
        OnTheWeb(section()).Where(stop => stop.Role == SemanticRole.Group).Select(stop => stop.Name)
            .Should().Equal("Delivery");
        OnPhoton(section()).Where(stop => stop.Role == SemanticRole.Group).Select(stop => stop.Label)
            .Should().Equal("Delivery");
    }

    [Fact]
    public void AFilterChipWithAnAvatar_KeepsItsWidth_WhenItToggles()
    {
        // The check takes the avatar's place, as Flutter's FilterChip draws it, so the chip does not grow when it is
        // picked.
        float WidthOf(bool selected) => OnPhoton(new Chip("Income", ChipKind.Filter, selected, onPressed: () => { },
                avatar: new Icon(Icons.Person)))
            .Single(stop => stop.Label == "Income").Bounds.Width;

        WidthOf(selected: true).Should().Be(WidthOf(selected: false));

        // And the glyph laid out is the check once it is picked, so a chip that kept its avatar and dropped the check
        // (one glyph of one width either way) does not pass for one that swaps them.
        static IEnumerable<LayoutNode> Walk(LayoutNode node) => node.Children.SelectMany(Walk).Prepend(node);
        string[] GlyphsOf(bool selected) => Walk(LayoutEngine.Layout(new Chip("Income", ChipKind.Filter, selected,
                onPressed: () => { }, avatar: new Icon(Icons.Person)), 800, 600,
                new LayoutContext(PhotonTheme.Instance, ApproximateTextMeasurer.Instance)))
            .Select(node => node.Source).OfType<Icon>().Select(icon => icon.Glyph.Name).ToArray();
        GlyphsOf(selected: false).Should().Equal(((IconGlyph)Icons.Person).Name);
        GlyphsOf(selected: true).Should().Equal(((IconGlyph)Icons.Check).Name);
    }

    [Fact]
    public void AFilterChipWithAnAvatar_HoldsOneGlyph_WhenItToggles_OnTheWeb()
    {
        // The browser lays the chip out, so what keeps its width there is the markup a browser receives: the
        // check replaces the avatar rather than joining it, and it is the check that is drawn once picked.
        string HtmlOf(bool selected)
        {
            using var tester = new ComponentTester(PhotonTheme.Instance);
            tester.Pump(new Chip("Income", ChipKind.Filter, selected, onPressed: () => { }, avatar: new Icon(Icons.Person)));
            return tester.Html;
        }

        var person = ((IconGlyph)Icons.Person).Path;
        var check = ((IconGlyph)Icons.Check).Path;
        var unpicked = HtmlOf(selected: false);
        var picked = HtmlOf(selected: true);
        (unpicked.Split("<svg").Length - 1).Should().Be(1, "the avatar alone");
        unpicked.Should().Contain(person).And.NotContain(check);
        (picked.Split("<svg").Length - 1).Should().Be(1, "the check, in the avatar's place");
        picked.Should().Contain(check).And.NotContain(person);
    }
}
