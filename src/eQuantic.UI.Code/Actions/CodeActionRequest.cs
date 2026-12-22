namespace eQuantic.UI.Code;

/// <summary>What an <see cref="ICodeActionProvider"/> is asked about (#1122), LSP's <c>CodeActionParams</c>.</summary>
/// <param name="Document">The text, as it stands.</param>
/// <param name="Range">The selection, or the caret when nothing is selected.</param>
/// <param name="Problems">The problems that stand there, the worst first.</param>
/// <param name="Trigger">Why it is asked.</param>
public sealed record CodeActionRequest(CodeDocument Document, CodeRange Range, IReadOnlyList<CodeDiagnostic> Problems,
    CodeActionTrigger Trigger);
