using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Framework;

/// <summary>
/// What the host says of the person's input for one frame: the press it holds, the focus, the pointer, and the field
/// under edit. ONE PER FRAME, read by every layer of it through the layer's <see cref="ControlStates"/>, which holds only
/// what a walk pushes and restores. Each layer used to carry a copy of these, so a fact added here was paid again by
/// every menu, sheet and tooltip a screen had open (#3021).
/// </summary>
internal sealed class FrameInput
{
    /// <summary>The target's density — what the hit-rect expansion answers to.</summary>
    public Density Density { get; init; } = Density.Comfortable;

    public Pressable? Pressed { get; init; }
    public Pressable? Focused { get; init; }

    /// <summary>Where the held press LIVES, its control's position, which is what survives a rebuild,
    /// and the id the focus is held by (zero for none). The node reference is kept alongside as the
    /// answer for a single frame that never rebuilt.</summary>
    public Element? PressedAt { get; init; }
    public int FocusedId { get; init; }

    /// <summary>The position of the innermost <see cref="Primitives.Control"/> under a held pointer, the one a press on any
    /// part of it presses (#2602), or null while none is held.</summary>
    public Element? HeldControlAt { get; init; }

    /// <summary>Spec S5: the node the pointer is over — its Box applies its Hover diff. Fed by
    /// the host's pointer tracking (the gesture slice); tests pass it directly.</summary>
    public VisualNode? Hovered { get; init; }

    /// <summary>Where the hover LIVES — the positions under the pointer, which survive a rebuild
    /// exactly as <see cref="PressedAt"/> does for the press, and a CHAIN because CSS :hover matches
    /// every ancestor under the pointer (the web twin's semantics). Null = reference-only (tests).</summary>
    public IReadOnlyList<Element>? HoveredAt { get; init; }

    /// <summary>The id of the input shape of a <see cref="Drawing"/> under the pointer, which draws its
    /// Hover, or zero. A shape is a part of its drawing's position rather than a position of its own,
    /// so the hover chain, which holds positions, cannot name it (#674).</summary>
    public int HoveredPart { get; init; }

    /// <summary>The field under edit, its caret, and whether the caret is in its ON blink. A
    /// <see cref="Primitives.Control"/> that holds the field is focused, however it came to be edited.</summary>
    public Element? TextAt { get; init; }
    public int CaretIndex { get; init; }
    public bool CaretVisible { get; init; } = true;

    /// <summary>The selected range in the field under edit (equal = no selection).</summary>
    public int SelectionStart { get; init; }
    public int SelectionEnd { get; init; }

    /// <summary>The IME composition in flight for the focused field ("" when none).</summary>
    public string MarkedText { get; init; } = "";

    /// <summary>A phone keyboard's composition in the focused field, as a range of the text it was
    /// composed in, or null (see <see cref="TextEditingValue"/>). Drawn only over that text.</summary>
    public (int Start, int End, string Text)? Composing { get; init; }

    /// <summary>The window, the surface of fixed chrome: what a floating <see cref="Primitives.Pinned"/> shows is
    /// measured against it, whatever scrollers it is written in (#2161).</summary>
    public Rect Window { get; init; }

    /// <summary>Whether an <see cref="Primitives.InView"/> and a <see cref="Primitives.Measured"/> report in
    /// this frame: only in a tree that is drawn again, a frame realized with a live owner (the
    /// realizer's <c>InViewState</c>).</summary>
    public bool ReportsInView { get; init; }
}
