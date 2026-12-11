using eQuantic.UI.Code;

namespace eQuantic.UI.Sheet;

/// <summary>
/// What the entry needs to edit an input a calculator claims (#989), which the calculator offers through
/// <see cref="ISheetCalculator.Assist"/>: the language the entry's text is drawn in, the completion of the names
/// the calculator knows and the hint of the argument being typed, the references the text holds for the entry to
/// colour and the grid to outline, where a reference pointed on the grid may go, the cycle of a reference's anchors,
/// and the two directions between the form the cell stores and the form the person types.
/// </summary>
public interface ISheetEntryAssist
{
    /// <summary>The tokens of a claimed input: its functions, references, numbers, texts, errors and operators.</summary>
    ICodeLanguage Language { get; }

    /// <summary>The names the calculator knows, as the entry's completion.</summary>
    ICodeCompletionProvider Completion { get; }

    /// <summary>The parameters of the function being called, with the one the caret is in marked.</summary>
    ICodeSignatureProvider Signatures { get; }

    /// <summary>Each reference of <paramref name="text"/> typed into <paramref name="cell"/>, in order.</summary>
    IReadOnlyList<SheetReferenceMark> References(string text, CellRef cell);

    /// <summary>Where a reference pointed on the grid goes when the caret stands at <paramref name="offset"/> of
    /// <paramref name="text"/>, or null when the caret is not where an operand may start.</summary>
    CodeRange? ReferenceSlot(string text, int offset);

    /// <summary>F4: the reference at or before <paramref name="offset"/> from relative to absolute, to an anchored row,
    /// to an anchored column and back, answered with the caret's new place.</summary>
    (string Text, int Caret) CycleAnchor(string text, int offset);

    /// <summary>What the cell stores, <paramref name="input"/>, as the person reads it in the culture.</summary>
    string Display(string input);

    /// <summary>What the cell stores for what the person <paramref name="typed"/> in the culture.</summary>
    string Store(string typed);
}
