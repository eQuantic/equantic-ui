namespace eQuantic.UI.Primitives;

/// <summary>
/// How a <see cref="GradientLine"/> is given.
/// <para>
/// APPEND-ONLY, as every enum of the vocabulary is: a constant is baked into the assembly that reads
/// it, so renumbering is silent (<c>EnumValueAbiTests</c>).
/// </para>
/// </summary>
public enum GradientLineKind : byte
{
    /// <summary>Toward a side or a corner of the box: the default.</summary>
    Direction = 0,

    /// <summary>At an angle.</summary>
    Angle = 1,

    /// <summary>Between two points of the box.</summary>
    Between = 2,
}
