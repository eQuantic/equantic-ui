using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine;

/// <summary>
/// Where a <see cref="DisplayListBuilder"/> bakes its commands at a moment of the frame: the transform composed so far, and
/// the one its places snap to the device's pixels under, when a paint transform stands around them
/// (<see cref="DisplayListBuilder.PushPaintTransform"/>). Read from the builder and handed back to it, never composed.
/// </summary>
public readonly record struct DrawPlace(Matrix2D Current, Matrix2D? Placed);
