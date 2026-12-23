using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>Carries the held press through the emit walk: entering the pressed Pressable arms the
/// token swap, and the FIRST descendant Box consumes it (the component convention: Pressable → Box
/// carries the fill — the spec's "token swap on the same rrect").</summary>
/// <para>Top-level rather than nested since S6, for the reason <see cref="MotionScope"/> is: the walk
/// that threads it is <c>EmitVisitor</c>'s now. ONE PER LAYER — <see cref="PhotonRealizer"/> builds a fresh
/// scope for the page and for each overlay, because the fields below are pushed and restored down a
/// subtree and a leftover must not cross between layers.</para>
internal sealed class PressScope : ControlStates
{
    public PressScope(Pressable? pressed, Pressable? focused, VisualNode? hovered = null,
        Element? pressedAt = null, int focusedId = 0,
        Element? textAt = null, int caretIndex = 0, bool caretVisible = true,
        int selectionStart = 0, int selectionEnd = 0,
        Density density = Density.Comfortable,
        IReadOnlyList<Element>? hoveredAt = null)
        : base(pressed, focused, hovered, pressedAt, focusedId, hoveredAt)
    {
        Density = density;
        SelectionStart = selectionStart;
        SelectionEnd = selectionEnd;
        TextAt = textAt;
        EditingAt = textAt;
        CaretIndex = caretIndex;
        CaretVisible = caretVisible;
    }

    /// <summary>The IME composition in flight for the focused field ("" when none).</summary>
    public string MarkedText { get; init; } = "";

    /// <summary>The id of the input shape of a <see cref="Drawing"/> under the pointer, which draws its
    /// Hover, or zero. A shape is a part of its drawing's position rather than a position of its own,
    /// so the hover chain, which holds positions, cannot name it (#674).</summary>
    public int HoveredPart { get; init; }

    /// <summary>A phone keyboard's composition in the focused field, as a range of the text it was
    /// composed in, or null (see <see cref="TextEditingValue"/>). Drawn only over that text.</summary>
    public (int Start, int End, string Text)? Composing { get; init; }

    /// <summary>The selected range in the field under edit (equal = no selection).</summary>
    public int SelectionStart { get; }
    public int SelectionEnd { get; }

    /// <summary>The field under edit, its caret, and whether the caret is in its ON blink.</summary>
    public Element? TextAt { get; }
    public int CaretIndex { get; }
    public bool CaretVisible { get; }

    /// <summary>The target's density — what the hit-rect expansion answers to.</summary>
    public Density Density { get; }

    /// <summary>The surface an <see cref="Primitives.InView"/> is measured against.</summary>
    public Rect Surface { get; set; }

    /// <summary>The window, the surface of fixed chrome: what a floating <see cref="Primitives.Pinned"/> shows is
    /// measured against it, whatever scrollers it is written in (#2161).</summary>
    public Rect Window { get; init; }

    /// <summary>How deep the paint walk is in this layer: back at zero, the layer's root is drawn and its
    /// <see cref="Fixed"/> chrome follows it.</summary>
    public int EmitDepth { get; set; }

    /// <summary>The fixed chrome kept for the end of this layer (#2161), in the order it was written; null while
    /// there is none.</summary>
    public List<EmitVisitor.FixedChrome>? Fixed { get; set; }

    /// <summary>Whether an <see cref="Primitives.InView"/> reports in this frame: only in a tree that
    /// is drawn again, a frame realized with a live owner (see <see cref="InViewState"/>).</summary>
    public bool ReportsInView { get; init; }

    public bool PendingFocusRing { get; set; }

    /// <summary>
    /// How far the nearest COLLAPSING header around the subtree being drawn has collapsed, 0 to 1, or null where none is
    /// around it: the boxes in it blend into their <see cref="BoxStyle.Collapsed"/> look by it (#1558). Set by a header's visit
    /// from the fraction layout published for it (<see cref="LayoutNode.CollapseFraction"/>) and restored after. A header
    /// that collapses nothing publishes none and leaves the one around it in force, so the NEAREST COLLAPSING header decides,
    /// where <see cref="ControlStates.InScrolledHeader"/> is the nearest header's. The web twin is the <c>--eq-collapse</c> a collapsing
    /// header writes, which a box inherits.
    /// </summary>
    public float? CollapseFraction { get; set; }
}
