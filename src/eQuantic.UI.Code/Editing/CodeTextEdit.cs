namespace eQuantic.UI.Code;

/// <summary>
/// A replacement in a document (#1121), LSP's <c>TextEdit</c>: what a language service answers, and what a find's
/// replacement writes. Several are all in the coordinates of the document they were answered for, none moved by
/// another, and are written together as one undo step.
/// </summary>
/// <param name="Range">What is replaced. Empty, the text is inserted there.</param>
/// <param name="Text">What is written over it.</param>
public readonly record struct CodeTextEdit(CodeRange Range, string Text)
{
    /// <summary>
    /// <paramref name="edits"/> in the order of <paramref name="document"/>, or null when they cannot be written
    /// together: one stands outside the document, or two overlap. Two that only touch do not, and of several
    /// insertions at one place the order answered is the order written, as LSP has it.
    /// </summary>
    internal static IReadOnlyList<CodeTextEdit>? InOrder(IReadOnlyList<CodeTextEdit> edits, CodeDocument document)
    {
        // Sorted by index, which breaks a tie: JavaScript's sort is stable and .NET's is not.
        var order = new List<int>();
        for (var i = 0; i < edits.Count; i++) order.Add(i);
        order.Sort((a, b) =>
        {
            var start = edits[a].Range.Start.CompareTo(edits[b].Range.Start);
            if (start != 0) return start;
            var end = edits[a].Range.End.CompareTo(edits[b].Range.End);
            return end != 0 ? end : a.CompareTo(b);
        });
        var ordered = new List<CodeTextEdit>();
        foreach (var index in order)
        {
            var range = edits[index].Range;
            if (document.Clamp(range.Start) != range.Start || document.Clamp(range.End) != range.End) return null;
            if (ordered.Count > 0 && range.Start < ordered[^1].Range.End) return null;
            ordered.Add(edits[index]);
        }
        return ordered;
    }
}
