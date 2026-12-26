using System.Text.RegularExpressions;

namespace eQuantic.UI.Code;

/// <summary>
/// The find and replace of ONE editor (#1120): what is looked for, its matches, the walk through them and what
/// replaces them. It is a session, as the go-to field is: a test drives it with no screen, an app's menu runs its
/// commands (<see cref="CodeCommand.Find"/> and those after it), and the editor draws the bar it holds.
/// <para>
/// The search outlives the bar. Closing it takes the marks away and keeps the text, so ⌘F shows it again, selected,
/// and F3 goes on through the matches with no bar at all.
/// </para>
/// </summary>
public sealed class CodeFind
{
    private readonly CodeEditorController _editor;
    private CodeSearch _search = new("");
    private CodeSearchPattern _pattern = new(new CodeSearch(""));
    private string _replacement = "";
    private bool _replacing;
    private IReadOnlyList<CodeRange> _matches = [];
    // The document the matches were found in, null when they are to be found again. A document is immutable, so
    // its reference says whether the text changed.
    private CodeDocument? _matchedIn;

    internal CodeFind(CodeEditorController editor) => _editor = editor;

    /// <summary>
    /// Whether the host draws the find's bar. The ready-made <c>CodeEditor</c> says it does, and an app that draws one
    /// of its own over a controller says so too. Off, as in a diff's sides and in a cell being edited, no key opens a
    /// bar nobody would see, and the chord goes on to the browser's own find or to the app.
    /// </summary>
    public bool HasBar { get; set; }

    /// <summary>Whether the bar shows.</summary>
    public bool IsOpen { get; private set; }

    /// <summary>Whether the bar shows its replace field: false with the bar closed, and always in a read-only
    /// editor.</summary>
    public bool IsReplacing
    {
        get => IsOpen && _replacing && !_editor.ReadOnly;
        set
        {
            if (value == _replacing) return;
            _replacing = value;
            Changed?.Invoke();
        }
    }

    /// <summary>What is looked for, which the bar's field and its three toggles write.</summary>
    public CodeSearch Search
    {
        get => _search;
        set
        {
            if (value == _search) return;
            _search = value;
            _pattern = new CodeSearchPattern(value);
            _matchedIn = null;
            Changed?.Invoke();
        }
    }

    /// <summary>What a match is replaced with. In a regular expression it reads .NET's substitutions (<c>$1</c>,
    /// <c>${name}</c>, <c>$&amp;</c>, <c>$$</c>), and <c>\n</c>, <c>\t</c> and <c>\\</c>.</summary>
    public string Replacement
    {
        get => _replacement;
        set
        {
            if (value == _replacement) return;
            _replacement = value;
            Changed?.Invoke();
        }
    }

    /// <summary>Every match of <see cref="Search"/> in the document, in document order, none over another. Found
    /// again only when the document or the search changed: a build is a keystroke, and every step of a scroll.</summary>
    public IReadOnlyList<CodeRange> Matches
    {
        get
        {
            if (_editor.Document != _matchedIn)
            {
                _matches = _pattern.In(_editor.Document);
                _matchedIn = _editor.Document;
            }
            return _matches;
        }
    }

    /// <summary>Why <see cref="Search"/> matches nothing (<see cref="CodeSearch.Error"/>), or null.</summary>
    public string? Error
    {
        get
        {
            // A run that passed the limit says so once it has run.
            _ = Matches;
            return _pattern.Error;
        }
    }

    /// <summary>The index in <see cref="Matches"/> of the match the selection is on, or -1 when it is on none.</summary>
    public int Current
    {
        get
        {
            var matches = Matches;
            var start = _editor.Selection.Start;
            var low = 0;
            var high = matches.Count;
            while (low < high)
            {
                var middle = (low + high) / 2;
                if (matches[middle].Start < start) low = middle + 1;
                else high = middle;
            }
            return low < matches.Count && matches[low].Start == start && matches[low].End == _editor.Selection.End
                ? low
                : -1;
        }
    }

    /// <summary>Raised whenever what the find shows or does changes: the bar opened or closed, the search or the
    /// replacement changed, a step or a selection of every match moved the carets, a replacement wrote.</summary>
    public event Action? Changed;

    /// <summary>Raised by every <see cref="Open"/>, the bar shown already or not: its field takes the keyboard.</summary>
    public event Action? Opened;

    /// <summary>
    /// Shows the bar, with its replace field when <paramref name="replacing"/>, and gives its field the keyboard. A
    /// selection on one line becomes what is looked for, escaped in a regular expression, as VS Code seeds its own.
    /// </summary>
    public void Open(bool replacing = false)
    {
        // A bar already showing its replace field keeps it, as VS Code's does: ⌘F there only goes back to the find.
        if (replacing || !IsOpen) _replacing = replacing;
        IsOpen = true;
        _editor.LeaveCode();
        Seed();
        Changed?.Invoke();
        Opened?.Invoke();
    }

    /// <summary>Closes the bar and gives the code the keyboard back, the selection where it is. False when it was
    /// closed.</summary>
    public bool Close()
    {
        if (!IsOpen) return false;
        IsOpen = false;
        _editor.FocusNode.RequestFocus();
        Changed?.Invoke();
        return true;
    }

    /// <summary>Selects the first match after the selection, or the first of all after the last. With nothing looked
    /// for yet, a selection on one line is what is looked for. False when nothing matches.</summary>
    public bool Next() => Step(backward: false);

    /// <summary>Selects the match before the selection, or the last of all before the first.</summary>
    public bool Previous() => Step(backward: true);

    /// <summary>Selects every match, each with a caret of its own, and gives the code the keyboard. False when
    /// nothing matches.</summary>
    public bool SelectAll()
    {
        if (Matches.Count == 0) return false;
        _editor.SelectEach(Matches, Math.Max(0, Current));
        _editor.FocusNode.RequestFocus();
        Changed?.Invoke();
        return true;
    }

    /// <summary>
    /// Writes <see cref="Replacement"/> over the match the selection is on and selects the next one after it. With
    /// the selection on no match it selects the next one and writes nothing, so what changes is always seen first.
    /// False in a read-only editor, and when nothing matches.
    /// </summary>
    public bool Replace()
    {
        if (_editor.ReadOnly) return false;
        var at = Current;
        if (at < 0) return Next();
        // Found with the match itself, whose groups the replacement may read.
        var rewrites = _pattern.Rewrites(_editor.Document, _replacement);
        // A pattern near its limit may pass it on this run and not on the one that found the matches.
        if (at >= rewrites.Count) return false;
        _editor.Apply(rewrites[at].Range, rewrites[at].Text);
        // The step says what changed, unless what was written was the last match.
        if (!Next()) Changed?.Invoke();
        return true;
    }

    /// <summary>Writes <see cref="Replacement"/> over every match as one undo step, the caret where the text it was
    /// in went. False in a read-only editor, and when nothing matches.</summary>
    public bool ReplaceAll()
    {
        if (_editor.ReadOnly) return false;
        var rewrites = _pattern.Rewrites(_editor.Document, _replacement);
        if (rewrites.Count == 0 || !_editor.Rewrite(rewrites)) return false;
        Changed?.Invoke();
        return true;
    }

    private bool Step(bool backward)
    {
        if (_search.Text.Length == 0) Seed();
        if (_editor.NextOf(Matches, backward) is not { } found) return false;
        _editor.Selection = found;
        Changed?.Invoke();
        return true;
    }

    /// <summary>Whether a step's key has something to look for: the search, or, where the host draws the bar, the
    /// selection it would start from.</summary>
    internal bool HasSomethingToLookFor => _search.Text.Length > 0 || (HasBar && Seeds(_editor.Selection));

    /// <summary>Whether <paramref name="selection"/> is one to look for: some text, on one line.</summary>
    private static bool Seeds(CodeRange selection) => !selection.IsEmpty && selection.Start.Line == selection.End.Line;

    /// <summary>Looks for the selection when it is on one line.</summary>
    private void Seed()
    {
        if (!Seeds(_editor.Selection)) return;
        var text = _editor.Document.TextIn(_editor.Selection);
        // .NET escapes a space and a hash for a pattern that ignores white space, which this one does not.
        Search = _search with
        {
            Text = _search.IsRegex ? Regex.Escape(text).Replace("\\ ", " ").Replace("\\#", "#") : text,
        };
    }
}
