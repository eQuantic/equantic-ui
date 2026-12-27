namespace eQuantic.UI.Primitives;

/// <summary>
/// The fill a part of a component states (#2528): a <see cref="Brush"/> whose colours are <see cref="ThemeColor"/>s,
/// resolved where the component builds, as <see cref="ThemeColor"/> is of <see cref="ColorToken"/>.
/// <code>
/// Background = ColorRole.Base                                            // a role: a solid
/// Background = ColorRole.OnBase.WithOpacity(0.08f).Over(ColorRole.Base)  // Material's hovered state layer
/// Background = brand                                                     // a ColorToken: a literal
/// Background = Brush.Linear(GradientDirection.ToRight, brandA, brandB)   // a brush of the theme's own tokens
/// Background = ThemeBrush.Of(sheen, ColorRole.Base, ColorRole.Pressed)   // a brush, its colours from the theme
/// Background = ThemeColor.None                                           // no fill, over a look that states one
/// </code>
/// <para>
/// A brush is a closed set of kinds, so its twin is ONE type, the shape and its colours, and a kind added later owes no
/// twin of its own. <see cref="Resolve"/> answers the <see cref="Brush"/> a box takes, so no node ever holds a
/// <c>ThemeBrush</c>, and no realizer learns of a role.
/// </para>
/// <para>
/// <em>How does Flutter solve it?</em> A <c>WidgetStateProperty</c> of a <c>Decoration</c> whose colours a theme resolves
/// by hand; .NET MAUI binds a <c>Brush</c>'s stops to dynamic resources one by one. Here the whole brush is one value
/// and every colour in it is a role or a token, resolved in one step.
/// </para>
/// </summary>
public readonly record struct ThemeBrush
{
    private readonly ThemeColor[]? _colors;
    private readonly float? _opacity;

    /// <summary>
    /// The fill whose members are these, the mold a serializer reads (System.Text.Json builds an immutable value through
    /// it): no shape and one colour is a solid of that colour, no shape and no colour is no fill, and a shape takes one
    /// colour for each of its own. An app writes a fill through the conversions and <see cref="Of"/>.
    /// </summary>
    /// <exception cref="ArgumentException">Not one colour for each the shape paints with, or several with no
    /// shape.</exception>
    [System.Text.Json.Serialization.JsonConstructor]
    public ThemeBrush(Brush? shape, IReadOnlyList<ThemeColor>? colors, float opacity = 1f)
    {
        var count = colors?.Count ?? 0;
        if (shape is null ? count > 1 : count != shape.Colors.Count)
            throw new ArgumentException(shape is null
                ? $"A fill with no shape is a solid of one colour, and {count} were given."
                : $"This brush paints with {shape.Colors.Count} colour(s), and {count} were given.", nameof(colors));
        // A solid of no colour is no fill.
        var stated = count > 0 && !(shape is null && colors![0].IsNone);
        Shape = shape;
        _colors = stated ? [.. colors!] : null;
        _opacity = shape is null && !stated ? null : opacity;
    }

    /// <summary>The brush whose geometry this is: its own colours are replaced by <see cref="Colors"/>. Null for a solid
    /// and for no fill.</summary>
    public Brush? Shape { get; }

    /// <summary>The colours, in the order <see cref="Brush.Colors"/> lists the shape's: one for a solid, none for no
    /// fill.</summary>
    public IReadOnlyList<ThemeColor> Colors => _colors ?? [];

    /// <summary>The opacity the whole brush is drawn at, as <see cref="Brush.WithOpacity"/> takes it. 1 for a solid,
    /// whose colour takes it instead.</summary>
    public float Opacity => _opacity ?? 1f;

    /// <summary>No fill. Stated in a look, it erases the fill a look under it states; left null, a look states nothing and
    /// keeps what is under it.</summary>
    public static ThemeBrush None => default;

    /// <summary>Whether this is no fill.</summary>
    public bool IsNone => Shape is null && _colors is null;

    /// <summary><paramref name="shape"/> with the colours it paints with replaced, in <see cref="Brush.Colors"/>' order,
    /// by <paramref name="colors"/>.</summary>
    /// <exception cref="ArgumentException">Not one colour for each the shape paints with.</exception>
    public static ThemeBrush Of(Brush shape, params ThemeColor[] colors)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(colors);
        if (colors.Length != shape.Colors.Count)
            throw new ArgumentException(
                $"This brush paints with {shape.Colors.Count} colour(s), and {colors.Length} were given.", nameof(colors));
        return IsPlainSolid(shape) ? new(null, colors) : new(shape, colors);
    }

    /// <summary>A colour as a solid fill, and no colour as no fill.</summary>
    public static implicit operator ThemeBrush(ThemeColor color) => new(null, [color]);

    /// <summary>A role of the theme (or of the variant the part is drawn in) as a solid fill.</summary>
    public static implicit operator ThemeBrush(ColorRole role) => new(null, [role]);

    /// <summary>A literal colour as a solid fill.</summary>
    public static implicit operator ThemeBrush(ColorToken token) => new(null, [token]);

    /// <summary>A brush of the theme's own tokens.</summary>
    public static implicit operator ThemeBrush(Brush brush)
    {
        ArgumentNullException.ThrowIfNull(brush);
        ThemeColor[] colors = [.. brush.Colors.Select(color => (ThemeColor)color)];
        return IsPlainSolid(brush) ? new(null, colors) : new(brush, colors);
    }

    /// <summary>This fill with every colour's alpha scaled by <paramref name="opacity"/>: what a disabled look is drawn
    /// at. No fill stays none.</summary>
    public ThemeBrush WithOpacity(float opacity) =>
        IsNone || opacity == 1f ? this
        : Shape is null ? new(null, [Colors[0].WithOpacity(opacity)])
        : new(Shape, Colors, Opacity * opacity);

    /// <summary>
    /// The brush a box takes under <paramref name="theme"/>: each colour resolved for <paramref name="variant"/>
    /// (<see cref="ThemeColor.Resolve"/>) and laid into the shape. Null for no fill. A colour of none inside a shape is
    /// transparent.
    /// </summary>
    public Brush? Resolve(IAppTheme theme, Variant variant = Variant.Primary)
    {
        if (IsNone) return null;
        var colors = Colors;
        if (Shape is null)
            return colors[0].WithOpacity(Opacity).Resolve(theme, variant) is { } solid ? new SolidBrush(solid) : null;
        var painted = Shape.WithColors([.. colors.Select(color => color.Resolve(theme, variant) ?? new ColorToken(Color.Transparent))]);
        return Opacity == 1f ? painted : painted.WithOpacity(Opacity);
    }

    /// <summary>Equal when the shape, the opacity and every colour in order are.</summary>
    public bool Equals(ThemeBrush other) =>
        Equals(Shape, other.Shape) && Opacity == other.Opacity && Colors.SequenceEqual(other.Colors);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Shape);
        hash.Add(Opacity);
        foreach (var color in Colors) hash.Add(color);
        return hash.ToHashCode();
    }

    /// <summary>A colour laid and clipped where every solid is, which needs no shape.</summary>
    private static bool IsPlainSolid(Brush brush) => brush is SolidBrush { Area: BoxArea.Border, ClipTo: BoxArea.Border };
}
