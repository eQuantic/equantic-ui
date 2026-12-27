namespace eQuantic.UI.Code;

/// <summary>
/// Something a language service offers to do at the caret (#1122), LSP's <c>CodeAction</c>: a problem fixed, code taken
/// out into a method. It is a set of edits, and may be something of the app's to run besides.
/// </summary>
/// <param name="Title">What it does, as the list says it.</param>
public sealed record CodeAction(string Title)
{
    /// <summary>What it does, which is where it is listed.</summary>
    public CodeActionKind Kind { get; init; } = CodeActionKind.Other;

    /// <summary>Whether it is what the person most likely wants among those of its kind: it is listed first.</summary>
    public bool IsPreferred { get; init; }

    /// <summary>Why it cannot run where it was asked for, which the list says beside it, dimmed. Null when it can.</summary>
    public string? DisabledReason { get; init; }

    /// <summary>
    /// What it writes, by document. Those of the editor's are one undo step, and those of others go to the app
    /// (<see cref="CodeEditorController.EditRequested"/>). A provider may leave them for
    /// <see cref="ICodeActionProvider.ResolveActionAsync"/>, which is asked when the action is chosen.
    /// </summary>
    public IReadOnlyList<CodeDocumentEdit> Edits { get; init; } = [];

    /// <summary>What the app does when it is chosen, once its edits are written: a file created, a server's own command
    /// sent back to it. It is not run when the edits could not be written.</summary>
    public Action? Run { get; init; }

    /// <summary>What its provider keeps with it to complete it later, LSP's <c>data</c>. The editor reads nothing of
    /// it.</summary>
    public object? Data { get; init; }
}
