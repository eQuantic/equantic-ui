namespace eQuantic.UI.Code;

/// <summary>
/// The edits a language service answered for several documents (#1121), told apart and ready to be written: those of
/// the editor's own document in its order, and those of the others, which are the app's. What a rename and a code
/// action write (<see cref="CodeEditorController.Write"/>).
/// </summary>
internal sealed class CodeEditSet
{
    private CodeEditSet(IReadOnlyList<CodeTextEdit> here, IReadOnlyList<CodeDocumentEdit> elsewhere)
    {
        Here = here;
        Elsewhere = elsewhere;
    }

    /// <summary>The edits of the editor's document, in its order, none over another.</summary>
    internal IReadOnlyList<CodeTextEdit> Here { get; }

    /// <summary>The edits of other documents, each of which has some.</summary>
    internal IReadOnlyList<CodeDocumentEdit> Elsewhere { get; }

    /// <summary><paramref name="documents"/> told apart, or null when those of <paramref name="document"/> cannot be
    /// written together: half of what was asked is worse than none, and the person cannot see which half.</summary>
    internal static CodeEditSet? Of(IReadOnlyList<CodeDocumentEdit> documents, CodeDocument document)
    {
        var here = new List<CodeTextEdit>();
        var elsewhere = new List<CodeDocumentEdit>();
        foreach (var edits in documents)
        {
            if (edits.Document is null) here.AddRange(edits.Edits);
            else if (edits.Edits.Count > 0) elsewhere.Add(edits);
        }
        return CodeTextEdit.InOrder(here, document) is { } ordered ? new CodeEditSet(ordered, elsewhere) : null;
    }
}
