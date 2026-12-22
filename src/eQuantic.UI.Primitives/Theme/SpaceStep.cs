namespace eQuantic.UI.Primitives;

/// <summary>
/// The rungs of the spacing scale (<see cref="SpaceScale"/>), each valued by its multiple of the 4dp grid, which is
/// also what a theme's <see cref="SpaceScale.OnGrid"/> multiplies and what the web names the step's variable after
/// (<c>--eq-space-s4</c>). <see cref="None"/> is no rung: a <see cref="Space"/> that holds it is a literal.
/// Append-only, like every vocabulary enum: a rung a design needs beyond these is appended with a number of its own, never
/// moved or renumbered (<c>EnumValueAbiTests</c>). Its number is a whole multiple of the 4dp grid, since the enum is a byte, so
/// a rung between two of these (a half step) has no number and would need another way to be named.
/// </summary>
public enum SpaceStep : byte
{
    /// <summary>No rung: the <see cref="Space"/> is a literal number of dp.</summary>
    None = 0,
    S1 = 1,
    S2 = 2,
    S3 = 3,
    S4 = 4,
    S5 = 5,
    S6 = 6,
    S8 = 8,
    S10 = 10,
    S12 = 12,
    S16 = 16,
}
