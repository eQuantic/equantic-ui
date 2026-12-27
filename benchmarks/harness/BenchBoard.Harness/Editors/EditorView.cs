namespace BenchBoard.Harness.Editors;

/// <summary>The lines an editor draws whole inside its box.</summary>
/// <param name="LineHeight">How tall one is, in pixels.</param>
/// <param name="Top">How far the first is from the top of the box, in pixels.</param>
/// <param name="Texts">The text of each, from the top.</param>
public sealed record EditorView(double LineHeight, double Top, IReadOnlyList<string> Texts);
