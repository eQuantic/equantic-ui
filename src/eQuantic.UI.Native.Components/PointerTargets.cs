using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The frame's <see cref="PointerTarget"/>s, every node the paint walk drew: what the one hit test reads for the listeners
/// (#1562), the gesture detectors (#1563), the controls (#2602), a press, the hover and the cursor (#2923).
/// <para>
/// A text, an icon, a picture, a drawing and a canvas are solids over the whole of their box (<see cref="IsInk"/>). Any
/// other node is one when it painted something of its OWN: a command written while it was the innermost node
/// open, before its first child, between two of them or after its last. A command counts as the builder counts
/// it, and the layer a box opens for its opacity is no paint, so the walk settles past it
/// (<see cref="Settle"/>). Registering input (a press, a drag, a scroll, a field) makes a node a solid too
/// (<see cref="Answers"/>): a transparent button is hit where it answers.
/// </para>
/// </summary>
internal sealed class PointerTargets(int capacity)
{
    private readonly List<PointerTarget> _entries = new(capacity);

    /// <summary>The nodes open in the walk, innermost last: each one's entry, the command count its own paint is measured
    /// from, and whether what it paints is nothing a pointer lands on (<see cref="LetsThrough"/>, <see cref="Scrim"/>).</summary>
    private readonly List<(int Index, int Mark, bool Inert)> _open = [];

    /// <summary>The entry the next node with none open around it stands in (<see cref="StandIn"/>).</summary>
    private int _around = -1;

    public IReadOnlyList<PointerTarget> Entries => _entries;

    /// <summary>What the layer the walk is in holds under its anchored panel, over the page, or null
    /// (<see cref="QueuedLayer.Scrim"/>). It stops the pointer where it hears a press outside the panel, and one that only dims
    /// the page does not.</summary>
    public VisualNode? Scrim { get; set; }

    /// <summary>Whether the layer the walk is in is one the page is used through, a toast's (<see cref="Overlay.Modal"/>):
    /// its words and its pictures let the pointer through, as on the web, and its controls and the boxes it paints do
    /// not.</summary>
    public bool LetsThrough { get; set; }

    /// <summary>The innermost node open in the walk, or -1 between layers.</summary>
    public int Innermost => _open.Count > 0 ? _open[^1].Index : -1;

    /// <summary>Empties the collector for a frame that reuses it (<see cref="FrameRegions.Reuse"/>).</summary>
    public void Clear()
    {
        _entries.Clear();
        _open.Clear();
        _around = -1;
        Scrim = null;
        LetsThrough = false;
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
        Painted(commands);
        var around = _open.Count > 0 ? _open[^1].Index : _around;
        var ink = IsInk(source);
        var scrim = Scrim is not null && ReferenceEquals(Scrim, source);
        _open.Add((_entries.Count, commands, Inert: scrim || (ink && LetsThrough)));
        _entries.Add(new PointerTarget(bounds, visible, End: -1, Solid: ink && !LetsThrough, source as Listener,
            source as RawGestureDetector, element, around, scrim));
    }

    /// <summary>The innermost node's visit ends, at <paramref name="commands"/> written: what it wrote since its
    /// last child was its own, its subtree ends here, and the node around it measures its own paint from now.</summary>
    public void Leave(int commands)
    {
        Painted(commands);
        var index = _open[^1].Index;
        _open.RemoveAt(_open.Count - 1);
        _entries[index] = _entries[index] with { End = _entries.Count };
        Settle(commands);
    }

    /// <summary>The commands written so far are no paint of the innermost node open: a layer it or a child
    /// opened or closed.</summary>
    public void Settle(int commands)
    {
        if (_open.Count > 0) _open[^1] = _open[^1] with { Mark = commands };
    }

    /// <summary>The innermost node open registered input: it is hit where it answers.</summary>
    public void Answers()
    {
        if (_open.Count > 0) MarkSolid(_open[^1].Index);
    }

    /// <summary>Whether the node is one the pointer lands on over the whole box it is laid out in, whatever it has painted
    /// there so far: a picture that loads, a canvas that draws nothing yet.</summary>
    private static bool IsInk(VisualNode source) =>
        source is Text or Icon or Vector or Image or Drawing or Canvas or Spinner or CameraPreview;

    /// <summary>What was written since the innermost node's mark is its own paint.</summary>
    private void Painted(int commands)
    {
        if (_open.Count > 0 && _open[^1] is { Inert: false } open && commands > open.Mark) MarkSolid(open.Index);
    }

    private void MarkSolid(int index)
    {
        // A listener or a detector draws nothing of its own and is never a solid: what it holds is.
        if (_entries[index] is { Solid: false, Behavior: null } entry) _entries[index] = entry with { Solid = true };
    }
}
