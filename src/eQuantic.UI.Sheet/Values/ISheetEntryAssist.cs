using eQuantic.UI.Code;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Sheet;

/// <summary>
/// What the entry needs to edit an input a calculator claims (#989), which the calculator offers through
/// <see cref="ISheetCalculator.Assist"/>: the completion of the names the calculator knows and the hint of the argument
/// being typed, the references the text holds for the entry to colour and the grid to outline, where a reference
/// pointed on the grid may go, and the cycle of a reference's anchors. It reads the entry as the person types it, in
/// the culture's form, and answers for any text, a formula not yet whole included; for a text the calculator does not
/// claim it answers nothing.
/// </summary>
[NotAService]
public interface ISheetEntryAssist
{
    /// <summary>The names the calculator knows, as the entry's completion.</summary>
    ICodeCompletionProvider Completion { get; }

    /// <summary>The parameters of the function being called, with the one the caret is in marked.</summary>
    ICodeSignatureProvider Signatures { get; }

    /// <summary>Each reference of <paramref name="text"/> that names cells of the sheet, in order: where it stands in
    /// the text, the range it names, and its tint, the same for the same range whatever its anchors, in order of first
    /// appearance.</summary>
    IReadOnlyList<SheetReferenceMark> References(string text);

    /// <summary>Where a reference pointed on the grid goes when the caret stands at <paramref name="caret"/> of
    /// <paramref name="text"/>, or null when the caret is not where an operand may start.</summary>
    CodeRange? ReferenceSlot(string text, CodePosition caret);

    /// <summary>Where the name of the innermost call around <paramref name="caret"/> starts in <paramref name="text"/>,
    /// the call the hint explains, which a view stands the hint under; null outside a call.</summary>
    CodePosition? CallStart(string text, CodePosition caret);

    /// <summary>F4: each cell reference <paramref name="selection"/> touches, or the one the caret is in or stands right
    /// after when it is empty, from relative to absolute, to an anchored row, to an anchored column and back, each taking
    /// the state that follows the first one's; answered with the text and the references it changed selected.</summary>
    (string Text, CodeRange Selection) CycleAnchor(string text, CodeRange selection);
}
