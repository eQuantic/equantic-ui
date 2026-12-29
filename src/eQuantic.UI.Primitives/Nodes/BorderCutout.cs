namespace eQuantic.UI.Primitives;

/// <summary>
/// THE CHILD A BORDER MAKES WAY FOR (#3011): the box around it whose border states <see cref="Border.Cutout"/>, at rest
/// or in a state, leaves its top or bottom side undrawn where this child lies across it, as an outlined field's label
/// sits on its outline. It lays out as its child and draws nothing of its own, so a box that claims none shows only
/// the child. The nearest box that states a cutout claims it, and where a box holds more than one, the last wins.
/// <para>Flutter's <c>OutlineInputBorder</c> takes the same gap from its decorator, Compose's <c>outlineCutout</c> from the
/// label it is given; here the mark says which child, wherever it stands inside the box.</para>
/// </summary>
public sealed class BorderCutout : SingleChildNode
{
    public override string NodeKind => "borderCutout";

    /// <param name="child">What sits on the border.</param>
    /// <param name="padding">How far the gap reaches past each end of the child, along the side.</param>
    public BorderCutout(VisualNode child, float padding = 0)
        : base(child)
    {
        Padding = padding;
    }

    /// <summary>How far the gap reaches past each end of the child, along the side.</summary>
    public float Padding { get; }

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
