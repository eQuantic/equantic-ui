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
    private int _generation;
    // Waiting to ask, and asking.
    private bool _waiting;
    private CancellationTokenSource? _request;
    // What was edited since the question that is out was asked.
    private readonly List<CodeEdit> _since = [];

    internal CodeSemanticTokens(CodeEditorController editor)
    {
        _editor = editor;
        editor.Changed += Edited;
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
        Drop();
        if (Providers.Count > 0) Ask();
        else Show(null);
    }

    /// <summary>Takes an edit the document just took, before anybody is told of it, so the colours are always the
    /// text's.</summary>
    internal void Carry(CodeEdit edit)
    {
        _editor.Highlighter.Semantics?.Carry(edit);
        if (_request is not null) _since.Add(edit);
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
        // With a question out, the answer asks again for what was edited meanwhile.
        if (Providers.Count > 0 && _request is null && !_waiting) _ = Wait();
    }

    private void Drop()
    {
        _generation++;
        _waiting = false;
        ProviderRequest.Cancel(_request, Failed);
        _request = null;
        _since.Clear();
    }

    private void Show(CodeSemanticLayer? layer)
    {
        if (layer is null && _editor.Highlighter.Semantics is null) return;
        _editor.Highlighter.Semantics = layer;
        Changed?.Invoke();
    }

    private async Task Wait()
    {
        var generation = _generation;
        if (Delay > TimeSpan.Zero)
        {
            _waiting = true;
            await Task.Delay(Delay);
        }
        // Back where the editor lives: a timer ends the wait on a thread of its own, and the document and the providers
        // are the UI thread's.
        UiThread.Run(() =>
        {
            if (generation != _generation) return;
            _waiting = false;
            Ask();
        });
    }

    private void Ask()
    {
        var request = new CancellationTokenSource();
        _request = request;
        _since.Clear();
        _ = AskOne([.. Providers], 0, _editor.Document, _generation, failed: false, request.Token);
    }

    /// <summary>Asks the provider at <paramref name="at"/> about <paramref name="document"/>, and the one after it when
    /// that one has nothing to say. <paramref name="failed"/> says that one before it threw.</summary>
    private async Task AskOne(IReadOnlyList<ICodeSemanticTokenProvider> providers, int at, CodeDocument document,
        int generation, bool failed, CancellationToken cancellation)
    {
        IReadOnlyList<CodeSemanticToken>? answer = null;
        try
        {
            answer = await providers[at].TokensAsync(document, cancellation);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            return;
        }
        catch (Exception error)
        {
            failed = true;
            UiThread.Run(() => Failed?.Invoke(error));
        }
        UiThread.Run(() =>
        {
            if (generation != _generation) return;
            if (answer is null && at + 1 < providers.Count)
            {
                _ = AskOne(providers, at + 1, document, generation, failed, cancellation);
                return;
            }
            Answered(answer, document, failed);
        });
    }

    private void Answered(IReadOnlyList<CodeSemanticToken>? answer, CodeDocument document, bool failed)
    {
        _request = null;
        var edited = _since.Count > 0;
        if (answer is not null)
        {
            var layer = new CodeSemanticLayer(answer, document);
            foreach (var edit in _since) layer.Carry(edit);
            Show(layer);
        }
        else if (!failed)
        {
            // Every provider says the document is not its own.
            Show(null);
        }
        _since.Clear();
        if (edited && _request is null && !_waiting) _ = Wait();
    }
}
