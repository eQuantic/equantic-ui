using eQuantic.UI.Primitives;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Completion;
using Microsoft.CodeAnalysis.Text;

namespace eQuantic.UI.Code.CSharp;

/// <summary>
/// One file of a <see cref="CSharpProject"/>, which is what an editor asks: it completes the C# of the text the editor holds, with
/// the types of the whole project.
/// <para>
/// Each question carries the editor's text, so an app has nothing to keep up to date for the file being typed in. A file open in
/// ANOTHER editor is as its last question left it: an app with two of them sets <see cref="Document"/> when its text changes.
/// </para>
/// </summary>
[ServerOnly]
public sealed class CSharpFile : ICodeCompletionProvider, ICodeHoverProvider, ICodeSignatureProvider, ICodeDefinitionProvider,
    ICodeReferenceProvider, ICodeSymbolProvider, ICodeFoldProvider
{
    private readonly CSharpProject _project;
    private readonly CompletionQuestions _completion;
    private volatile CodeDocument _document = CodeDocument.Empty;
    // What the project holds of the file: the document its text was made from, and that text.
    private CodeDocument _read = CodeDocument.Empty;
    private SourceText _text = SourceText.From("");

    internal CSharpFile(CSharpProject project, string path, DocumentId id)
    {
        _project = project;
        _completion = new CompletionQuestions(this);
        Path = path;
        Id = id;
    }

    /// <summary>The name the project knows the file by.</summary>
    public string Path { get; }

    /// <summary>The text the rest of the project sees of this file: the one it was last asked with, or set to.</summary>
    public CodeDocument Document
    {
        get => _document;
        set => _document = value;
    }

    internal DocumentId Id { get; }

    /// <inheritdoc />
    public IReadOnlyList<char> TriggerCharacters => CompletionQuestions.Characters;

    /// <inheritdoc />
    public Task<CodeCompletionList> CompleteAsync(CodeDocument document, CodePosition position, CodeCompletionContext context,
        CancellationToken cancellation)
    {
        // Here, where questions come in the order the text was typed, and not on the pool, where one can pass another.
        Document = document;
        return Task.Run(() => _completion.CompleteAsync(document, position, context, cancellation), cancellation);
    }

    /// <inheritdoc />
    public Task<CodeCompletionItem> ResolveAsync(CodeCompletionItem item, CancellationToken cancellation) =>
        Task.Run(() => _completion.ResolveAsync(item, cancellation), cancellation);

    /// <inheritdoc />
    public Task<CodeHover?> HoverAsync(CodeDocument document, CodePosition position, CancellationToken cancellation) =>
        AskAsync(document, read => HoverAnswer.OfAsync(read, document, DocumentChange.Touched(document, position), cancellation), cancellation);

    /// <summary>The characters that open a list of arguments, or of type arguments.</summary>
    public IReadOnlyList<char> SignatureTriggerCharacters => ['(', '[', '<'];

    /// <summary>A comma, and the end of a list, after which the caret is in the call around it.</summary>
    public IReadOnlyList<char> SignatureRetriggerCharacters => [',', ')', ']', '>'];

    /// <inheritdoc />
    public Task<CodeSignatureHelp?> SignatureHelpAsync(CodeDocument document, CodePosition position, CodeSignatureContext context,
        CancellationToken cancellation) =>
        AskAsync(document, read => SignatureAnswer.OfAsync(read, document.OffsetOf(position), cancellation), cancellation);

    /// <inheritdoc />
    public Task<IReadOnlyList<CodeLocation>> DefinitionsAsync(CodeDocument document, CodePosition position, CodeDefinitionKind kind,
        CancellationToken cancellation) =>
        AskAsync(document, read => SymbolPlaces.DefinitionsAsync(read, DocumentChange.Touched(document, position), kind, cancellation), cancellation);

    /// <inheritdoc />
    public Task<IReadOnlyList<CodeLocation>> ReferencesAsync(CodeDocument document, CodePosition position, CancellationToken cancellation) =>
        AskAsync(document, read => SymbolPlaces.ReferencesAsync(read, DocumentChange.Touched(document, position), cancellation), cancellation);

    /// <inheritdoc />
    public Task<IReadOnlyList<CodeSymbol>> SymbolsAsync(CodeDocument document, CancellationToken cancellation) =>
        ReadSyntaxAsync(document, (root, lines) => new DocumentOutline(lines).Of(root), cancellation);

    /// <inheritdoc />
    public Task<IReadOnlyList<CodeFold>> FoldsAsync(CodeDocument document, CancellationToken cancellation) =>
        ReadSyntaxAsync(document, (root, lines) => new DocumentFolds(document, lines).Of(root), cancellation);

    private Task<T> AskAsync<T>(CodeDocument document, Func<Document, Task<T>> answer, CancellationToken cancellation)
    {
        // Here, where questions come in the order the text was typed, and not on the pool, where one can pass another.
        Document = document;
        return Task.Run(async () => await answer(await ReadAsync(document, cancellation).ConfigureAwait(false)).ConfigureAwait(false), cancellation);
    }

    private Task<T> ReadSyntaxAsync<T>(CodeDocument document, Func<SyntaxNode, TextLines, T> answer, CancellationToken cancellation) =>
        AskAsync(document, async read =>
        {
            var root = await read.GetSyntaxRootAsync(cancellation).ConfigureAwait(false);
            return answer(root!, new TextLines(await read.GetTextAsync(cancellation).ConfigureAwait(false)));
        }, cancellation);

    /// <summary>This file as <paramref name="document"/>, in its project.</summary>
    internal Task<Document> ReadAsync(CodeDocument document, CancellationToken cancellation) =>
        _project.ReadAsync(this, document, cancellation);

    /// <summary>Asks what an editor will ask first, for nobody: the project is read, its references are bound, and the services
    /// that answer have run once.</summary>
    internal async Task WarmAsync()
    {
        var document = await ReadAsync(_document, CancellationToken.None).ConfigureAwait(false);
        await CompletionService.GetService(document)!.GetCompletionsAsync(document, 0).ConfigureAwait(false);
    }

    /// <summary><paramref name="read"/>, this file as the project holds it, as <paramref name="document"/>. Called with the
    /// project's lock held.</summary>
    internal Document As(Document read, CodeDocument document) =>
        ReferenceEquals(document, _read) ? read : read.WithText(DocumentChange.Apply(_text, _read, document));

    /// <summary><paramref name="solution"/> with this file as <see cref="Document"/> says it, added to
    /// <paramref name="project"/> when it is not in it. Called with the project's lock held.</summary>
    internal Solution Bring(Solution solution, ProjectId project)
    {
        var document = _document;
        if (!ReferenceEquals(document, _read))
        {
            _text = DocumentChange.Apply(_text, _read, document);
            _read = document;
        }
        else if (solution.ContainsDocument(Id)) return solution;
        return solution.ContainsDocument(Id)
            ? solution.WithDocumentText(Id, _text)
            : solution.AddDocument(Id, System.IO.Path.GetFileName(Path), _text, filePath: Path);
    }
}
