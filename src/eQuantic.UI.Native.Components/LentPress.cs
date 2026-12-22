using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The control a pressable lent itself to, as its hit region keeps it (<see cref="LentControl.PressOf"/>, #2494).
/// </summary>
/// <param name="Control">The control, whose press runs before the pressable's.</param>
/// <param name="Position">Where the control stands in the tree, which a pointer's region on it is matched by: one pressable
/// object may stand in two places, and the node alone would find the wrong wrapper.</param>
/// <param name="Inner">The control that one lent itself to in its turn, or null.</param>
internal sealed record LentPress(Pressable Control, Element Position, LentPress? Inner)
{
    /// <summary>Whether a click on the control runs anything before it reaches the pressable around it.</summary>
    public bool Runs => Control.OnPressed is not null || Inner is { Runs: true };

    /// <summary>Whether the innermost control the pressable comes down to may take the keyboard
    /// (<see cref="Pressable.CanRequestFocus"/>). The pair is that control, so one that may not is no stop, whatever holds
    /// it. It is not always the end of <see cref="Inner"/>: a pressable that may not take the keyboard itself lends itself
    /// to nothing, and the control it holds is still one the keyboard reaches.</summary>
    public required bool TakesKeyboard { get; init; }
}
