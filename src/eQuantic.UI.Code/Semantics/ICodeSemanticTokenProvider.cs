using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// A language service that says what the names of a document are (#1123), LSP's <c>semanticTokens</c>, for the editor to
/// colour what a grammar cannot tell apart: a type from a method from a parameter. It is asked once the document opens
/// and again after it is edited, and what it answers is drawn over the grammar's colours, which every place it says
/// nothing about keeps.
/// </summary>
[NotAService]
public interface ICodeSemanticTokenProvider
{
    /// <summary>
    /// What the names of <paramref name="document"/> are, in any order. A token over lines colours each of them, and of
    /// two that overlap the one that starts first is drawn. Null says the document is not this provider's, and the next
    /// one is asked. An empty answer says there is nothing to colour, and is taken.
    /// </summary>
    Task<IReadOnlyList<CodeSemanticToken>?> TokensAsync(CodeDocument document, CancellationToken cancellation);
}
