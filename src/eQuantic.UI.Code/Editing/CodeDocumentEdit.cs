namespace eQuantic.UI.Code;

/// <summary>
/// The edits a language service answers for one document (#1121), LSP's <c>TextDocumentEdit</c>. Those of the
/// document the editor shows have no <see cref="Document"/>, and the editor writes them. Those of another carry the
/// name its language service gives that document, as a <see cref="CodeLocation"/> does, and go to the app, which owns
/// its documents (<see cref="CodeEditorController.EditRequested"/>).
/// </summary>
public sealed record CodeDocumentEdit(IReadOnlyList<CodeTextEdit> Edits)
{
    /// <summary>The document the edits are in, as its language service names it, or null for the one the editor
    /// shows.</summary>
    public string? Document { get; init; }
}
