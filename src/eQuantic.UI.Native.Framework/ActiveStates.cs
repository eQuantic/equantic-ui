using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Framework;

/// <summary>The state diffs a box is drawn in (<see cref="ControlStates.Of"/>), in the order they are laid over it: its
/// header's scroll, its control holding text (#3010), its hover, its control's focus, its control's press. Null where the
/// box is not in that state.</summary>
public readonly record struct ActiveStates(StyleDiff? Scrolled, StyleDiff? Populated, StyleDiff? Hover, StyleDiff? Focus,
    StyleDiff? Pressed)
{
    /// <summary>The width the states give the box, the last laid winning, or null where none sizes it.</summary>
    public float? Width => Pressed?.Width ?? Focus?.Width ?? Hover?.Width ?? Populated?.Width ?? Scrolled?.Width;

    /// <summary>The height the states give the box, as <see cref="Width"/> is its width.</summary>
    public float? Height => Pressed?.Height ?? Focus?.Height ?? Hover?.Height ?? Populated?.Height ?? Scrolled?.Height;

    /// <summary>The type the states hand down, as <see cref="Width"/> is the width (#3010).</summary>
    public TypeStyle? Type => Pressed?.Type ?? Focus?.Type ?? Hover?.Type ?? Populated?.Type ?? Scrolled?.Type;
}
