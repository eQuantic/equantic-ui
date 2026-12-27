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

    /// <summary>A manager's measure for cases that never move by direction: a stop measured here fails the test, since
    /// only a move by direction reads a box (#1898).</summary>
    private static Rect Unmeasured(object position) =>
        throw new InvalidOperationException("only a move by direction measures a stop");

    [Fact]
    public void ANodeAnotherManagerShowedInAFrameOfTheSameNumber_IsShownByThisOneToo()
    {
        var node = new FocusNode();
        var other = new FocusManager(leavesViewAtRoot: false, Unmeasured);
        var mine = new FocusManager(leavesViewAtRoot: false, Unmeasured);
        var there = new object();
        var here = new object();

        // Each manager's first frame: both number it 1.
        other.Attach([new TraversalStop(there, Under(node))]);
        mine.Attach([new TraversalStop(here, Under(node))]);
        var asked = 0;
        mine.RequestAsked += () => asked++;

        node.RequestFocus();

        asked.Should().Be(1, "the node stands in this manager's latest frame, so its ask is this manager's");
        mine.TakeRequest().Should().Be(new FocusMove(here, false, false));
    }

    [Fact]
    public void ANodeAnotherManagerTookSince_IsLeftToIt_WhenThisOneNoLongerShowsIt()
    {
        var node = new FocusNode();
        var mine = new FocusManager(leavesViewAtRoot: false, Unmeasured);
        var other = new FocusManager(leavesViewAtRoot: false, Unmeasured);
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
        other.TakeRequest().Should().Be(new FocusMove(there, false, false));
    }

    [Fact]
    public void AWalkRevealsWhereItLands_AndARequestDoesNot()
    {
        // Flutter's traversal policy brings the stop it lands on into view, and requestFocus scrolls nothing: a composite
        // given the keyboard back after a field inside it closed stays where the person was (#1897).
        var a = new FocusNode();
        var b = new FocusNode();
        var manager = new FocusManager(leavesViewAtRoot: false, Unmeasured);
        object first = "A", second = "B";
        manager.Attach([new TraversalStop(first, Under(a)), new TraversalStop(second, Under(b))]);
        manager.Focused(first);

        manager.Traverse(forward: true).Should().Be(new FocusMove(second, false, true), "Tab reveals the stop it reaches");

        b.RequestFocus();
        manager.TakeRequest().Should().Be(new FocusMove(second, false, false), "a request lands where the stop is");

        a.NextFocus();
        manager.TakeRequest().Should().Be(new FocusMove(second, false, true), "NextFocus walks, as Tab does");
    }

    [Fact]
    public void Walks_IsTheStopsTabLandsOn_AndNoOther()
    {
        var plain = new FocusNode();
        var skipped = new FocusNode { SkipTraversal = true };
        var refused = new FocusNode { CanRequestFocus = false };
        var dialog = new FocusScopeNode();
        var manager = new FocusManager(leavesViewAtRoot: true, Unmeasured);
        object a = "A", s = "S", r = "R", d = "D", elsewhere = "elsewhere";
        manager.Attach([
            new TraversalStop(a, Under(plain)),
            new TraversalStop(s, Under(skipped)),
            new TraversalStop(r, Under(refused)),
        ]);

        manager.Walks(a).Should().BeTrue();
        manager.Walks(s).Should().BeFalse("a stop that skips traversal is never where Tab lands");
        manager.Walks(r).Should().BeFalse("nor one that may not take the focus");
        manager.Walks(elsewhere).Should().BeFalse("nor a place that is no stop of the frame");

        manager.Attach([
            new TraversalStop(a, Under(plain)),
            new TraversalStop(d, [new FocusAttachment(dialog, null, false)]),
        ], [new ModalLayer(dialog, null, true)]);
        manager.Walks(a).Should().BeFalse("behind a modal scope nothing is walked");
        manager.Walks(d).Should().BeTrue();
    }
}
