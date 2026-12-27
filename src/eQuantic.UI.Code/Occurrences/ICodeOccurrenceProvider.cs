using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// Where the name at a position stands in its document (#1121): LSP's <c>textDocument/documentHighlight</c>. The
/// editor asks once the caret has rested on a name, and washes what it answers. An answer that comes after the caret
/// left the name, or after the text changed, is dropped.
/// </summary>
[NotAService]
public interface ICodeOccurrenceProvider
{
    /// <summary>
    /// Every place in <paramref name="document"/> of the name that starts at <paramref name="position"/>, itself
    /// among them. Empty when it is a name with nothing to show, a keyword. Null when this provider has nothing to
    /// say about it, and the next one is asked, or the text when it was the last.
    /// </summary>
    Task<IReadOnlyList<CodeOccurrence>?> OccurrencesAsync(CodeDocument document, CodePosition position,
        CancellationToken cancellation);
}
