using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Code;

namespace eQuantic.UI.Sheet;

/// <summary>
/// The entry's completion (#989): the names the calculator the document holds NOW offers, asked at every request. A
/// calculator may be set on a document after its controller was made (a sheet loaded before its calculator arrived),
/// taken away, or replaced, and a provider bound to the calculator the controller was made with would keep offering
/// its names after it was gone and never offer the new one's. With no calculator, or one whose help is none, it offers
/// nothing.
/// </summary>
internal sealed class SheetEntryCompletion : ICodeCompletionProvider
{
    private readonly SheetDocument _document;

    public SheetEntryCompletion(SheetDocument document) => _document = document;

    public IReadOnlyList<char> TriggerCharacters =>
        _document.Calculator?.Assist is { } assist ? assist.Completion.TriggerCharacters : [];

    public Task<CodeCompletionList> CompleteAsync(CodeDocument document, CodePosition position,
        CodeCompletionContext context, CancellationToken cancellation) =>
        _document.Calculator?.Assist is { } assist
            ? assist.Completion.CompleteAsync(document, position, context, cancellation)
            : Task.FromResult(CodeCompletionList.Empty);

    public Task<CodeCompletionItem> ResolveAsync(CodeCompletionItem item, CancellationToken cancellation) =>
        _document.Calculator?.Assist is { } assist
            ? assist.Completion.ResolveAsync(item, cancellation)
            : Task.FromResult(item);
}
