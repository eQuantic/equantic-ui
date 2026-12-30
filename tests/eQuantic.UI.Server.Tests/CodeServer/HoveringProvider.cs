using eQuantic.UI.Code;

namespace eQuantic.UI.Server.Tests.CodeServer;

/// <summary>A provider of the questions about a whole text or a place in it, which answers with the text as the server had it.</summary>
internal sealed class HoveringProvider : ICodeHoverProvider, ICodeSignatureProvider, ICodeDefinitionProvider, ICodeReferenceProvider,
    ICodeSymbolProvider, ICodeFoldProvider
{
    /// <summary>What a name is said to be, or null for the line it is on.</summary>
    public string? Says { get; init; }

    public IReadOnlyList<char> SignatureTriggerCharacters => ['('];

    public IReadOnlyList<char> SignatureRetriggerCharacters => [','];

    public Task<CodeHover?> HoverAsync(CodeDocument document, CodePosition position, CancellationToken cancellation) =>
        Task.FromResult<CodeHover?>(new CodeHover(document.WordAt(position), Says ?? document.Line(position.Line)));

    public Task<CodeSignatureHelp?> SignatureHelpAsync(CodeDocument document, CodePosition position, CodeSignatureContext context,
        CancellationToken cancellation) =>
        Task.FromResult<CodeSignatureHelp?>(new CodeSignatureHelp([new CodeSignature($"Add(int a) {context.Trigger}")]));

    public Task<IReadOnlyList<CodeLocation>> DefinitionsAsync(CodeDocument document, CodePosition position, CodeDefinitionKind kind,
        CancellationToken cancellation) =>
        Task.FromResult<IReadOnlyList<CodeLocation>>([new CodeLocation(document.WordAt(position))]);

    public Task<IReadOnlyList<CodeLocation>> ReferencesAsync(CodeDocument document, CodePosition position, CancellationToken cancellation) =>
        Task.FromResult<IReadOnlyList<CodeLocation>>([new CodeLocation(document.WordAt(position)), new CodeLocation(new CodeRange(document.End))]);

    public Task<IReadOnlyList<CodeSymbol>> SymbolsAsync(CodeDocument document, CancellationToken cancellation) =>
        Task.FromResult<IReadOnlyList<CodeSymbol>>([new CodeSymbol(document.Line(0), CodeSymbolKind.Class, new CodeRange(new CodePosition(0, 0), document.End), document.WordAt(new CodePosition(0, 0)))]);

    public Task<IReadOnlyList<CodeFold>> FoldsAsync(CodeDocument document, CancellationToken cancellation) =>
        Task.FromResult<IReadOnlyList<CodeFold>>([new CodeFold(0, document.LineCount - 1)]);
}
