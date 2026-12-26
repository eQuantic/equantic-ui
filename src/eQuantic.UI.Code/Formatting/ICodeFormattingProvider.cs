using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// Formats code (#1122): LSP's <c>formatting</c> and <c>rangeFormatting</c>, or any formatter an app runs. Implemented by
/// the APP, and handed to the editor as its <c>FormattingProviders</c>, or to an editor of its own through
/// <see cref="CodeFormatting.Providers"/>.
/// </summary>
[NotAService]
public interface ICodeFormattingProvider
{
    /// <summary>
    /// The edits that format <paramref name="request"/>'s document, or the range of it that it names. Null says it is
    /// not this provider's to format (another language, a range where it formats only whole documents) and the next one is
    /// asked. None says it is formatted already. One edit with the whole text formatted again is a right answer: the
    /// editor writes only what differs. <paramref name="cancellation"/> is cancelled once the answer can no longer be
    /// written.
    /// </summary>
    Task<IReadOnlyList<CodeTextEdit>?> FormatAsync(CodeFormattingRequest request, CancellationToken cancellation);
}
