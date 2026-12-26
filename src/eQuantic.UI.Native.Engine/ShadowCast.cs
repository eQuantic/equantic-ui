using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine;

/// <summary>
/// The shadow a <see cref="DrawCommandKind.ShadowRRect"/> command paints (#2482, <see cref="DrawCommand.Shadow"/>): its
/// offset, blur and spread as its author states them, whether it is inside its box, and the shape they make of the box,
/// which <see cref="Sdf.ShadowCoverage"/> blurs.
/// </summary>
public readonly record struct ShadowCast(Point Offset, float Blur, float Spread, bool Inner, RRect Shape, float Covered);
