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

    /// <summary>Two pressables around one button: every press runs, from the button out, whichever is asked, and a reader
    /// that activates the node it was told about runs the same ones (#2492).</summary>
    [Fact]
    public void TwoPressablesAroundOneButton_RunEveryPress_FromTheButtonOut()
    {
        var pressed = new List<string>();
        VisualNode Tree() => new Pressable(
            new Pressable(new IconButton(new Icon(Icons.Info), "Help", onPressed: () => pressed.Add("button")),
                () => pressed.Add("inner")),
            () => pressed.Add("outer"));
        var host = new PhotonHost(Tree(), Theme, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        var node = Trigger(host);

        host.LastFrame!.FocusStops.Should().ContainSingle();
        host.FocusNext();
        host.FocusedId.Should().Be(node.Id, "the focus lands on the outermost pressable, whose node the reader is told");
        host.KeyDown("Enter").Should().BeTrue();
        pressed.Should().Equal(["button", "inner", "outer"], "a key runs them as a click bubbles");

        pressed.Clear();
        host.Activate(node.Id).Should().BeTrue();
        pressed.Should().Equal(["button", "inner", "outer"], "and so does a reader's activation");

        pressed.Clear();
        host.Tap(node.Bounds.X + node.Bounds.Width / 2, node.Bounds.Y + node.Bounds.Height / 2).Should().BeTrue();
        pressed.Should().Equal(["button", "inner", "outer"], "and a tap, which lands on the button");
    }

    /// <summary>A pointer on what a wrapper shows around its control runs the wrapper's press and the ones around it, by a
    /// tap and by a press and its release alike, and a key runs the control's too, since the control is what it clicks.</summary>
    [Fact]
    public void APointerOnTheWrappersOwnPadding_DoesNotRunTheControlsPress()
    {
        var pressed = new List<string>();
        var control = new Pressable(new Box(new BoxStyle { Width = 60, Height = 60 }), () => pressed.Add("control"));
        var card = new Pressable(new Box(new BoxStyle { Padding = EdgeInsets.All(70) }, control), () => pressed.Add("card"));
        var host = new PhotonHost(new Pressable(card, () => pressed.Add("outer")), Theme, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        var corner = host.LastFrame!.HitRegions.Single(region => region.Node == card).Drawn;

        host.Tap(corner.X + 6, corner.Y + 6).Should().BeTrue();
        pressed.Should().Equal(["card", "outer"], "a tap");

        pressed.Clear();
        host.PressDown(corner.X + 6, corner.Y + 6);
        host.PressUp(corner.X + 6, corner.Y + 6);
        pressed.Should().Equal(["card", "outer"], "a press and its release");

        pressed.Clear();
        host.FocusNext();
        host.KeyDown("Enter").Should().BeTrue();
        pressed.Should().Equal(["control", "card", "outer"], "a key clicks the control");
    }

    /// <summary>A click leaves the keyboard on the pair's one stop, the node the semantics name, so Tab goes on from it.
    /// On the control inside, which is no stop, Tab began at the page's first one again.</summary>
    [Fact]
    public void AClickOnIt_LeavesTheKeyboardOnTheNodeTheSemanticsName_AndTabGoesOnFromIt()
    {
        var pressed = new List<string>();
        var row = new Row(gap: 20);
        row.Add(new Button("Before", onPressed: () => { }));
        row.Add(new Pressable(new IconButton(new Icon(Icons.Info), "Help", onPressed: () => pressed.Add("button")),
            () => pressed.Add("wrapper")));
        row.Add(new Button("After", onPressed: () => { }));
        var host = new PhotonHost(row, Theme, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        var node = Trigger(host);

        host.PressDown(node.Bounds.X + node.Bounds.Width / 2, node.Bounds.Y + node.Bounds.Height / 2);
        host.PressUp(node.Bounds.X + node.Bounds.Width / 2, node.Bounds.Y + node.Bounds.Height / 2);
        host.RenderFrame(new DisplayListBuilder());
        pressed.Should().Equal(["button", "wrapper"]);
        host.FocusedId.Should().Be(node.Id, "the click focused the control a reader was told about");

        host.FocusNext().Should().BeTrue();
        host.FocusedId.Should().Be(host.Semantics().Single(each => each.Label == "After").Id, "Tab goes on to the next control");
    }

    /// <summary>A pressable with no press of its own, around a button that has one, is that button: the keyboard reaches it
    /// and runs the button's press, as on the web, where the button is the stop. It was no stop, and nor was the button.</summary>
    [Fact]
    public void APressableWithNoPressOfItsOwn_IsTheStopOfTheButtonItHolds()
    {
        var pressed = new List<string>();
        var named = new Pressable(new IconButton(new Icon(Icons.Info), "Info", onPressed: () => pressed.Add("button")), null)
        {
            Label = "Help",
        };
        var host = new PhotonHost(named, Theme, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());

        host.LastFrame!.FocusStops.Should().ContainSingle("the button is one control, and the keyboard reaches it");
        host.FocusNext().Should().BeTrue();
        host.FocusedId.Should().Be(Trigger(host).Id);
        host.KeyDown("Enter").Should().BeTrue();
        pressed.Should().Equal(["button"]);

        using var tester = new ComponentTester(Theme);
        tester.Pump(named);
        System.Text.RegularExpressions.Regex.Matches(tester.Html, "<button").Should().ContainSingle();
        tester.Html.Should().NotContain("tabindex=\"0\"", "the button is the stop by itself, and the wrapper is none");
    }

    /// <summary>A control that may not take the keyboard keeps the pair out of the Tab order, whatever the pressables around
    /// it do: the pair is that control. A tap still runs every press.</summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void AroundAControlThatMayNotTakeTheKeyboard_ItIsNoStop(bool wrapperPresses, bool twice)
    {
        var pressed = new List<string>();
        VisualNode Tree()
        {
            var control = new Pressable(new Box(new BoxStyle { Width = 40, Height = 40 }), () => pressed.Add("control"))
            {
                CanRequestFocus = false,
            };
            var around = new Pressable(control, wrapperPresses ? () => pressed.Add("wrapper") : null) { Label = "Help" };
            return twice ? new Pressable(around, () => pressed.Add("outer")) : around;
        }

        var host = new PhotonHost(Tree(), Theme, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());

        host.LastFrame!.FocusStops.Should().BeEmpty("the control asked not to take the keyboard, and the pair is that control");
        var at = host.LastFrame.HitRegions.Single(region => !region.Node.CanRequestFocus).Drawn;
        host.Tap(at.X + at.Width / 2, at.Y + at.Height / 2).Should().BeTrue();
        string[] all = twice ? ["control", "wrapper", "outer"] : wrapperPresses ? ["control", "wrapper"] : ["control"];
        pressed.Should().Equal(all);

        using var tester = new ComponentTester(Theme);
        tester.Pump(Tree());
        tester.Html.Should().Contain("tabindex=\"-1\"", "the web's button is out of the Tab order").And
            .NotContain("tabindex=\"0\"", "and nothing around it is a stop in its place");
    }

    /// <summary>What counts is the innermost control: a pressable between it and the outer one that may not take the
    /// keyboard itself is not the control, so the keyboard reaches the pair when it reaches what that one holds.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AroundAWrapperThatMayNotTakeTheKeyboard_TheInnermostControlDecides(bool controlTakesIt)
    {
        var pressed = new List<string>();
        VisualNode Tree()
        {
            var control = new Pressable(new Box(new BoxStyle { Width = 40, Height = 40 }), () => pressed.Add("control"))
            {
                CanRequestFocus = controlTakesIt,
            };
            var between = new Pressable(control, () => pressed.Add("between")) { CanRequestFocus = false };
            return new Pressable(between, () => pressed.Add("outer")) { Label = "Help" };
        }

        var host = new PhotonHost(Tree(), Theme, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        host.LastFrame!.FocusStops.Should().HaveCount(controlTakesIt ? 1 : 0);
        host.FocusNext().Should().Be(controlTakesIt);

        using var tester = new ComponentTester(Theme);
        tester.Pump(Tree());
        tester.Html.Should().NotContain("tabindex=\"0\"", "no span is a stop in the control's place");
        System.Text.RegularExpressions.Regex.Matches(tester.Html, "<button(?![^>]*tabindex=\"-1\")").Should()
            .HaveCount(controlTakesIt ? 1 : 0, "the web's one stop is the button");
    }

    /// <summary>And a pointer on what the wrapper shows around such a control takes the keyboard from nobody.</summary>
    [Fact]
    public void APointerOnTheWrapperOfAControlThatMayNotTakeTheKeyboard_LeavesTheFocusWhereItIs()
    {
        var pressed = new List<string>();
        var control = new Pressable(new Box(new BoxStyle { Width = 60, Height = 60 }), () => pressed.Add("control"))
        {
            CanRequestFocus = false,
        };
        var card = new Pressable(new Box(new BoxStyle { Padding = EdgeInsets.All(70) }, control), () => pressed.Add("card"));
        var row = new Row(gap: 20);
        row.Add(new Button("Before", onPressed: () => { }));
        row.Add(card);
        var host = new PhotonHost(row, Theme, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        host.FocusNext().Should().BeTrue();
        var before = host.FocusedId;
        var corner = host.LastFrame!.HitRegions.Single(region => region.Node == card).Drawn;

        host.PressDown(corner.X + 6, corner.Y + 6);
        host.PressUp(corner.X + 6, corner.Y + 6);

        pressed.Should().Equal(["card"]);
        host.FocusedId.Should().Be(before);
    }

    /// <summary>A click on a button in two pressables leaves the keyboard on the outermost one's stop, the pair's only
    /// one.</summary>
    [Fact]
    public void AClickOnAButtonInTwoPressables_LeavesTheKeyboardOnTheirOneStop()
    {
        var host = new PhotonHost(
            new Pressable(new Pressable(new IconButton(new Icon(Icons.Info), "Help", onPressed: () => { }), () => { }), () => { }),
            Theme, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        var node = Trigger(host);

        host.PressDown(node.Bounds.X + node.Bounds.Width / 2, node.Bounds.Y + node.Bounds.Height / 2);
        host.PressUp(node.Bounds.X + node.Bounds.Width / 2, node.Bounds.Y + node.Bounds.Height / 2);

        host.FocusedId.Should().Be(host.LastFrame!.FocusStops.Single().Id);
        host.FocusedId.Should().Be(node.Id);
    }

    /// <summary>One pressable object under two wrappers is two controls: a tap on the second runs the second's wrapper,
    /// found by where the control stands and not by the object, which both share.</summary>
    [Fact]
    public void OnePressableObjectUnderTwoWrappers_RunsTheWrapperItWasTappedIn()
    {
        var pressed = new List<string>();
        var shared = new Pressable(new Box(new BoxStyle { Width = 40, Height = 40 }), () => pressed.Add("control"));
        var row = new Row(gap: 20);
        row.Add(new Pressable(shared, () => pressed.Add("first")) { Label = "First" });
        row.Add(new Pressable(shared, () => pressed.Add("second")) { Label = "Second" });
        var host = new PhotonHost(row, Theme, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        var second = host.Semantics().Single(node => node.Label == "Second").Bounds;

        host.Tap(second.X + second.Width / 2, second.Y + second.Height / 2).Should().BeTrue();
        pressed.Should().Equal(["control", "second"]);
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
