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
}
