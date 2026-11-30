using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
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
    public void AFilterChipWithAnAvatar_KeepsItsWidth_WhenItToggles()
    {
        // The check takes the avatar's place, as Flutter's FilterChip draws it, so the chip does not grow when it is
        // picked.
        float WidthOf(bool selected) => OnPhoton(new Chip("Income", ChipKind.Filter, selected, onPressed: () => { },
                avatar: new Icon(Icons.Person)))
            .Single(stop => stop.Label == "Income").Bounds.Width;

        WidthOf(selected: true).Should().Be(WidthOf(selected: false));
    }
}
