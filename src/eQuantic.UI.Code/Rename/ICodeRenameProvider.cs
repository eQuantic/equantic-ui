using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// Renames what stands at a position (#1121): LSP's <c>textDocument/prepareRename</c> and
/// <c>textDocument/rename</c>. The editor asks the first when the person presses F2, and the second with the name
/// they gave. An answer that comes after the caret left the name, or after the text changed, is dropped.
/// </summary>
[NotAService]
public interface ICodeRenameProvider
{
    /// <summary>Where the name at <paramref name="position"/> stands, or why it cannot be renamed. Null when this
    /// provider has nothing to say, which leaves it to the next one, and to the word at the caret after the
    /// last.</summary>
    Task<CodeRenameTarget?> PrepareAsync(CodeDocument document, CodePosition position, CancellationToken cancellation);

    /// <summary>What giving what stands at <paramref name="position"/> the name <paramref name="newName"/> changes, in
    /// every document, each edit in the coordinates of its document as it is. Null when this provider has nothing to
    /// say, which leaves it to the next one.</summary>
    Task<CodeRenameEdits?> RenameAsync(CodeDocument document, CodePosition position, string newName,
        CancellationToken cancellation);
}
