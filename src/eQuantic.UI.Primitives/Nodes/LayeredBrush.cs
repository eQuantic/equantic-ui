namespace eQuantic.UI.Primitives;

/// <summary>
/// Brushes over one another (#2528): painted in the order given, the last on top, as a <see cref="Stack"/>
/// orders its children and CSS paints its background layers. A layered brush among the layers is taken apart, so
/// the list is one level. Written <c>Brush.Layered(colour, grid, glow, sheen)</c>.
/// <para>
/// An <see cref="Brush.Area"/> or a <see cref="Brush.ClipTo"/> set on the layered brush is set on every layer;
/// each layer otherwise keeps its own.
/// </para>
/// </summary>
public sealed record LayeredBrush : Brush
{
    private Brush[] _layers;

    public LayeredBrush(IReadOnlyList<Brush> layers) => _layers = Flattened(layers);

    /// <summary>The layers, the first painted first.</summary>
    public IReadOnlyList<Brush> Layers => _layers;

    /// <inheritdoc/>
    public override BrushKind BrushKind => BrushKind.Layered;

    /// <inheritdoc/>
    public override BoxArea Area
    {
        get => base.Area;
        init
        {
            base.Area = value;
            _layers = [.. _layers.Select(layer => layer with { Area = value })];
        }
    }

    /// <inheritdoc/>
    public override BoxArea ClipTo
    {
        get => base.ClipTo;
        init
        {
            base.ClipTo = value;
            _layers = [.. _layers.Select(layer => layer with { ClipTo = value })];
        }
    }

    /// <inheritdoc/>
    public override IReadOnlyList<ColorToken> Colors => _layers.SelectMany(layer => layer.Colors).ToArray();

    /// <summary>Each layer faded as it fades itself: a drawing's tile by its opacity, the rest by their colours.</summary>
    public override Brush WithOpacity(float opacity) =>
        With([.. _layers.Select(layer => layer.WithOpacity(opacity))]);

    public bool Equals(LayeredBrush? other) => base.Equals(other) && _layers.AsSpan().SequenceEqual(other!._layers);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(base.GetHashCode());
        foreach (var layer in _layers) hash.Add(layer);
        return hash.ToHashCode();
    }

    private protected override Brush Repaint(IReadOnlyList<ColorToken> colors)
    {
        var repainted = new Brush[_layers.Length];
        var taken = 0;
        for (var i = 0; i < _layers.Length; i++)
        {
            var count = _layers[i].Colors.Count;
            repainted[i] = _layers[i].WithColors([.. colors.Skip(taken).Take(count)]);
            taken += count;
        }
        return With(repainted);
    }

    private protected override TResult Dispatch<TState, TResult>(IBrushVisitor<TState, TResult> visitor, TState state) =>
        visitor.Visit(this, state);

    private LayeredBrush With(Brush[] layers)
    {
        var copy = this with { };
        copy._layers = layers;
        return copy;
    }

    private static Brush[] Flattened(IReadOnlyList<Brush> layers)
    {
        ArgumentNullException.ThrowIfNull(layers);
        var flat = new List<Brush>(layers.Count);
        foreach (var layer in layers)
        {
            if (layer is null) throw new ArgumentNullException(nameof(layers), "A layer of a layered brush is null.");
            if (layer is LayeredBrush nested) flat.AddRange(nested.Layers);
            else flat.Add(Sized(layer)!);
        }
        if (flat.Count == 0)
            throw new ArgumentOutOfRangeException(nameof(layers), layers,
                "A layered brush needs at least one layer: with none there is nothing to paint.");
        return [.. flat];
    }
}
