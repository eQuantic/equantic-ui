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

    /// <summary>The type the states hand down over <paramref name="rest"/>, as <see cref="Width"/> is the width, or null
    /// where none changes it (#3010). A face or a slant a state's type leaves unnamed stays what it is under that state, as
    /// the web's cascade keeps it: the one of the state under it in force, else the resting one's.</summary>
    internal TypeStyle? TypeOver(TypeStyle rest)
    {
        TypeStyle? type = null;
        foreach (var diff in (ReadOnlySpan<StyleDiff?>)[Scrolled, Populated, Hover, Focus, Pressed])
        {
            if (diff?.Type is not { } state) continue;
            var under = type ?? rest;
            var named = state.Family is not null || state.Mono;
            type = state with
            {
                Family = named ? state.Family : under.Family,
                Mono = named ? state.Mono : under.Mono,
                Italic = state.Italic || under.Italic,
            };
        }
        return type;
    }
}
