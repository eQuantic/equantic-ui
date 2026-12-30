namespace eQuantic.UI.Primitives;

/// <summary>
/// One side of a <see cref="Border"/> (#712): its width in logical pixels, its colour and its line. A side of width 0 is
/// no side.
/// </summary>
/// <param name="Width">How wide the side is drawn, zero or more.</param>
/// <param name="Color">The side's colour, in both modes.</param>
/// <param name="Line">How the side is drawn: solid, dashed or dotted.</param>
/// <exception cref="ArgumentOutOfRangeException">A width below zero or not a number, naming <c>Width</c>.</exception>
public readonly record struct BorderSide(float Width, ColorToken Color, BorderLine Line = BorderLine.Solid)
{
    /// <summary>How wide the side is drawn, zero or more.</summary>
    public float Width
    {
        get => _width;
        init => _width = Stated(value);
    }

    private readonly float _width = Stated(Width);

    /// <summary>Whether it has no width, so there is nothing to draw.</summary>
    public bool IsNone => Width == 0;

    private static float Stated(float width)
    {
        if (!float.IsFinite(width) || width < 0)
            throw new ArgumentOutOfRangeException(nameof(Width), width, "A border's width is zero or more.");
        return width;
    }
}
