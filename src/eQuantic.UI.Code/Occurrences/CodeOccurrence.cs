namespace eQuantic.UI.Code;

/// <summary>One place in the document where the name at the caret stands (#1121), LSP's <c>DocumentHighlight</c>.</summary>
/// <param name="Range">Where it stands.</param>
/// <param name="Kind">What the code does with it there. A place written is washed apart from the others.</param>
public readonly record struct CodeOccurrence(CodeRange Range, CodeOccurrenceKind Kind = CodeOccurrenceKind.Text);
