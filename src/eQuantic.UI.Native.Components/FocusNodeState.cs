using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The focus node a position keeps for a <see cref="Focus"/> or a <see cref="FocusScope"/> that was given none, and the
/// scope of a modal layer (#1897): Flutter's <c>Focus</c> makes a node in its <c>State</c> when it is handed none, and
/// the node lives as long as the position does, so it outlives every build of the node that stands there and leaves
/// the tree with it. Read through <see cref="Native.Framework.NodeStates"/>, which keeps one kind of state a position.
/// </summary>
internal sealed class FocusNodeState
{
    private FocusNode? _node;
    private FocusScopeNode? _scope;

    /// <summary>The node of <paramref name="focus"/>: the app's, or the one kept here for a <c>Focus</c> given none.</summary>
    public FocusNode NodeFor(Focus focus) => focus.FocusNode ?? (_node ??= new FocusNode());

    /// <summary>The scope of <paramref name="scope"/>: the app's, or the one kept here for a <c>FocusScope</c> given none.</summary>
    public FocusScopeNode ScopeFor(FocusScope scope) => scope.Node ?? (_scope ??= new FocusScopeNode());

    /// <summary>The scope a modal, open layer is at its position: a closed loop, which no app writes and
    /// <see cref="FocusManager"/> keeps Tab inside.</summary>
    public FocusScopeNode Layer => _scope ??= new FocusScopeNode();

    private IReadOnlyList<FocusAttachment>? _alone;

    /// <summary>
    /// The chain a modal, open layer's stops stand under, where the layer was queued under <paramref name="outer"/>: the
    /// layer's scope after those. A layer queued under no node, nearly every layer, is the same one-scope list every
    /// frame, kept here, so it costs the frame nothing; the allocation is pinned byte by byte (<c>PerfHarnessTests</c>).
    /// </summary>
    public IReadOnlyList<FocusAttachment> LayerWithin(IReadOnlyList<FocusAttachment>? outer)
    {
        var scope = new FocusAttachment(Layer, null, false);
        if (outer is not { Count: > 0 }) return _alone ??= new[] { scope };
        var chain = new List<FocusAttachment>(outer.Count + 1);
        chain.AddRange(outer);
        chain.Add(scope);
        return chain;
    }
}
