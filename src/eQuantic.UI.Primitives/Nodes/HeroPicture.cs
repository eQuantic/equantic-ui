namespace eQuantic.UI.Primitives;

/// <summary>
/// What one of the two Heroes of a flight looked like (#1561), as a <see cref="Hero"/>'s builders are handed it: in
/// <see cref="HeroShuttle.From"/>, <see cref="HeroShuttle.To"/> and <see cref="HeroPlaceholder.Child"/>. It fills the box
/// it is laid out in and covers it with the picture, scaled the same on both axes, centred and clipped.
/// <para>
/// A flight makes it, and an app has none to make. It draws while its flight lasts, and nothing before or after.
/// </para>
/// </summary>
public sealed class HeroPicture : VisualNode
{
    /// <param name="drawing">What the realizer knows the drawing by.</param>
    public HeroPicture(object drawing)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        Drawing = drawing;
    }

    public sealed override string NodeKind => "heroPicture";

    /// <summary>What the realizer knows the drawing by.</summary>
    public object Drawing { get; }

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
