namespace eQuantic.UI.Code;

/// <summary>
/// What language services say inside the lines of ONE editor (#1124): who answers it, about which lines they are asked and
/// when, and how it is kept between two answers. The hints take their place in the line through
/// <see cref="CodeEditorController.CellsOf"/>, so the caret, the bands and a press know of them with no call of their own.
/// <para>
/// Only the lines in view and a page on each side are asked about, and only their hints are held, so a long file costs what
/// a short one does. A view that leaves those lines asks about the ones it stands at, once it rests.
/// </para>
/// <para>
/// Every provider is asked and their hints are joined, since one may know types and another parameters. The hints move with
/// the text through every edit, and the providers are asked again once nobody has typed for <see cref="Delay"/>: a hint
/// that arrives moves its line, and none does so under somebody typing.
/// </para>
/// </summary>
public sealed class CodeInlayHints
{
    /// <summary>The fewest lines asked about on each side of the ones in view.</summary>
    private const int LeastAround = 30;

    private readonly CodeEditorController _editor;
    private readonly ProviderQuestion _question;
    private IReadOnlyList<CodeInlayHint> _items = [];
    // The same hints by the line they stand on, made when a line is first asked for.
    private Dictionary<int, List<CodeInlayHint>>? _lines;
    // The lines the providers were last asked about, and none before they are.
    private int _first;
    private int _last = -1;
    private bool _enabled;
    // Whether an edit's pause is what is waited for.
    private bool _typed;

    internal CodeInlayHints(CodeEditorController editor)
    {
        _editor = editor;
        _question = ProviderQuestion.AboutText(editor, Edited, Check, error => Failed?.Invoke(error));
    }

    /// <summary>The language services this editor asks. None to begin with, and with none a line is its text.</summary>
    public IList<ICodeInlayHintProvider> Providers { get; } = [];

    /// <summary>
    /// Whether the host draws them: false to begin with. A controller is also a diff's side and a cell being edited, which
    /// draw none, and nothing is asked for them. The ready-made <c>CodeEditor</c> turns it on once it is in the tree, and an
    /// app that draws an editor of its own does so in its <c>OnMount</c> too: a server mounts nothing, and an answer there
    /// would come in the middle of the page being written.
    /// </summary>
    public bool Enabled
    {
        get => _enabled;
        set
        {
            if (value == _enabled) return;
            _enabled = value;
            Check();
        }
    }

    /// <summary>How long after the last edit the providers are asked.</summary>
    public TimeSpan Delay { get; set; } = TimeSpan.FromMilliseconds(300);

    /// <summary>How long the view rests before the providers are asked about the lines it shows. A document that opens waits
    /// as long, for whatever draws it to say how much of it shows.</summary>
    public TimeSpan ViewDelay { get; set; } = TimeSpan.FromMilliseconds(50);

    /// <summary>The hints of the lines asked about, in document order.</summary>
    public IReadOnlyList<CodeInlayHint> Items => _items;

    /// <summary>Raised when an answer changes <see cref="Items"/>. An edit moves them too, and says so itself.</summary>
    public event Action? Changed;

    /// <summary>Raised when a provider throws, with what it threw. It counts as having nothing to say, and when no other had
    /// anything the hints stay as they were.</summary>
    public event Action<Exception>? Failed;

    /// <summary>Asks the providers again about the lines in view, and drops the question that is out: when they change, or one
    /// of them learned more about the text there is. What shows stays until the answer.</summary>
    public void Check()
    {
        _question.Drop();
        _typed = false;
        _last = -1;
        if (_enabled && Providers.Count > 0) _question.Start(ViewDelay, Ask);
        else Show([]);
    }

    /// <summary>The hints of line <paramref name="line"/>, in the order they are drawn in.</summary>
    internal IReadOnlyList<CodeInlayHint> On(int line)
    {
        if (_items.Count == 0) return [];
        if (_lines is null)
        {
            _lines = new Dictionary<int, List<CodeInlayHint>>();
            foreach (var hint in _items)
            {
                if (!_lines.ContainsKey(hint.Position.Line)) _lines[hint.Position.Line] = [];
                _lines[hint.Position.Line].Add(hint);
            }
        }
        return _lines.TryGetValue(line, out var hints) ? hints : [];
    }

    /// <summary>How many cells the widest line with a hint takes, given how many the text of each line takes.</summary>
    internal int Widest(IReadOnlyList<int> widths)
    {
        var widest = 0;
        var line = -1;
        var width = 0;
        foreach (var hint in _items)
        {
            if (hint.Position.Line != line)
            {
                line = hint.Position.Line;
                width = widths[line];
            }
            width += hint.Cells;
            widest = Math.Max(widest, width);
        }
        return widest;
    }

    /// <summary>The view shows other lines, or more of them, or the lines in it changed. Within the ones asked about there is
    /// nothing to ask, nor while an edit's pause goes by: the question at its end is about the view there is then, and one
    /// asked sooner, as a key brings its caret back into view, would move the line under who types.</summary>
    internal void Viewed()
    {
        if (!_enabled || _typed || Providers.Count == 0) return;
        var (first, last) = InView();
        if (first < _first || last > _last) _question.Start(ViewDelay, Ask);
    }

    /// <summary>Another document is there: nothing that was said is about it.</summary>
    internal void Forget() => Hold([]);

    /// <summary>Takes an edit the document just took, before anybody is told of it, so the hints always stand in the text
    /// there is.</summary>
    internal void Carry(CodeEdit edit)
    {
        if (_items.Count == 0) return;
        var shift = new CodeShift(edit);
        var moved = new List<CodeInlayHint>(_items.Count);
        foreach (var hint in _items)
        {
            var at = hint.Position;
            // One inside what was replaced was about it.
            if (at > edit.Range.Start && at < edit.Range.End) continue;
            var to = edit.Range.IsEmpty && at == edit.Range.Start && !GoesAfter(hint, edit)
                ? at
                : shift.Carry(new CodeRange(at)).Start;
            moved.Add(to == at ? hint : hint with { Position = to });
        }
        Hold(moved);
    }

    /// <summary>
    /// Whether <paramref name="hint"/> goes after what <paramref name="edit"/> inserted right where it stands. One about the
    /// text before it goes after what could be more of that name. One about the text after it stays by that text, so it goes
    /// after the white space that moves it along, and before anything typed.
    /// </summary>
    private bool GoesAfter(CodeInlayHint hint, CodeEdit edit)
    {
        var from = hint.Position;
        var to = edit.InsertedRange.End;
        var line = _editor.Document.Line(to.Line);
        var before = from.Column > 0 ? _editor.Document.Line(from.Line)[from.Column - 1] : ' ';
        var after = to.Column < line.Length ? line[to.Column] : ' ';
        return hint.IsAboutWhatFollows(before, after)
            ? edit.InsertedText.All(char.IsWhiteSpace)
            : edit.InsertedText.All(CodeDocument.IsWordChar);
    }

    private void Edited(CodeChange change)
    {
        if (change.Replaced)
        {
            Check();
            return;
        }
        // Either way an answer still to come is about the text before.
        _typed = _enabled && Providers.Count > 0;
        if (_typed) _question.Start(Delay, Ask);
        else _question.Drop();
    }

    /// <summary>The first and the last line in view, every line when no view is known.</summary>
    private (int First, int Last) InView()
    {
        var view = _editor.View;
        var end = _editor.Document.LineCount - 1;
        if (view.Height <= 0) return (0, end);
        var first = Math.Clamp(_editor.Grid.LineAt(view.Y), 0, end);
        return (first, Math.Clamp(_editor.Grid.LineAt(view.Y + view.Height), first, end));
    }

    /// <summary>Asks every provider about the lines in view and around them.</summary>
    private void Ask(int number)
    {
        _typed = false;
        var document = _editor.Document;
        var (first, last) = InView();
        var around = Math.Max(LeastAround, last - first + 1);
        _first = Math.Max(0, first - around);
        _last = Math.Min(document.LineCount - 1, last + around);
        var range = new CodeRange(new CodePosition(_first, 0), new CodePosition(_last, document.Line(_last).Length));
        _question.Every<ICodeInlayHintProvider, IReadOnlyList<CodeInlayHint>>(number, [.. Providers],
            (provider, cancellation) => provider.HintsAsync(document, range, cancellation),
            answers => Answered(answers, range));
    }

    /// <summary>Takes what the providers answered, which is about the text there is: an edit drops the question.</summary>
    private void Answered(IReadOnlyList<IReadOnlyList<CodeInlayHint>?> answers, CodeRange range)
    {
        _question.Over();
        if (_question.Threw && answers.All(answer => answer is null)) return;
        var hints = new List<CodeInlayHint>();
        foreach (var answer in answers)
        {
            foreach (var hint in answer ?? [])
            {
                var at = hint.Position;
                if (at < range.Start || at > range.End || _editor.Document.Clamp(at) != at) continue;
                if (LabelOf(hint) is { } label) hints.Add(hint with { Label = label });
            }
        }
        // Two at one place stay in the order they were answered in, which this sort keeps.
        Show([.. hints.OrderBy(hint => hint.Position.Line).ThenBy(hint => hint.Position.Column)]);
    }

    /// <summary>What is drawn of a hint's label: one line, no longer than <see cref="CodeInlayHint.LongestLabel"/>. Null when
    /// nothing of it would show.</summary>
    private static string? LabelOf(CodeInlayHint hint)
    {
        var label = hint.Label.Replace('\n', ' ').Replace('\r', ' ').Replace('\t', ' ');
        if (string.IsNullOrWhiteSpace(label)) return null;
        if (label.Length <= CodeInlayHint.LongestLabel) return label;
        // On a text element's boundary, so no emoji is cut in two.
        var cells = new CodeLineCells(label, 1);
        return label.Substring(0, cells.ElementAt(cells.IndexOf(CodeInlayHint.LongestLabel - 1)).Start) + "\u2026";
    }

    private void Show(IReadOnlyList<CodeInlayHint> items)
    {
        if (Same(items, _items)) return;
        Hold(items);
        Changed?.Invoke();
    }

    private void Hold(IReadOnlyList<CodeInlayHint> items)
    {
        _items = items;
        _lines = null;
    }

    /// <summary>Whether two lists hold the same hints in the same order.</summary>
    internal static bool Same(IReadOnlyList<CodeInlayHint> some, IReadOnlyList<CodeInlayHint> others)
    {
        if (some.Count != others.Count) return false;
        for (var i = 0; i < some.Count; i++)
            if (some[i] != others[i]) return false;
        return true;
    }
}
