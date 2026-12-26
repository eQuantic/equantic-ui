namespace eQuantic.UI.Primitives;

/// <summary>
/// One row of a table a style grows by (<see cref="TypeScaling.Stops"/>): the size and the line box
/// the style has at one factor of the person's text size. The line box is stated beside the size
/// because a design language's leading is not the size's ratio: Apple's Body is 14/19 at its smallest
/// text size, 17/22 at its default and 53/62 at its largest.
/// </summary>
/// <param name="Scale">The factor of the person's text size this row states, above 0.</param>
/// <param name="Size">The size in dp at that factor.</param>
/// <param name="LineHeight">The distance between baselines in dp at that factor.</param>
public readonly record struct TypeStop(float Scale, float Size, float LineHeight);
