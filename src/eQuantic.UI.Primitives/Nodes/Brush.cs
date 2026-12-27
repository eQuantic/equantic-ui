namespace eQuantic.UI.Primitives;

/// <summary>
/// What a box, a flex container or a text is filled with: a colour, a gradient, repeating artwork, or
/// several of these over one another (#2528). Flutter's <c>DecorationImage</c> and <c>Gradient</c> on a
/// <c>BoxDecoration</c>, and the CSS <c>background</c> with its layers, as one value.
/// <para>
/// A CLOSED set: <see cref="SolidBrush"/>, <see cref="LinearGradient"/>, <see cref="RadialGradient"/>,
/// <see cref="GridPattern"/>, <see cref="DrawingPattern"/>, <see cref="ImagePattern"/> and
/// <see cref="LayeredBrush"/>, and nothing else. A realizer draws them through
/// <see cref="IBrushVisitor{TState, TResult}"/>, so a kind added here is a build error in every realizer
/// that does not draw it. The set is closed by the <c>private protected</c> members below, which no type
/// outside this assembly can reach: a record's own copy constructor must stay <c>protected</c>, so the
/// constructor alone would not close it.
/// </para>
/// <para>
/// A colour is a brush: a <see cref="ColorToken"/> converts to a <see cref="SolidBrush"/> wherever a brush
/// is asked for, so <c>Background = theme.Surface</c> says what it always said.
/// </para>
/// </summary>
public abstract record Brush
{
    private protected Brush() { }

    /// <summary>Which kind of brush this is. A realizer draws a brush through
    /// <see cref="IBrushVisitor{TState, TResult}"/>; the kind is what a brush carries across the wire, which
    /// carries no type, so the browser rebuilds the kind that was sent (the runtime's twin reads it as
    /// <c>brushKind</c>).</summary>
    public abstract BrushKind BrushKind { get; }

    /// <summary>
    /// The area the brush is placed in: where a gradient's line and centre, and a tile's origin, fractions
    /// and fit, are measured from. The whole box by default for a colour and a gradient, and the padding
    /// area for a <see cref="Pattern"/>, as CSS places a background image.
    /// </summary>
    public virtual BoxArea Area { get; init; } = BoxArea.Border;

    /// <summary>
    /// The area the brush is clipped to, its rounded corners included. The whole box by default, so the
    /// fill runs under the border, as CSS clips a background.
    /// </summary>
    public virtual BoxArea ClipTo { get; init; } = BoxArea.Border;

    /// <summary>Every colour the brush paints with, in its own order: a gradient's stops, a grid's line, a
    /// drawing's tint, and a layered brush's layers from the first to the last.</summary>
    // An array in every kind: a record's text names the type of the list a member answers, and a collection expression
    // answers one of a type the C# compiler makes up for it.
    public abstract IReadOnlyList<ColorToken> Colors { get; }

    /// <summary>The same brush painting with <paramref name="colors"/>, given in <see cref="Colors"/>'
    /// order, everything else kept.</summary>
    /// <exception cref="ArgumentException">Not one colour for each the brush paints with.</exception>
    public Brush WithColors(IReadOnlyList<ColorToken> colors)
    {
        ArgumentNullException.ThrowIfNull(colors);
        var painted = Colors.Count;
        if (colors.Count != painted)
            throw new ArgumentException(
                $"This brush paints with {painted} colour(s), and {colors.Count} were given.", nameof(colors));
        return Repaint(colors);
    }

    /// <summary>The kind's half of <see cref="WithColors"/>, handed as many colours as it paints with.</summary>
    private protected abstract Brush Repaint(IReadOnlyList<ColorToken> colors);

    /// <summary>The brush with every colour's alpha scaled by <paramref name="opacity"/>: the disabled 38%
    /// applied to a fill.</summary>
    public virtual Brush WithOpacity(float opacity) =>
        Repaint([.. Colors.Select(color => color.WithOpacity(opacity))]);

    /// <summary>Hands this brush to the visitor's method for its kind.</summary>
    [ServerOnly]
    public TResult Accept<TState, TResult>(IBrushVisitor<TState, TResult> visitor, TState state) =>
        Dispatch(visitor, state);

    /// <summary>The kind's own call of <see cref="Accept"/>: private protected, so a kind can only be
    /// declared in this assembly.</summary>
    private protected abstract TResult Dispatch<TState, TResult>(IBrushVisitor<TState, TResult> visitor, TState state);

    /// <summary>A colour as a brush.</summary>
    [ConversionPassesThrough("vocabulary.ts: BoxStyle, StyleDiff and FlexNode take a brush through `Brush.from`, which makes a bare token a solid.")]
    public static implicit operator Brush(ColorToken color) => new SolidBrush(color);

    /// <summary>A colour as a brush, and no colour as no brush.</summary>
    [ConversionPassesThrough("vocabulary.ts: BoxStyle, StyleDiff and FlexNode take a brush through `Brush.from`, which makes a bare token a solid and keeps null.")]
    public static implicit operator Brush?(ColorToken? color) => color is { } token ? new SolidBrush(token) : null;

    /// <summary>One colour.</summary>
    public static SolidBrush Solid(ColorToken color) => new(color);

    /// <summary>A gradient along <paramref name="line"/>: <c>Brush.Linear(GradientDirection.ToRight, a, b)</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">No stop, or a stop whose offset is not a finite number.</exception>
    public static LinearGradient Linear(GradientLine line, params GradientStop[] stops) => new(line, stops);

    /// <summary>A gradient from the middle of the box out to the ellipse through its farthest corner, CSS's
    /// <c>radial-gradient()</c> with nothing said.</summary>
    /// <exception cref="ArgumentOutOfRangeException">No stop, or a stop whose offset is not a finite number.</exception>
    public static RadialGradient Radial(params GradientStop[] stops) =>
        new(new Point(0.5f, 0.5f), RadialExtent.FarthestCorner, stops);

    /// <summary>A gradient from <paramref name="center"/>, given as fractions of the box, out to
    /// <paramref name="extent"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">No stop, a stop whose offset is not a finite number, or a
    /// centre that is not.</exception>
    public static RadialGradient Radial(Point center, RadialExtent extent, params GradientStop[] stops) =>
        new(center, extent, stops);

    /// <summary>Brushes over one another, painted in the order given, the last on top.</summary>
    /// <exception cref="ArgumentOutOfRangeException">No layer.</exception>
    public static LayeredBrush Layered(params Brush[] layers) => new(layers);

    /// <summary>A fill about to be kept: a tile with neither a length nor a fit is refused here, since a fit is set
    /// after the tile's constructor, which therefore cannot refuse its absence.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A tile with neither a width, a height nor a fit.</exception>
    internal static Brush? Sized(Brush? brush) => brush is ArtworkPattern { IsSized: false } unsized
        ? throw new ArgumentOutOfRangeException(nameof(ArtworkPattern.Fit), unsized, ArtworkPattern.Unsized)
        : brush;
}
