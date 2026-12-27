using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>Where <see cref="GradientPaint"/> lays a gradient (#2528): the rectangle its line or its centre is measured
/// in, in the shape's local space, and the frame's mode and contrast, which its colours are resolved in.</summary>
internal readonly record struct GradientPlacing(Rect Placing, ThemeMode Mode, ContrastLevel Contrast);
