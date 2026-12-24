namespace eQuantic.UI.Primitives;

/// <summary>
/// One stop of a <see cref="Gradient"/>: a colour, and where along the gradient it stands, 0 where the
/// gradient starts and 1 where it ends. An offset may lie outside that range, as a CSS color stop's may, and
/// none places the stop by CSS's rule (<see cref="Gradient.Resolved"/>). A colour converts to a stop with no
/// offset, so <c>Brush.Linear(line, a, b, c)</c> spaces three colours evenly.
/// <para>
/// A stop alone refuses nothing: a gradient's constructor checks every stop it is given and names its own
/// <c>stops</c> parameter, since the gradient is what an app writes.
/// </para>
/// </summary>
/// <param name="Color">The colour at this stop.</param>
/// <param name="Offset">The position, or <c>null</c> to take the one CSS gives an unplaced stop.</param>
[ZeroConstructs("vocabulary.ts: `constructor(color = ColorToken.transparent, offset = null)`.")]
public readonly record struct GradientStop(ColorToken Color, float? Offset = null)
{
    /// <summary>A colour as a stop with no offset of its own.</summary>
    public static implicit operator GradientStop(ColorToken color) => new(color);
}
