namespace eQuantic.UI.Code;

/// <summary>
/// The formatting of ONE editor (#1122): ⇧⌥F formats the document and ⌘K ⌘F the selection, as one undo step, with what
/// the providers answer. A session, as the rename is, and one that draws nothing: any host that is handed a provider has
/// it, and an app that formats as it saves calls <see cref="Format"/> first.
/// <para>
/// The providers are asked one at a time, in the order the app gave them, and the first that answers is taken: two
/// formatters would undo each other. Only what differs is written (<see cref="CodeNarrowing"/>), so the carets stay on
/// their text when a formatter answers the whole of it again.
/// </para>
/// </summary>
public sealed class CodeFormatting
{
    private readonly CodeEditorController _editor;
    private CancellationTokenSource? _request;

    internal CodeFormatting(CodeEditorController editor)
    {
        _editor = editor;
        // What is out is about a text that is no longer there.
        editor.Changed += _ => Drop();
    }

    /// <summary>The formatters this editor asks. None to begin with, and with none ⇧⌥F and ⌘K ⌘F are the app's.</summary>
    public IList<ICodeFormattingProvider> Providers { get; } = [];

    /// <summary>Whether a formatter has been asked and has not answered.</summary>
    public bool IsFormatting => _request is not null;

    /// <summary>Raised when <see cref="IsFormatting"/> changes.</summary>
    public event Action? Changed;

    /// <summary>Raised when a provider throws, with what it threw, and when one answers edits that cannot be written
    /// together. The first counts as having nothing to say, and the second writes nothing.</summary>
    public event Action<Exception>? Failed;

    /// <summary>Whether there is somebody to ask and a text to write.</summary>
    internal bool CanFormat => !_editor.ReadOnly && Providers.Count > 0;

    /// <summary>Formats the whole document (⇧⌥F). False, asking nothing, in a read-only editor and with no
    /// provider.</summary>
    public bool Format() => Start([null]);

    /// <summary>Formats every selection, and the line of a caret with nothing selected (⌘K ⌘F), as one undo step. False,
    /// asking nothing, in a read-only editor and with no provider.</summary>
    public bool FormatSelection() => Start(Selected());

    private bool Start(IReadOnlyList<CodeRange?> ranges)
    {
        if (!CanFormat) return false;
        // What an input method is still composing goes before the document is asked about.
        if (_editor.Composition is not null) _editor.SetComposition("");
        Drop();
        var request = new CancellationTokenSource();
        _request = request;
        Changed?.Invoke();
        _ = Ask([.. Providers], ranges, 0, 0, [], request);
        return true;
    }

    /// <summary>What the carets have selected, in document order, a line where one has nothing, and one range for those
    /// that meet.</summary>
    private List<CodeRange?> Selected()
    {
        var ranges = new List<CodeRange>();
        foreach (var selection in _editor.Selections)
        {
            var line = selection.Focus.Line;
            ranges.Add(selection.IsEmpty
                ? new CodeRange(new CodePosition(line, 0), new CodePosition(line, _editor.Document.Line(line).Length))
                : new CodeRange(selection.Start, selection.End));
        }
        ranges.Sort((a, b) => a.Start.CompareTo(b.Start));
        var apart = new List<CodeRange?>();
        CodeRange? last = null;
        foreach (var range in ranges)
        {
            if (last is { } before && range.Start <= before.End)
            {
                last = new CodeRange(before.Start, range.End > before.End ? range.End : before.End);
                apart[^1] = last;
                continue;
            }
            last = range;
            apart.Add(range);
        }
        return apart;
    }

    /// <summary>Asks the provider at <paramref name="by"/> to format the range at <paramref name="at"/>, and the one after
    /// it when that one says it is not its own. After the last range, what they answered is written.</summary>
    private async Task Ask(IReadOnlyList<ICodeFormattingProvider> providers, IReadOnlyList<CodeRange?> ranges, int at,
        int by, List<CodeTextEdit> edits, CancellationTokenSource request)
    {
        var rules = _editor.Rules;
        IReadOnlyList<CodeTextEdit>? answer = null;
        try
        {
            answer = await providers[by].FormatAsync(
                new CodeFormattingRequest(_editor.Document, ranges[at], rules.IndentWidth, rules.InsertSpaces), request.Token);
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested)
        {
            return;
        }
        catch (Exception error)
        {
            UiThread.Run(() => Failed?.Invoke(error));
        }
        UiThread.Run(() =>
        {
            if (!ReferenceEquals(_request, request)) return;
            if (answer is null && by + 1 < providers.Count)
            {
                _ = Ask(providers, ranges, at, by + 1, edits, request);
                return;
            }
            if (answer is not null) edits.AddRange(answer);
            if (at + 1 < ranges.Count) _ = Ask(providers, ranges, at + 1, 0, edits, request);
            else Write(edits);
        });
    }

    /// <summary>Writes what differs, the carets on their text and the primary one's line where it stood in the
    /// view.</summary>
    private void Write(IReadOnlyList<CodeTextEdit> edits)
    {
        _request = null;
        if (CodeTextEdit.InOrder(edits, _editor.Document) is not { } ordered)
            Failed?.Invoke(new InvalidOperationException("A formatter answered edits that overlap, or that stand outside the document."));
        else if (CodeNarrowing.Of(ordered, _editor.Document) is { Count: > 0 } narrowed)
            _editor.HoldingTheCaretsLine(() => _editor.Rewrite(narrowed, everyCaret: true));
        Changed?.Invoke();
    }

    /// <summary>Drops what is out.</summary>
    private void Drop()
    {
        if (_request is not { } request) return;
        _request = null;
        ProviderRequest.Cancel(request, Failed);
        Changed?.Invoke();
    }
}
