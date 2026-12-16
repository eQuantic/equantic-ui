using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Every knob of an anchored panel, an overlay, a popover, a tooltip, a banner and a drawer is a constructor parameter
/// the factory mirrors (#2140, #2141). The factory hands them on by position, so a factory that passed two of the same
/// type in each other's place would compile: each knob here gets a value no other one has, and each is read back from
/// the node, with the defaults an initializer used to start from when none is given.
/// </summary>
public class PanelsAndOverlaysTakeEveryKnobTests
{
    private static VisualNode Node(string words) => new Text(words);

    [Fact]
    public void AnAnchoredPanel_TakesItsTwelveKnobs_EachFromItsOwnArgument()
    {
        Action dismiss = () => { };
        var scrim = new BoxStyle { Width = 1 };
        var motion = new TransitionSpec(StyleChannels.Opacity, 120);

        var anchored = Components.UI.Anchored(Node("anchor"), Node("panel"), placement: AnchorPlacement.TopEnd,
            at: new Point(3, 5), gap: 9, open: true, onDismiss: dismiss, matchAnchorWidth: true, openOnHover: false,
            panelRole: AnchorPanelRole.Menu, activeIndex: 3, describesAnchor: true, scrimStyle: scrim, motion: motion);

        anchored.Placement.Should().Be(AnchorPlacement.TopEnd);
        anchored.At.Should().Be(new Point(3, 5));
        anchored.Gap.Should().Be(9);
        anchored.Open.Should().BeTrue();
        anchored.OnDismiss.Should().BeSameAs(dismiss);
        anchored.MatchAnchorWidth.Should().BeTrue();
        anchored.OpenOnHover.Should().BeFalse();
        anchored.PanelRole.Should().Be(AnchorPanelRole.Menu);
        anchored.ActiveIndex.Should().Be(3);
        anchored.DescribesAnchor.Should().BeTrue();
        anchored.ScrimStyle.Should().Be(scrim);
        anchored.Motion.Should().Be(motion);

        // And the other booleans, so a swap between any two of them is seen.
        var hover = Components.UI.Anchored(Node("anchor"), Node("panel"), openOnHover: true);
        hover.OpenOnHover.Should().BeTrue();
        hover.MatchAnchorWidth.Should().BeFalse();
        hover.Open.Should().BeFalse();
        hover.DescribesAnchor.Should().BeFalse();
    }

    [Fact]
    public void AnAnchoredPanel_LeftAtItsDefaults_IsTheOneAnInitializerStartedFrom()
    {
        var anchored = Components.UI.Anchored(Node("anchor"), Node("panel"));

        anchored.Placement.Should().Be(AnchorPlacement.BottomStart);
        anchored.At.Should().BeNull();
        anchored.Gap.Should().Be(Anchored.DefaultGap);
        anchored.Open.Should().BeFalse();
        anchored.OnDismiss.Should().BeNull();
        anchored.PanelRole.Should().Be(AnchorPanelRole.None);
        anchored.ActiveIndex.Should().Be(-1);
        anchored.ScrimStyle.Should().BeNull();
        anchored.Motion.Should().BeNull();
    }

    [Fact]
    public void AnOverlay_TakesItsFiveKnobs_AndIsAModalOpenLayerByDefault()
    {
        var motion = new TransitionSpec(StyleChannels.Opacity, 200);
        var layer = Components.UI.Overlay(Node("sheet"), modal: false, label: "Filters", alert: true, open: false,
            motion: motion);

        layer.Modal.Should().BeFalse();
        layer.Label.Should().Be("Filters");
        layer.Alert.Should().BeTrue();
        layer.Open.Should().BeFalse();
        layer.Motion.Should().Be(motion);

        var plain = Components.UI.Overlay(Node("sheet"));
        plain.Modal.Should().BeTrue();
        plain.Label.Should().BeNull();
        plain.Alert.Should().BeFalse();
        plain.Open.Should().BeTrue();
        plain.Motion.Should().BeNull();
    }

    [Fact]
    public void APopoverATooltipABannerAndADrawer_TakeTheirKnobs_AndKeepTheirDefaults()
    {
        Components.UI.Popover(Node("trigger"), Node("content"), true, placement: AnchorPlacement.TopCenter)
            .Placement.Should().Be(AnchorPlacement.TopCenter);
        Components.UI.Popover(Node("trigger"), Node("content"), true).Placement.Should().Be(AnchorPlacement.BottomStart);
        Components.UI.Tooltip(Node("child"), Node("message"), placement: AnchorPlacement.BottomCenter)
            .Placement.Should().Be(AnchorPlacement.BottomCenter);
        Components.UI.Tooltip(Node("child"), Node("message")).Placement.Should().Be(AnchorPlacement.TopCenter);

        var retry = new Button("Retry");
        var later = new Button("Later");
        Action hide = () => { };
        var banner = Components.UI.Banner(Variant.Warning, "Offline", primaryAction: retry, secondaryAction: later,
            onDismiss: hide);
        banner.PrimaryAction.Should().BeSameAs(retry);
        banner.SecondaryAction.Should().BeSameAs(later);
        banner.OnDismiss.Should().BeSameAs(hide);

        var drawer = Components.UI.Drawer(Node("content"), true, edge: DrawerEdge.End, width: 280);
        drawer.Edge.Should().Be(DrawerEdge.End);
        drawer.Width.Should().Be(280);
        var start = Components.UI.Drawer(Node("content"), true);
        start.Edge.Should().Be(DrawerEdge.Start);
        start.Width.Should().Be(320);
    }
}
