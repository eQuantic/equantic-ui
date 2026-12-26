namespace eQuantic.UI.Primitives;

/// <summary>
/// The three ways a <see cref="TypeScaling"/> says a type style grows with the person's text size.
/// Append-only, as every vocabulary enum is (<c>EnumValueAbiTests</c>): a member's value is baked into
/// every assembly that names it.
/// </summary>
public enum TypeScalingKind : byte
{
    /// <summary>The size the platform itself sets a text of that size at: its own curve.</summary>
    Platform = 0,

    /// <summary>A growth per unit of the factor, up to a ceiling: <c>1 + growth × (s − 1)</c>.</summary>
    Linear = 1,

    /// <summary>A size and a line box at each of a table's factors, the straight line between two.</summary>
    Stops = 2,
}
