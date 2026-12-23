namespace eQuantic.UI.Code;

/// <summary>
/// The colours a language service gives ONE editor's names (#1123): who answers them, when they are asked, and how they
/// are kept between two answers. They are drawn with the grammar's, by <see cref="CodeHighlighter.TokensFor"/>, so
/// whatever draws the document has them.
/// <para>
/// The providers are asked when a document opens, and once an edit has waited <see cref="Delay"/>, however much more is
/// typed meanwhile, as VS Code does. What was answered before stays and moves with the text until the next answer, and an
/// answer about a text edited since is moved through those edits, so nothing goes back to the grammar's colours while
/// somebody types.
/// </para>
/// <para>
/// They are asked one at a time, in the order the app gave them, and the first that answers is taken: a name has one
/// colour, and two services could disagree on it.
/// </para>
/// </summary>
public sealed class CodeSemanticTokens
{
    private readonly CodeEditorController _editor;
    private readonly ProviderQuestion _question;
    // What was edited since the question that is out was asked.
    private readonly List<CodeEdit> _since = [];

    internal CodeSemanticTokens(CodeEditorController editor)
    {
        _editor = editor;
        _question = new ProviderQuestion(error => Failed?.Invoke(error));
        editor.Changed += Edited;
        // What was said was said in the language before.
        editor.Highlighter.LanguageChanged += Check;
    }

    /// <summary>The language services this editor asks. None to begin with, and with none the grammar's colours are the
    /// only ones.</summary>
    public IList<ICodeSemanticTokenProvider> Providers { get; } = [];

    /// <summary>How long an edit waits for the ones after it before the providers are asked about them all. VS Code's own
    /// pause.</summary>
    public TimeSpan Delay { get; set; } = TimeSpan.FromMilliseconds(300);

    /// <summary>Raised when an answer changes the colours.</summary>
    public event Action? Changed;

    /// <summary>Raised when a provider throws, with what it threw. The next one is asked, and when none answers the colours
    /// stay as they were.</summary>
    public event Action<Exception>? Failed;

    /// <summary>Asks the providers now, and drops the question that is out: when they change, or one of them learned more
    /// about the text there is. What shows stays until the answer.</summary>
    public void Check()
    {
        _question.Drop();
        if (Providers.Count > 0) _question.Start(TimeSpan.Zero, Ask);
        else Show(null);
    }

    /// <summary>Takes an edit the document just took, before anybody is told of it, so the colours are always the
    /// text's.</summary>
    internal void Carry(CodeEdit edit)
    {
        _editor.Highlighter.Semantics?.Carry(edit);
        if (_question.IsOut) _since.Add(edit);
    }

    private void Edited(CodeChange change)
    {
        if (change.Replaced)
        {
            // Another document: nothing that was said is about it.
            _editor.Highlighter.Semantics = null;
            Check();
            return;
        }
        // One that waits is asked about this edit too, and the answer of one that is out asks again for it.
        if (Providers.Count > 0 && !_question.IsOut) _question.Start(Delay, Ask);
    }

    private void Show(CodeSemanticLayer? layer)
    {
        if (layer is null && _editor.Highlighter.Semantics is null) return;
        _editor.Highlighter.Semantics = layer;
        Changed?.Invoke();
    }

    /// <summary>Asks the providers about the document as it is, one at a time until one answers.</summary>
    private void Ask(int number)
    {
        var document = _editor.Document;
        _since.Clear();
        _question.First<ICodeSemanticTokenProvider, IReadOnlyList<CodeSemanticToken>>(number, [.. Providers],
            (provider, cancellation) => provider.TokensAsync(document, cancellation), (answer, _) => Answered(answer, document));
    }

    private void Answered(IReadOnlyList<CodeSemanticToken>? answer, CodeDocument document)
    {
        _question.Over();
        var edited = _since.Count > 0;
        CodeSemanticLayer? layer = null;
        if (answer is not null)
        {
            layer = new CodeSemanticLayer(answer, document);
            foreach (var edit in _since) layer.Carry(edit);
        }
        // Taken before anybody hears of the colours: who hears may ask again and edit, and those edits are the next
        // question's.
        _since.Clear();
        // With no answer and no failure every provider says the document is not its own.
        if (layer is not null || !_question.Threw) Show(layer);
        if (edited && !_question.IsOut) _question.Start(Delay, Ask);
    }
}
