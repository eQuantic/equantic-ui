namespace eQuantic.UI.Code;

/// <summary>What a rename changes (#1121), LSP's <c>WorkspaceEdit</c>: the edits of each document, or why the new name
/// cannot be given.</summary>
/// <param name="Documents">The edits, by document. Those of the document the editor shows have no name.</param>
public sealed record CodeRenameEdits(IReadOnlyList<CodeDocumentEdit> Documents)
{
    /// <summary>Why the new name cannot be given, in the person's language, or null when it can.</summary>
    public string? Refusal { get; init; }

    /// <summary>The edits of the document the editor shows, and of no other.</summary>
    public static CodeRenameEdits Here(IReadOnlyList<CodeTextEdit> edits) => new([new CodeDocumentEdit(edits)]);

    /// <summary>The answer that the new name cannot be given, and why: it is taken, or it is no name.</summary>
    public static CodeRenameEdits Refused(string reason) => new([]) { Refusal = reason };
}
