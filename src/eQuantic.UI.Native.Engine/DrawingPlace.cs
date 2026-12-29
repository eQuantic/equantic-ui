using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine;

/// <summary>
/// A place in what a <see cref="DisplayListBuilder"/> records: after which commands, under which transform and inside
/// which clip. <see cref="DisplayListBuilder.Place"/> takes it, and <see cref="DisplayListBuilder.DrawAgain"/> and
/// <see cref="DisplayListBuilder.PushPlace"/> come back to it, in the frame it was taken in.
/// </summary>
public readonly struct DrawingPlace
{
    internal DrawingPlace(int index, in Matrix2D transform, in Matrix2D? placed, in RRect? clip)
    {
        Index = index;
        Transform = transform;
        Placed = placed;
        Clip = clip;
    }

    /// <summary>How many commands were recorded before it.</summary>
    public int Index { get; }

    /// <summary>The transform a command recorded there is baked with.</summary>
    public Matrix2D Transform { get; }

    /// <summary>That transform without the paint's own (<see cref="DisplayListBuilder.PushPaintTransform"/>), or null
    /// where none is around it.</summary>
    internal Matrix2D? Placed { get; }

    /// <summary>The clip around it, in device space, or null where nothing clips.</summary>
    internal RRect? Clip { get; }
}
