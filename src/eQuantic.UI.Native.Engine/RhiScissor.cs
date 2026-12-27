namespace eQuantic.UI.Native.Engine;

/// <summary>
/// The device pixels a draw may shade, as a rectangle of whole pixels inside its pass's target: <see cref="X"/> and
/// <see cref="Y"/> the first column and row, <see cref="Width"/> and <see cref="Height"/> how many of each (#2608).
/// Every draw of a GPU pass is a fullscreen triangle, which shades the whole target whatever its command paints, so a
/// GPU command list sets this rectangle as the scissor before each draw and a command costs the pixels it reaches.
/// The renderer hands a command list only a rectangle that holds something: a command that reaches no pixel is not
/// drawn at all.
/// </summary>
public readonly record struct RhiScissor(int X, int Y, int Width, int Height)
{
    /// <summary>The whole of a target <paramref name="width"/> by <paramref name="height"/>: what a draw that reaches
    /// all of it, or whose reach is not a number, is bounded by.</summary>
    public static RhiScissor Surface(int width, int height) => new(0, 0, width, height);

    /// <summary>Whether the rectangle holds no pixel.</summary>
    public bool IsEmpty => Width <= 0 || Height <= 0;
}
