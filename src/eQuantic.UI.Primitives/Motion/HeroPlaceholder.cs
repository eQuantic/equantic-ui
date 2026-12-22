namespace eQuantic.UI.Primitives;

/// <summary>
/// What a <see cref="Hero"/>'s <c>placeholder</c> builder is handed when a flight to it starts (#1561). What it answers
/// stands at the Hero's place until the flight lands. Flutter's <c>placeholderBuilder</c>.
/// </summary>
/// <param name="Size">The size of the Hero's box.</param>
/// <param name="Child">The Hero's child, which the answer may hold.</param>
[TwinIsTranspiled]
public readonly record struct HeroPlaceholder(Size Size, VisualNode Child);
