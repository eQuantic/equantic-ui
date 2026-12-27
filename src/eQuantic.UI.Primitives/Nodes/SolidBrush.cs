namespace eQuantic.UI.Primitives;

/// <summary>One colour, the brush a <see cref="ColorToken"/> converts to.</summary>
public sealed record SolidBrush : Brush
{
    public SolidBrush(ColorToken color) => Color = color;

    /// <summary>The colour.</summary>
    public ColorToken Color { get; private init; }

    /// <inheritdoc/>
    public override BrushKind BrushKind => BrushKind.Solid;

    /// <inheritdoc/>
    public override IReadOnlyList<ColorToken> Colors => new[] { Color };

    private protected override Brush Repaint(IReadOnlyList<ColorToken> colors) => this with { Color = colors[0] };

    private protected override TResult Dispatch<TState, TResult>(IBrushVisitor<TState, TResult> visitor, TState state) =>
        visitor.Visit(this, state);
}
