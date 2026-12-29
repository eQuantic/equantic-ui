namespace eQuantic.UI.Primitives;

/// <summary>
/// What a <see cref="Hero"/>'s <c>placeholder</c> builder is handed when a flight to it starts (#1561). What it answers is
/// drawn at the Hero's place until the flight lands, over the child, which stays there with its state, its semantics and
/// its input. Flutter's <c>placeholderBuilder</c>.
/// </summary>
/// <param name="Size">The size of the Hero's box, which the answer is laid out in.</param>
/// <param name="Child">The picture of the Hero's child, covering the box it is laid out in.</param>
[TwinIsTranspiled]
public readonly record struct HeroPlaceholder(Size Size, VisualNode Child);
