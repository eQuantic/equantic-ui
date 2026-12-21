using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A pressable that lent itself to the control it holds is one Tab stop with that control, on every target (#2494): a
/// Menu around an icon button that has a press of its own. The web's wrapper is a span with no place in the Tab order,
/// and the button's click reaches the wrapper's press as it bubbles. The stop a person lands on is the node the semantics
/// name, so a reader has something to say when the focus arrives.
/// </summary>
public class APressableThatLentItselfIsOneStopTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static VisualNode Help(List<string> pressed) => new Menu(
        new IconButton(new Icon(Icons.Info), "Help", IconButtonKind.Standard, SizeVariant.Small, () => pressed.Add("button")),
        [new MenuItem("Documentation"), new MenuItem("Contact support")]);

    /// <summary>The menu's trigger, the one button named Help, among the buttons an open menu adds.</summary>
    private static SemanticNode Trigger(PhotonHost host) =>
        host.Semantics().Single(node => node.Role == SemanticRole.Button && node.Label == "Help");

    [Fact]
    public void AMenusIconButtonWithItsOwnPress_IsOneStop_FocusedOnTheNodeTheSemanticsName()
    {
        var pressed = new List<string>();
        var host = new PhotonHost(Help(pressed), Theme, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());

        host.LastFrame!.FocusStops.Should().ContainSingle("the wrapper lent itself to the button, and the pair is one control");
        host.FocusNext().Should().BeTrue();
        var button = host.Semantics().Single(node => node.Role == SemanticRole.Button);
        host.FocusedId.Should().Be(button.Id, "the stop the focus lands on is the node a reader is told about");

        // The web: the wrapper is a span with no place in the Tab order, and the button is the one stop.
        using var tester = new ComponentTester(Theme);
        tester.Pump(Help(pressed));
        System.Text.RegularExpressions.Regex.Matches(tester.Html, "<button").Should().ContainSingle("the button is the one control");
        tester.Html.Should().NotContain("tabindex=\"0\"", "the wrapper takes no stop of its own");
    }

    [Fact]
    public void ActivatingIt_RunsTheButtonsPress_AndOpensTheMenu_AsTheWebsBubblingClickDoes()
    {
        var pressed = new List<string>();
        var host = new PhotonHost(Help(pressed), Theme, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        host.FocusNext();

        host.KeyDown("Enter").Should().BeTrue();
        host.RenderFrame(new DisplayListBuilder());
        pressed.Should().Equal(["button"], "the icon button's own press runs, as its click does on the web");
        Trigger(host).Expanded.Should().BeTrue("and the menu opens");
    }

    [Fact]
    public void ATapOnIt_RunsTheButtonsPress_AndOpensTheMenu_AsTheWebsBubblingClickDoes()
    {
        var pressed = new List<string>();
        var host = new PhotonHost(Help(pressed), Theme, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        var button = Trigger(host).Bounds;

        host.Tap(button.X + button.Width / 2, button.Y + button.Height / 2).Should().BeTrue();
        host.RenderFrame(new DisplayListBuilder());
        pressed.Should().Equal(["button"], "the icon button's own press runs");
        Trigger(host).Expanded.Should().BeTrue("and the menu opens");
    }
}
