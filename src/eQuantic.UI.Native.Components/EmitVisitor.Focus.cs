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
        var disabled = s.Input.DisabledCount;
        foreach (var child in s.Node)
            Emit(s with { Node = child, Input = inside });
        // Around a control nobody can use now it holds a control all the same, and Tab goes past it as it goes past the
        // control. A node that may not take the focus makes no stop either. On the web the host gets no tabindex for both.
        if (s.Input.StopCount != stops || s.Input.DisabledCount != disabled || !node.CanRequestFocus) return;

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

    /// <summary>
    /// Where a code surface or a sheet registers: under the node its model holds (#1900), which the app asks for the keyboard
    /// and the model hears. The surface's own stop alone stands under it: a control in a note the surface draws has a focus
    /// that is not the text's. Its handler hears the keyboard come and go through the host, as it hears a key.
    /// </summary>
    private static InputSink UnderSurface(EmitState s, FocusNode node, Action? onChanged)
    {
        var changed = s.Input.SurfaceChanged;
        return s.Input.UnderFocus(new FocusAttachment(node, _ =>
        {
            if (changed is not null) changed(onChanged);
            else onChanged?.Invoke();
        }, false));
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
