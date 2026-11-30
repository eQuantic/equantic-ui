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
        var host = new PhotonHost(root, PhotonTheme.Instance, ThemeMode.Light, 800, 600);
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
        var leading = IconWidthIn(new Button("New", size: SizeVariant.Small) { Leading = Icons.Plus });
        var alone = IconWidthIn(new Icon(Icons.Plus));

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

    [Fact]
    public void AFilterChipWithAnAvatar_KeepsItsWidth_WhenItToggles()
    {
        // The check takes the avatar's place, as Flutter's FilterChip draws it, so the chip does not grow when it is
        // picked.
        float WidthOf(bool selected) => OnPhoton(new Chip("Income", ChipKind.Filter, selected, onPressed: () => { },
                avatar: new Icon(Icons.Person)))
            .Single(stop => stop.Label == "Income").Bounds.Width;

        WidthOf(selected: true).Should().Be(WidthOf(selected: false));
    }

    [Fact]
    public void AFilterChipWithAnAvatar_HoldsOneGlyph_WhenItToggles_OnTheWeb()
    {
        // The browser lays the chip out, so what keeps its width there is the markup a browser receives: the
        // check replaces the avatar rather than joining it.
        int GlyphsOf(bool selected)
        {
            using var tester = new ComponentTester(PhotonTheme.Instance);
            tester.Pump(new Chip("Income", ChipKind.Filter, selected, onPressed: () => { }, avatar: new Icon(Icons.Person)));
            return tester.Html.Split("<svg").Length - 1;
        }

        GlyphsOf(selected: false).Should().Be(1, "the avatar alone");
        GlyphsOf(selected: true).Should().Be(1, "the check, in the avatar's place");
    }
}
