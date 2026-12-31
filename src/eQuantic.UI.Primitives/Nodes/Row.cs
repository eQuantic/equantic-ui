namespace eQuantic.UI.Primitives;

/// <summary>Horizontal flex (spec A2). Cross defaults to Center. Mirrors automatically in RTL (realizer concern).</summary>
public sealed class Row : FlexNode
{
    public override string NodeKind => "row";

    /// <summary>
    /// Everything a flex takes, as PARAMETERS, and the only way to say any of it: the factory mirrors this constructor,
    /// so <c>Row(gap: …, background: …)</c> reaches all of it, and no property is set after <c>new</c> (#2146).
    /// <para>
    /// The background and the corner radius are the sugar for a <see cref="Box"/> around the flex, which is what a
    /// container that also needs a border, a shadow or a state's look is written as.
    /// </para>
    /// </summary>
    public Row(Space gap = default, MainAlign main = MainAlign.Start,
        CrossAlign cross = CrossAlign.Center, bool wrap = false, Space? runGap = null,
        EdgeInsets? padding = null, SizeValue width = default, SizeValue height = default,
        Brush? background = null, CornerRadii cornerRadius = default)
        : base(gap, main, cross, wrap, runGap, padding, width, height, background, cornerRadius)
    {
    }

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
