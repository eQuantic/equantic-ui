using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine;

/// <summary>One stop of a gradient as the engine draws it (#2528): a colour in the frame's mode and contrast, and where
/// it stands along the gradient, not held to 0..1.</summary>
/// <param name="Color">The stop's colour, straight alpha.</param>
/// <param name="Offset">The stop's position: 0 at the gradient's start, 1 at its end.</param>
public readonly record struct ColorStop(Color Color, float Offset);
