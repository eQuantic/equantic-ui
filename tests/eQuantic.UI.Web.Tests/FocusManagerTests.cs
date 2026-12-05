using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// What the focus manager must hold that one manager alone cannot show (#1897): every host has its own, the browser's
/// document and each Photon window, and a node an app holds can move from one to another.
/// </summary>
public class FocusManagerTests
{
    private static IReadOnlyList<FocusAttachment> Under(FocusNode node) => [new FocusAttachment(node, null, false)];

    [Fact]
    public void ANodeAnotherManagerShowedInAFrameOfTheSameNumber_IsShownByThisOneToo()
    {
        var node = new FocusNode();
        var other = new FocusManager(leavesViewAtRoot: false);
        var mine = new FocusManager(leavesViewAtRoot: false);
        var there = new object();
        var here = new object();

        // Each manager's first frame: both number it 1.
        other.Attach([new TraversalStop(there, Under(node))]);
        mine.Attach([new TraversalStop(here, Under(node))]);
        var asked = 0;
        mine.RequestAsked += () => asked++;

        node.RequestFocus();

        asked.Should().Be(1, "the node stands in this manager's latest frame, so its ask is this manager's");
        mine.TakeRequest().Should().Be(new FocusMove(here, false));
    }

    [Fact]
    public void ANodeAnotherManagerTookSince_IsLeftToIt_WhenThisOneNoLongerShowsIt()
    {
        var node = new FocusNode();
        var mine = new FocusManager(leavesViewAtRoot: false);
        var other = new FocusManager(leavesViewAtRoot: false);
        var here = new object();
        var there = new object();
        var elsewhere = new object();

        mine.Attach([new TraversalStop(here, Under(node))]);
        other.Attach([new TraversalStop(there, Under(node))]);
        // This manager's next frame shows the node no more: it is the other manager's now, and stays so.
        mine.Attach([new TraversalStop(elsewhere, [])]);
        var asked = 0;
        other.RequestAsked += () => asked++;

        node.RequestFocus();

        asked.Should().Be(1, "the manager that shows the node hears its ask");
        other.TakeRequest().Should().Be(new FocusMove(there, false));
    }
}
