using BenchBoard.Harness.Reporting.Published;

namespace BenchBoard.Harness.Editors.Reporting;

/// <summary>One editor's figure in a row, and whether it is the row's least.</summary>
/// <param name="Least">True for the least figure as a reader sees it, and for each that ties with it, unless the three do.</param>
public sealed record EditorFigure(string Editor, Figure Value, bool Least);
