namespace eQuantic.UI.Primitives;

/// <summary>
/// A vector drawing repeated behind a box (#1937): the brand's tile under a desk, quiet behind the
/// sheets. The web writes it as an SVG layer of the box's background, Photon composites it once at
/// the device's scale and repeats it in one draw.
/// <code>
/// Background = new DrawingPattern(Vectors.PatternTile, 330) { Opacity = 0.09f }
/// </code>
/// </summary>
public sealed record DrawingPattern : ArtworkPattern
{
    /// <param name="artwork">The drawing each tile repeats, the one a <see cref="Drawing"/> node shows.</param>
    /// <param name="width">The tile's width: dp, a fraction of the placing area, or auto.</param>
    /// <param name="height">The tile's height: dp, a fraction of the placing area, or auto.</param>
    /// <param name="tint">What the shapes the artwork leaves as <c>currentColor</c> are painted in;
    /// <c>null</c> paints them in the theme's <c>TextPrimary</c>.</param>
    /// <exception cref="ArgumentNullException">No artwork.</exception>
    public DrawingPattern(VectorDrawing artwork, TileLength width = default, TileLength height = default,
        ColorToken? tint = null) : base(width, height)
    {
        Artwork = artwork ?? throw new ArgumentNullException(nameof(artwork));
        Tint = tint;
    }

    /// <summary>The drawing each tile repeats.</summary>
    public VectorDrawing Artwork { get; }

    /// <summary>The colour of the artwork's <c>currentColor</c> shapes; <c>null</c> = the theme's
    /// <c>TextPrimary</c>.</summary>
    public ColorToken? Tint { get; private init; }

    /// <summary>
    /// How much of the tile shows, 0..1: the artwork is painted as ONE picture at this opacity, so
    /// overlapping shapes inside it do not blend twice. Fully opaque by default.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Outside 0..1.</exception>
    public float Opacity
    {
        get;
        init
        {
            if (!(value is >= 0 and <= 1))
                throw new ArgumentOutOfRangeException(nameof(Opacity), value,
                    "A tile's opacity is a fraction from 0 (nothing shows) to 1 (fully opaque).");
            field = value;
        }
    } = 1;

    /// <inheritdoc/>
    public override BrushKind BrushKind => BrushKind.Drawing;

    /// <summary>The tint, when the pattern states one.</summary>
    public override IReadOnlyList<ColorToken> Colors => Tint is { } tint ? new[] { tint } : [];

    /// <summary>The tile fades as a whole, its <see cref="Opacity"/> scaled: a tint faded too would fade it twice,
    /// and the artwork's own colours would not fade at all.</summary>
    public override Brush WithOpacity(float opacity) => this with { Opacity = Math.Clamp(Opacity * opacity, 0, 1) };

    private protected override Brush Repaint(IReadOnlyList<ColorToken> colors) =>
        Tint is null ? this : this with { Tint = colors[0] };

    private protected override TResult Dispatch<TState, TResult>(IBrushVisitor<TState, TResult> visitor, TState state) =>
        visitor.Visit(this, state);
}
