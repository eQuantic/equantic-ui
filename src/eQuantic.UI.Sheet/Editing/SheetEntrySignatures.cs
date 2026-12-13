using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Code;

namespace eQuantic.UI.Sheet;

/// <summary>
/// The entry's hint of the call being typed (#989): the signature the calculator the document holds NOW gives, asked at
/// every request, for the reason <see cref="SheetEntryCompletion"/> asks for its names. With no calculator, or one whose
/// help is none, there is no call to explain.
/// </summary>
internal sealed class SheetEntrySignatures : ICodeSignatureProvider
{
    private readonly SheetDocument _document;

    public SheetEntrySignatures(SheetDocument document) => _document = document;

    public IReadOnlyList<char> TriggerCharacters =>
        _document.Calculator?.Assist is { } assist ? assist.Signatures.TriggerCharacters : [];

    public IReadOnlyList<char> RetriggerCharacters =>
        _document.Calculator?.Assist is { } assist ? assist.Signatures.RetriggerCharacters : [];

    public Task<CodeSignatureHelp?> SignatureHelpAsync(CodeDocument document, CodePosition position,
        CodeSignatureContext context, CancellationToken cancellation) =>
        _document.Calculator?.Assist is { } assist
            ? assist.Signatures.SignatureHelpAsync(document, position, context, cancellation)
            : Task.FromResult<CodeSignatureHelp?>(null);
}
