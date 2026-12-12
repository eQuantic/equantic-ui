using eQuantic.UI.Code;

namespace eQuantic.UI.Sheet;

/// <summary>
/// One reference of a formula being edited, as the entry draws it (#989): where it stands in the text, the range it
/// names, and its tint, the same index for the same range and the indices in order of first appearance, so that the
/// reference and the range outlined on the grid are drawn in one colour.
/// </summary>
public readonly record struct SheetReferenceMark(CodeRange Span, SheetRange Range, int Tint);
