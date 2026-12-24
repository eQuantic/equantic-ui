using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A pressable whose content is one control, a Menu around the icon button that opens it, is that one control to a
/// reader, on every target (#2319): one button, named as the control is, that says whether its panel shows. The web
/// wrapped the button in a span that was a button too, two controls nested (axe's <c>nested-interactive</c> on every page
/// of the dashboard), and Photon announced the wrapper, named by the text inside it, which an icon button has none of.
/// </summary>
public class APressableAroundAControlIsThatControlTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static VisualNode Help() => new Menu(
        new IconButton(new Icon(Icons.Info), "Help", IconButtonKind.Standard, SizeVariant.Small),
        [new MenuItem("Documentation"), new MenuItem("Contact support")]);

    private static IReadOnlyList<(string Name, bool? Expanded)> Web(VisualNode tree)
    {
        using var tester = new ComponentTester(Theme);
        tester.Pump(tree);
        return [.. tester.Semantics.Where(stop => stop.Role == SemanticRole.Button).Select(stop => (stop.Name, stop.Expanded))];
    }

    private static IReadOnlyList<(string Name, bool? Expanded)> Photon(VisualNode tree)
    {
        var host = new PhotonHost(tree, Theme, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        return [.. host.Semantics().Where(stop => stop.Role == SemanticRole.Button).Select(stop => (stop.Label, stop.Expanded))];
    }

    [Fact]
    public void AMenusIconButton_IsOneButton_NamedAsTheIconButtonIs_AndSaysItsPanelIsShut()
    {
        Web(Help()).Should().Equal([("Help", false)], "the web reads one control");
        Photon(Help()).Should().Equal([("Help", false)], "Photon reads one control");
    }

    /// <summary>A tree item is no button on the web (a <c>div</c>, #1529), so a pressable around one lends it nothing
    /// there, and Photon lends it nothing either: both read the pressable, one button named as it is named.</summary>
    [Fact]
    public void APressableAroundATreeItem_LendsItNothing_OnEitherTarget()
    {
        VisualNode Tree() => new Pressable(
            new Pressable(new Text("Docs"), () => { }) { Role = PressableRole.TreeItem }, () => { }) { Label = "Open" };

        Web(Tree()).Should().Equal([("Open", (bool?)null)], "the web's pressable is a <button> around the item");
        Photon(Tree()).Should().Equal([("Open", (bool?)null)], "Photon reads the pressable, as the web does");
    }

    /// <summary>Two pressables around one button: the outer one's name stands, and the inner one's only where the outer one
    /// has none, on both targets (#2492). Photon kept the inner one's, the last the walk met.</summary>
    [Fact]
    public void TwoPressablesAroundOneButton_NameItByTheOuterOne_OnEitherTarget()
    {
        VisualNode Tree(string? outer) => new Pressable(
            new Pressable(new IconButton(new Icon(Icons.Info), "Help"), () => { }) { Label = "Inner", Expanded = true },
            () => { }) { Label = outer };

        Web(Tree("Outer")).Should().Equal([("Outer", (bool?)true)], "the web writes the outer one's name over the inner's");
        Photon(Tree("Outer")).Should().Equal([("Outer", (bool?)true)], "and Photon keeps the outer one's");

        Web(Tree(null)).Should().Equal([("Inner", (bool?)true)], "an outer one with no words leaves the inner's");
        Photon(Tree(null)).Should().Equal([("Inner", (bool?)true)], "on Photon as on the web");
    }

    /// <summary>A label with no words names nothing: the button keeps its own name on both targets.</summary>
    [Fact]
    public void AnEmptyLabel_LeavesTheButtonItsOwnName_OnEitherTarget()
    {
        VisualNode Tree() => new Pressable(new IconButton(new Icon(Icons.Info), "Help"), () => { }) { Label = "" };

        Web(Tree()).Should().Equal([("Help", (bool?)null)], "the web keeps the icon button's name");
        Photon(Tree()).Should().Equal([("Help", (bool?)null)], "Photon keeps it as well");
    }

    /// <summary>What the pressable says of being selected is the button's to say too, over the button's own state, and a
    /// pressable that says nothing leaves the button's (#2624).</summary>
    [Theory]
    [InlineData(true, false, true)]
    [InlineData(false, true, false)]
    [InlineData(null, true, true)]
    [InlineData(null, null, null)]
    public void WhetherItIsSelected_IsTheButtonsToSay_OnEitherTarget(bool? around, bool? button, bool? said)
    {
        VisualNode Tree() => new Pressable(
            new Pressable(new Text("Income"), () => { }) { Selected = button }, () => { }) { Selected = around };

        using var tester = new ComponentTester(Theme);
        tester.Pump(Tree());
        tester.Semantics.Should().ContainSingle().Which.Selected.Should().Be(said, "the web writes it on the button");

        var host = new PhotonHost(Tree(), Theme, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        host.Semantics().Should().ContainSingle().Which.Selected.Should().Be(said, "Photon says it as the web does");
    }

    /// <summary>A checkbox and a switch say whether they are checked: a pressable around one that states it is selected
    /// makes neither a button that is on (#2624).</summary>
    [Theory]
    [InlineData(PressableRole.Checkbox)]
    [InlineData(PressableRole.Switch)]
    public void WhetherItIsSelected_IsNotACheckboxesToSay_OnEitherTarget(PressableRole role)
    {
        VisualNode Tree() => new Pressable(
            new Pressable(new Text("Income"), () => { }) { Role = role }, () => { })
            { Selected = true };

        using var tester = new ComponentTester(Theme);
        tester.Pump(Tree());
        tester.Semantics.Should().ContainSingle().Which.Selected.Should().BeNull("its state is whether it is checked");

        var host = new PhotonHost(Tree(), Theme, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        host.Semantics().Should().ContainSingle().Which.Selected.Should().BeNull("Photon says it as the web does");
    }

    /// <summary>Two pressables around one button: the outermost one that says whether it is selected says it for the
    /// button, and one that says nothing leaves what the next one says (#2492, #2624).</summary>
    [Theory]
    [InlineData(true, false, null, true)]
    [InlineData(null, true, false, true)]
    [InlineData(null, false, true, false)]
    [InlineData(null, null, true, true)]
    public void WhetherItIsSelected_IsTheOutermostOnesToSay_OnEitherTarget(bool? outer, bool? inner, bool? button, bool? said)
    {
        VisualNode Tree() => new Pressable(
            new Pressable(
                new Pressable(new Text("Income"), () => { }) { Selected = button }, () => { }) { Selected = inner },
            () => { }) { Selected = outer };

        using var tester = new ComponentTester(Theme);
        tester.Pump(Tree());
        tester.Semantics.Should().ContainSingle().Which.Selected.Should().Be(said, "the web writes the outer one's over the inner one's");

        var host = new PhotonHost(Tree(), Theme, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        host.Semantics().Should().ContainSingle().Which.Selected.Should().Be(said, "Photon says it as the web does");
    }

    /// <summary>A pressable around a link yields to it, a span that says it is a button, and a pressable around THAT
    /// lends itself to it on the web as Photon lends itself to the pressable: one button, named by the outer one.</summary>
    [Fact]
    public void APressableAroundAPressableThatYielded_LendsItselfToIt_OnEitherTarget()
    {
        VisualNode Tree() => new Pressable(
            new Pressable(new Link("/help", new Icon(Icons.Info)), () => { }), () => { }) { Label = "Open" };

        Web(Tree()).Should().Equal([("Open", (bool?)null)], "the web reads the inner pressable, named by the outer one");
        Photon(Tree()).Should().Equal([("Open", (bool?)null)], "Photon reads the same button");

        // The harness reads a button's subtree as its name either way, so the markup says what changed: one span says it
        // is a button, the inner one, where the outer one said so too and stood around it as a second stop.
        using var tester = new ComponentTester(Theme);
        tester.Pump(Tree());
        System.Text.RegularExpressions.Regex.Matches(tester.Html, "role=\"button\"").Should().ContainSingle(
            "the outer pressable lends itself to the inner one and states no role of its own");
        System.Text.RegularExpressions.Regex.Matches(tester.Html, "tabindex=\"0\"").Should().ContainSingle(
            "one stop for one control");
    }

    /// <summary>A pressable that yielded keeps the role it states, a checkbox here, and a pressable around it lends
    /// itself to it on the web as Photon lends itself to the checkbox: one checkbox, named by the outer pressable.</summary>
    [Fact]
    public void APressableAroundAYieldedCheckbox_LendsItselfToIt_OnEitherTarget()
    {
        VisualNode Tree() => new Pressable(
            new Pressable(new Link("/help", new Icon(Icons.Info)), () => { }) { Role = PressableRole.Checkbox },
            () => { }) { Label = "Open" };

        using var tester = new ComponentTester(Theme);
        tester.Pump(Tree());
        tester.Semantics.Where(stop => stop.Role is SemanticRole.Button or SemanticRole.Checkbox)
            .Select(stop => (stop.Role, stop.Name))
            .Should().Equal([(SemanticRole.Checkbox, "Open")], "the web reads the checkbox, named by the outer pressable");

        var host = new PhotonHost(Tree(), Theme, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        host.Semantics().Where(stop => stop.Role is SemanticRole.Button or SemanticRole.Checkbox)
            .Select(stop => (stop.Role, stop.Label))
            .Should().Equal([(SemanticRole.Checkbox, "Open")], "Photon reads the same checkbox");
    }

    /// <summary>A disabled pressable is lent nothing: a span swallows no click, so a control a reader hears as disabled
    /// would still run the press around it. Both targets read the enabled pressable around it, one button.</summary>
    [Fact]
    public void APressableAroundADisabledPressable_LendsItNothing_OnEitherTarget()
    {
        VisualNode Tree() => new Pressable(
            new Pressable(new Link("/help", new Icon(Icons.Info)), () => { }) { Disabled = true },
            () => { }) { Label = "Open" };

        using var tester = new ComponentTester(Theme);
        tester.Pump(Tree());
        tester.Semantics.Where(stop => stop.Role == SemanticRole.Button).Select(stop => (stop.Name, stop.Disabled))
            .Should().Equal([("Open", false)], "the web reads the enabled pressable, which takes the press");

        var host = new PhotonHost(Tree(), Theme, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        host.Semantics().Where(stop => stop.Role == SemanticRole.Button).Select(stop => (stop.Label, stop.Disabled))
            .Should().Equal([("Open", false)], "Photon reads the same button");
    }

    [Fact]
    public void TheWebsTrigger_IsOneElementOfTheTabOrder_ThatCarriesThePopup()
    {
        using var tester = new ComponentTester(Theme);
        tester.Pump(Help());
        var html = tester.Html;

        html.Should().Contain("aria-haspopup=\"menu\"");
        // The button the icon button is carries the popup and the state; the wrapper keeps the press and is no control.
        System.Text.RegularExpressions.Regex.Matches(html, "role=\"button\"").Should().BeEmpty(
            "the wrapper is no button of its own, and the icon button is a <button>");
        System.Text.RegularExpressions.Regex.Matches(html, "<button[^>]*aria-haspopup=\"menu\"").Should().ContainSingle();
        System.Text.RegularExpressions.Regex.Matches(html, "tabindex=\"0\"").Should().BeEmpty(
            "the button is the one stop, as a <button> is without one");
    }
}
