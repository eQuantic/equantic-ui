namespace eQuantic.UI.Primitives;

/// <summary>
/// One side of a <see cref="ThemeBorder"/> (#712): <see cref="BorderSide"/> with its colour as a
/// <see cref="ThemeColor"/>, so a recipe names a role and a theme that recolours the role recolours the side.
/// </summary>
/// <param name="Width"><see cref="BorderSide.Width"/>.</param>
/// <param name="Color">The colour, resolved where the part is drawn. No colour is no side.</param>
/// <param name="Line"><see cref="BorderSide.Line"/>.</param>
/// <exception cref="ArgumentOutOfRangeException">A width below zero or not a number, naming <c>Width</c>.</exception>
public readonly record struct ThemeBorderSide(float Width, ThemeColor Color, BorderLine Line = BorderLine.Solid)
{
    /// <summary><see cref="BorderSide.Width"/>.</summary>
    public float Width
    {
        get => _width;
        init => _width = new BorderSide(value, default).Width;
    }

    private readonly float _width = new BorderSide(Width, default).Width;

    /// <summary><see cref="BorderSide.IsNone"/>.</summary>
    public bool IsNone => Width == 0;

    /// <summary>A literal: a side whose colour the theme does not answer.</summary>
    public static implicit operator ThemeBorderSide(BorderSide side) => new(side.Width, side.Color, side.Line);

    /// <summary>The side this is under <paramref name="theme"/> (<see cref="ThemeColor.Resolve"/>), for a part drawn in
    /// <paramref name="variant"/>: no side where the width is 0 or the colour resolves to none.</summary>
    public BorderSide Resolve(IAppTheme theme, Variant variant = Variant.Primary) =>
        !IsNone && Color.Resolve(theme, variant) is { } color ? new BorderSide(Width, color, Line) : default;

    /// <summary>The side at <paramref name="width"/>: one with no width stays none, and a width that no side can have is
    /// refused whether or not this side has one.</summary>
    internal ThemeBorderSide WithWidth(float width)
    {
        var wide = this with { Width = width };
        return IsNone ? this : wide;
    }

    internal ThemeBorderSide WithOpacity(float opacity) => this with { Color = Color.WithOpacity(opacity) };
}
