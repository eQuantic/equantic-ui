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
    private readonly ProviderQuestion _question;

    internal CodeFormatting(CodeEditorController editor)
    {
        _editor = editor;
        _question = new ProviderQuestion(error => Failed?.Invoke(error));
        // What is out is about a text that is no longer there.
        editor.Changed += _ => Drop();
    }

    /// <summary>The formatters this editor asks. None to begin with, and with none ⇧⌥F and ⌘K ⌘F are the app's.</summary>
    public IList<ICodeFormattingProvider> Providers { get; } = [];

    /// <summary>Whether a formatter has been asked and has not answered.</summary>
    public bool IsFormatting => _question.IsOut;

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
        _question.Start(TimeSpan.Zero, number =>
        {
            Changed?.Invoke();
            Ask(number, [.. Providers], [.. ranges], []);
        });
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

    /// <summary>
    /// Has the first range with no answer yet formatted by the first provider that says it is its own, and then each after
    /// it. After the last one, what they answered is written.
    /// <para>
    /// A formatter may write past the range it is asked about, and most write whole lines, so two selections of one line are
    /// answered with that line twice. Ranges whose answers meet are asked about again as the one they span, as VS Code asks.
    /// </para>
    /// </summary>
    private void Ask(int number, IReadOnlyList<ICodeFormattingProvider> providers, List<CodeRange?> ranges,
        List<IReadOnlyList<CodeTextEdit>> answers)
    {
        var rules = _editor.Rules;
        var at = answers.Count;
        var asked = new CodeFormattingRequest(_editor.Document, ranges[at], rules.IndentWidth, rules.InsertSpaces);
        _question.First<ICodeFormattingProvider, IReadOnlyList<CodeTextEdit>>(number, providers,
            (provider, cancellation) => provider.FormatAsync(asked, cancellation), (answer, _) =>
            {
                var edits = answer ?? [];
                var met = answers.FindIndex(before => Meet(before, edits));
                if (met < 0) answers.Add(edits);
                else
                {
                    ranges[met] = new CodeRange(ranges[met]!.Value.Start, ranges[at]!.Value.End);
                    ranges.RemoveRange(met + 1, at - met);
                    answers.RemoveRange(met, answers.Count - met);
                }
                if (answers.Count < ranges.Count)
                {
                    Ask(number, providers, ranges, answers);
                    return;
                }
                var all = new List<CodeTextEdit>();
                foreach (var one in answers) all.AddRange(one);
                Write(all);
            });
    }

    /// <summary>Whether an edit of <paramref name="before"/> and one of <paramref name="after"/> cross or touch: two that
    /// write at one place would both be written there.</summary>
    private static bool Meet(IReadOnlyList<CodeTextEdit> before, IReadOnlyList<CodeTextEdit> after)
    {
        foreach (var one in before)
            foreach (var other in after)
                if (one.Range.Start <= other.Range.End && other.Range.Start <= one.Range.End) return true;
        return false;
    }

    /// <summary>Writes what differs, the carets on their text and the primary one's line where it stood in the
    /// view.</summary>
    private void Write(IReadOnlyList<CodeTextEdit> edits)
    {
        _question.Over();
        if (CodeTextEdit.InOrder(edits, _editor.Document) is not { } ordered)
            Failed?.Invoke(new InvalidOperationException("A formatter answered edits that overlap, or that stand outside the document."));
        else if (CodeNarrowing.Of(ordered, _editor.Document) is { Count: > 0 } narrowed)
            _editor.HoldingTheCaretsLine(() => _editor.Rewrite(narrowed, everyCaret: true));
        Changed?.Invoke();
    }

    /// <summary>Drops what is out.</summary>
    private void Drop()
    {
        if (!_question.IsOut) return;
        _question.Drop();
        Changed?.Invoke();
    }
}
