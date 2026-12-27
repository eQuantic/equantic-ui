namespace eQuantic.UI.Primitives;

/// <summary>
/// Which <see cref="Brush"/> a brush is: what the browser reads to draw one that arrived as data.
/// <para>
/// APPEND-ONLY, as every enum of the vocabulary is: a constant is baked into the assembly that reads
/// it, so renumbering is silent (<c>EnumValueAbiTests</c>).
/// </para>
/// </summary>
public enum BrushKind : byte
{
    /// <summary>A <see cref="SolidBrush"/>.</summary>
    Solid = 0,

    /// <summary>A <see cref="LinearGradient"/>.</summary>
    Linear = 1,

    /// <summary>A <see cref="RadialGradient"/>.</summary>
    Radial = 2,

    /// <summary>A <see cref="GridPattern"/>.</summary>
    Grid = 3,

    /// <summary>A <see cref="DrawingPattern"/>.</summary>
    Drawing = 4,

    /// <summary>An <see cref="ImagePattern"/>.</summary>
    Image = 5,

    /// <summary>A <see cref="LayeredBrush"/>.</summary>
    Layered = 6,
}
