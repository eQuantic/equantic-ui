using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The focus nodes (#1897): the walk keeps the chain of <see cref="Focus"/> and <see cref="FocusScope"/> nodes a stop
/// stands under, which the host hands the <see cref="FocusManager"/> beside the stop, so one traversal reads Photon's
/// paint order and the web's document order alike.
/// </summary>
internal sealed partial class EmitVisitor
{
    /// <summary>
    /// A <see cref="Focus"/> draws nothing; the stops under it stand under its node. A <c>Focus</c> given no node
    /// has one kept at its position, and its knobs are written onto the node at every build when given. Around
    /// no control it makes its child a stop of its own (Flutter's custom focusable), so Tab reaches a panel of text
    /// and a <see cref="Shortcut"/> scoped to the focus has somewhere to be answered from.
    /// </summary>
    private void EmitFocus(Focus focus, EmitState s)
    {
        var at = PositionOf(s.Node);
        var node = NodeStates.For<FocusNodeState>(at)?.NodeFor(focus) ?? focus.FocusNode ?? new FocusNode();
        if (focus.CanRequestFocus is { } canRequest) node.CanRequestFocus = canRequest;
        if (focus.SkipTraversal is { } skips) node.SkipTraversal = skips;

        var inside = s.Input.UnderFocus(new FocusAttachment(node, focus.OnFocusChange, focus.Autofocus));
        var stops = s.Input.StopCount;
        foreach (var child in s.Node)
            Emit(s with { Node = child, Input = inside });
        if (s.Input.StopCount != stops) return;

        // The stop is the child's position when the node has one, so a shortcut wrapping the child, or the child
        // itself, is the subtree the keyboard is in. Registered through the sink, which refuses it where a
        // composite suppresses every stop under it.
        var child0 = s.Node.Children.Count == 1 ? PositionOf(s.Node.Children[0]) : at;
        inside.Add(new FocusStop(child0.Id, child0, null, null, s.Node.Bounds));
        if (s.Input.StopCount == stops) return;

        // The first box under the focused position draws its ring; one with no box in it leaves the ring pending,
        // which would go to whatever box the tree emits next.
        if (s.Press.FocusedId == child0.Id && s.Press.PendingFocusRing)
        {
            s.Press.PendingFocusRing = false;
            FocusRing(s, s.Node.Bounds, default);
        }
    }

    /// <summary>A <see cref="FocusScope"/> draws nothing and is no stop: the stops under it stand under its scope,
    /// and Tab walks inside it.</summary>
    private void EmitFocusScope(FocusScope scope, EmitState s)
    {
        var at = PositionOf(s.Node);
        var node = NodeStates.For<FocusNodeState>(at)?.ScopeFor(scope) ?? scope.Node ?? new FocusScopeNode();
        if (scope.TraversalEdgeBehavior is { } edge) node.TraversalEdgeBehavior = edge;
        if (scope.DirectionalTraversalEdgeBehavior is { } directional) node.DirectionalTraversalEdgeBehavior = directional;

        var inside = s.Input.UnderFocus(new FocusAttachment(node, scope.OnFocusChange, scope.Autofocus));
        foreach (var child in s.Node)
            Emit(s with { Node = child, Input = inside });
    }
}
