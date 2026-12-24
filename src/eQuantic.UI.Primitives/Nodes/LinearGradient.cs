namespace eQuantic.UI.Primitives;

/// <summary>
/// A gradient along a straight line (#2528): CSS's <c>linear-gradient()</c>, Flutter's <c>LinearGradient</c>.
/// Written <c>Brush.Linear(GradientDirection.ToRight, a, b)</c>.
/// </summary>
public sealed record LinearGradient : Gradient
{
    public LinearGradient(GradientLine line, IReadOnlyList<GradientStop> stops) : base(stops) => Line = line;

    /// <summary>The line the gradient runs along.</summary>
    public GradientLine Line { get; }

    /// <inheritdoc/>
    public override BrushKind BrushKind => BrushKind.Linear;

    private protected override TResult Dispatch<TState, TResult>(IBrushVisitor<TState, TResult> visitor, TState state) =>
        visitor.Visit(this, state);
}
