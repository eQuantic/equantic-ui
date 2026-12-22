namespace eQuantic.UI.Code;

/// <summary>
/// The places of the name at the caret of ONE editor (#1121): who answers them, when they are asked and what they
/// are, for the editor to wash. A session of the plan's fifth section, driven by keys and methods in a test with no
/// screen.
/// <para>
/// They are asked once the caret, moved by itself, has rested on a name for <see cref="Delay"/>. An edit drops them,
/// since they are a reader's and not a writer's, and they come back when the caret next moves. A caret that goes from
/// one place shown to another asks nothing: it is the same name.
/// </para>
/// <para>
/// The providers are asked one at a time, in the order the app gave them, and the first that answers is taken. Two
/// services answering for one name would wash it twice, and could disagree on what is written. After them the text is
/// asked (<see cref="CodeWordOccurrenceProvider"/>).
/// </para>
/// </summary>
public sealed class CodeOccurrences
{
    private readonly CodeEditorController _editor;
    private readonly CodeWordOccurrenceProvider _text = new();
    private IReadOnlyList<CodeOccurrence> _items = [];
    // The name what shows, or what is asked, is about, and null when nothing is.
    private CodeRange? _name;
    // The document the caret last moved in. A document is immutable, so another reference is an edit.
    private CodeDocument _seen;
    private bool _enabled;
    private int _generation;
    private CancellationTokenSource? _request;

    internal CodeOccurrences(CodeEditorController editor)
    {
        _editor = editor;
        _seen = editor.Document;
        editor.Changed += Edited;
        editor.SelectionChanged += Selected;
    }

    /// <summary>The language services this editor asks. None to begin with, and with none the text answers.</summary>
    public IList<ICodeOccurrenceProvider> Providers { get; } = [];

    /// <summary>
    /// Whether the host washes them: false to begin with. A controller is also a diff's side and a cell being edited,
    /// which draw none, and nothing is asked for them. The ready-made <c>CodeEditor</c> turns it on, and an app that
    /// draws an editor of its own does so too.
    /// </summary>
    public bool Enabled
    {
        get => _enabled;
        set
        {
            if (_enabled == value) return;
            _enabled = value;
            if (!value) Drop();
        }
    }

    /// <summary>How long the caret has to rest on a name before its places are asked. VS Code's own pause.</summary>
    public TimeSpan Delay { get; set; } = TimeSpan.FromMilliseconds(50);

    /// <summary>The places of the name at the caret, in document order, none over another. Empty when none are
    /// shown.</summary>
    public IReadOnlyList<CodeOccurrence> Items => _items;

    /// <summary>Raised when <see cref="Items"/> changes.</summary>
    public event Action? Changed;

    /// <summary>Raised when a provider throws, with what it threw. It counts as having nothing to say, so the next one
    /// is asked.</summary>
    public event Action<Exception>? Failed;

    /// <summary>Asks again about the name shown or being asked about, now, without waiting for the caret to rest: when
    /// the providers change, or one of them learned more. What shows stays until the answer. Asks nothing when no name
    /// is.</summary>
    public void Check()
    {
        if (_name is { } name) _ = Ask(name, wait: false);
    }

    /// <summary>The text changed: what was found is where it no longer is.</summary>
    private void Edited(CodeChange change)
    {
        // A document opened moves no caret, and the caret's next move is a reader's.
        if (change.Replaced) _seen = _editor.Document;
        Drop();
    }

    /// <summary>The selection moved: with an edit, by somebody writing, and with none, by somebody reading.</summary>
    private void Selected(CodeRange selection)
    {
        var written = _editor.Document != _seen;
        _seen = _editor.Document;
        if (!_enabled) return;
        if (written || NameOf(selection) is not { } name)
        {
            Drop();
            return;
        }
        if ((_name is { } asked && asked == name) || IsShown(name)) return;
        Drop();
        _ = Ask(name, wait: true);
    }

    /// <summary>The name <paramref name="selection"/> is on or in, or null when it is on none or goes past one.</summary>
    private CodeRange? NameOf(CodeRange selection) =>
        _editor.Document.NameAt(selection.Start) is { } name && name.Start <= selection.Start && selection.End <= name.End
            ? name
            : null;

    /// <summary>Whether <paramref name="name"/> stands in one of the places shown.</summary>
    private bool IsShown(CodeRange name)
    {
        foreach (var item in _items)
            if (item.Range.Start <= name.Start && name.End <= item.Range.End) return true;
        return false;
    }

    /// <summary>Takes away what shows, and drops what is being asked.</summary>
    private void Drop()
    {
        _generation++;
        ProviderRequest.Cancel(_request, Failed);
        _request = null;
        _name = null;
        Show([]);
    }

    private void Show(IReadOnlyList<CodeOccurrence> items)
    {
        if (items.Count == 0 && _items.Count == 0) return;
        _items = items;
        Changed?.Invoke();
    }

    /// <summary>Asks about <paramref name="name"/>, after the pause when <paramref name="wait"/> says so. Whatever was
    /// waiting or out is cancelled first, and an answer is applied only while its generation is the latest.</summary>
    private async Task Ask(CodeRange name, bool wait)
    {
        var generation = ++_generation;
        ProviderRequest.Cancel(_request, Failed);
        var request = new CancellationTokenSource();
        _request = request;
        _name = name;
        if (wait && Delay > TimeSpan.Zero)
        {
            try
            {
                await Task.Delay(Delay, request.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
        // Back where the editor lives: a timer ends the wait on a thread of its own, and the document and the
        // providers are the UI thread's.
        UiThread.Run(() =>
        {
            if (generation != _generation) return;
            _ = AskOne([.. Providers, _text], 0, name, generation, request.Token);
        });
    }

    /// <summary>Asks the provider at <paramref name="at"/>, and the one after it when that one has nothing to say. The
    /// last is the text, which always answers.</summary>
    private async Task AskOne(IReadOnlyList<ICodeOccurrenceProvider> providers, int at, CodeRange name, int generation,
        CancellationToken cancellation)
    {
        var document = _editor.Document;
        IReadOnlyList<CodeOccurrence>? answer = null;
        try
        {
            answer = await providers[at].OccurrencesAsync(document, name.Start, cancellation);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            return;
        }
        catch (Exception error)
        {
            UiThread.Run(() => Failed?.Invoke(error));
        }
        UiThread.Run(() =>
        {
            if (generation != _generation) return;
            if (answer is null && at + 1 < providers.Count)
            {
                _ = AskOne(providers, at + 1, name, generation, cancellation);
                return;
            }
            _request = null;
            Show(InOrder(answer ?? [], document));
        });
    }

    /// <summary><paramref name="answer"/> in document order, with the places that are none left out: one of no width,
    /// one outside <paramref name="document"/>, and one over the place before it.</summary>
    private static List<CodeOccurrence> InOrder(IReadOnlyList<CodeOccurrence> answer, CodeDocument document)
    {
        var sorted = new List<CodeOccurrence>(answer);
        // Of two that start together one is left out: the shorter is kept, and of two on one place the one that writes.
        sorted.Sort((a, b) =>
        {
            var start = a.Range.Start.CompareTo(b.Range.Start);
            if (start != 0) return start;
            var end = a.Range.End.CompareTo(b.Range.End);
            return end != 0 ? end : ((int)b.Kind).CompareTo((int)a.Kind);
        });
        var ordered = new List<CodeOccurrence>();
        foreach (var item in sorted)
        {
            var range = item.Range;
            if (range.IsEmpty || document.Clamp(range.Start) != range.Start || document.Clamp(range.End) != range.End) continue;
            if (ordered.Count > 0 && range.Start < ordered[^1].Range.End) continue;
            ordered.Add(item);
        }
        return ordered;
    }
}
