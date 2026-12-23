namespace eQuantic.UI.Code;

/// <summary>What an <see cref="ICodeFormattingProvider"/> is asked to format (#1122), LSP's
/// <c>DocumentFormattingParams</c> and <c>DocumentRangeFormattingParams</c> in one.</summary>
/// <param name="Document">The text, as it stands.</param>
/// <param name="Range">What of it to format, or null for the whole document.</param>
/// <param name="IndentWidth">How many columns one level of indentation is, as the editor's language has it.</param>
/// <param name="InsertSpaces">Whether the editor indents with spaces, or with tabs.</param>
public sealed record CodeFormattingRequest(CodeDocument Document, CodeRange? Range, int IndentWidth, bool InsertSpaces);
