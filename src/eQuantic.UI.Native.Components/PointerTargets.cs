using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The frame's <see cref="PointerTarget"/>s, every node the paint walk drew: what the one hit test reads for the listeners
/// (#1562), the gesture detectors (#1563), the controls (#2602), a press, the hover and the cursor (#2923).
/// <para>
/// A node is a solid when it painted something of its OWN: a command written while it was the innermost node
/// open, before its first child, between two of them or after its last. A command counts as the builder counts
/// it, and the layer a box opens for its opacity is no paint, so the walk settles past it
/// (<see cref="Settle"/>). Registering input (a press, a drag, a scroll, a field) makes a node a solid too
/// (<see cref="Answers"/>): a transparent button is hit where it answers.
/// </para>
/// </summary>
internal sealed class PointerTargets(int capacity)
{
    private readonly List<PointerTarget> _entries = new(capacity);

    /// <summary>The nodes open in the walk, innermost last: each one's entry and the command count its own paint
    /// is measured from.</summary>
    private readonly List<(int Index, int Mark)> _open = [];

    /// <summary>The entry the next node with none open around it stands in (<see cref="StandIn"/>).</summary>
    private int _around = -1;

    public IReadOnlyList<PointerTarget> Entries => _entries;

    /// <summary>The innermost node open in the walk, or -1 between layers.</summary>
    public int Innermost => _open.Count > 0 ? _open[^1].Index : -1;

    /// <summary>Empties the collector for a frame that reuses it (<see cref="FrameRegions.Reuse"/>).</summary>
    public void Clear()
    {
        _entries.Clear();
        _open.Clear();
        _around = -1;
    }

    /// <summary>What is drawn next, with no node open around it, is fixed chrome written in <paramref name="around"/>: it is
    /// painted after the page and is a part of what it is written in all the same, as an element of CSS's
    /// <c>position: fixed</c> is. -1 says it stands in nothing.</summary>
    public void StandIn(int around) => _around = around;

    /// <summary>The innermost node open is drawn, and answers, at <paramref name="bounds"/>, and not where it was laid out:
    /// a control moved by the transform of the box it holds.</summary>
    public void Move(Rect bounds, Rect visible)
    {
        var index = _open[^1].Index;
        _entries[index] = _entries[index] with { Bounds = bounds, Visible = visible };
    }

    /// <summary>A node's visit begins, at <paramref name="commands"/> written. What the node around it wrote since
    /// its own mark was its own paint.</summary>
    public void Enter(Rect bounds, Rect visible, VisualNode source, Element? element, int commands)
    {
        if (_open.Count > 0 && commands > _open[^1].Mark) MarkSolid(_open[^1].Index);
        var around = _open.Count > 0 ? _open[^1].Index : _around;
        _open.Add((_entries.Count, commands));
        _entries.Add(new PointerTarget(bounds, visible, End: -1, Solid: false, source as Listener,
            source as RawGestureDetector, element, around));
    }

    /// <summary>The innermost node's visit ends, at <paramref name="commands"/> written: what it wrote since its
    /// last child was its own, its subtree ends here, and the node around it measures its own paint from now.</summary>
    public void Leave(int commands)
    {
        var (index, mark) = _open[^1];
        _open.RemoveAt(_open.Count - 1);
        if (commands > mark) MarkSolid(index);
        _entries[index] = _entries[index] with { End = _entries.Count };
        Settle(commands);
    }

    /// <summary>The commands written so far are no paint of the innermost node open: a layer it or a child
    /// opened or closed.</summary>
    public void Settle(int commands)
    {
        if (_open.Count > 0) _open[^1] = (_open[^1].Index, commands);
    }

    /// <summary>The innermost node open registered input: it is hit where it answers.</summary>
    public void Answers()
    {
        if (_open.Count > 0) MarkSolid(_open[^1].Index);
    }

    private void MarkSolid(int index)
    {
        // A listener or a detector draws nothing of its own and is never a solid: what it holds is.
        if (_entries[index] is { Solid: false, Behavior: null } entry) _entries[index] = entry with { Solid = true };
    }
}
