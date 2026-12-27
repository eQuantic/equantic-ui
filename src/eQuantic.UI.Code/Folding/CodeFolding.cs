namespace eQuantic.UI.Code;

/// <summary>
/// The folding of ONE editor (#1119): the regions its document folds into, which of them are folded, and the
/// commands that fold and unfold them, as VS Code's folding controller has them. It is a session of the plan's
/// fifth section, driven by keys and methods in a test with no screen; the editor draws its chevrons and hides
/// what it folds.
/// <para>
/// The regions come from <see cref="Providers"/> (LSP's <c>foldingRange</c>), asked once the text has rested for
/// <see cref="Delay"/>, or from the indentation's provider when there is none, as VS Code's "auto" strategy has it.
/// Their answers are joined as VS Code's <c>sanitizeAndMerge</c> joins them: ordered by their header line, one region
/// for each header (the one reaching furthest), a region that crosses another dropped, and one with no line under
/// its header dropped.
/// </para>
/// <para>
/// A fold never hides what is worked on. Between answers the regions are carried through every edit, a folded one
/// staying folded; an edit that changes a hidden line unfolds the regions hiding it, and a selection moved onto a
/// hidden line (a jump, find, go to line) unfolds them too, as VS Code's hidden range model does. A formatting is no
/// such edit: it changes how the hidden lines are written and not what they say, so what is folded stays folded. When
/// the next answer arrives, a region whose header line was folded is folded still.
/// </para>
/// </summary>
public sealed class CodeFolding
{
    /// <summary>How far past the end of a line a region's last line reaches, for an edit to carry it by its line.</summary>
    private const int LineEnd = 1 << 20;

    private readonly CodeEditorController _editor;
    // The regions, ordered by their header line, and whether each is folded, in the same order.
    private List<CodeFold> _regions = [];
    private List<bool> _folded = [];
    // The rows a grid draws with what is folded hidden, or null when nothing is.
    private CodeRows? _rows;
    private List<CodeCollapse> _collapses = [];
    private List<CodeFold> _foldedRegions = [];
    // Where the regions go in a formatting being written, and the headers of those that are folded.
    private List<CodeFold>? _carried;
    private List<int> _carriedFolded = [];
    private readonly ProviderQuestion _question;

    internal CodeFolding(CodeEditorController editor)
    {
        _editor = editor;
        _question = new ProviderQuestion(error => Failed?.Invoke(error));
        editor.Changed += Edited;
        editor.SelectionChanged += Selected;
    }

    /// <summary>
    /// The language services this editor asks for its regions. None to begin with, and with none the indentation's
    /// provider answers, so every language folds.
    /// </summary>
    public IList<ICodeFoldProvider> Providers { get; } = [];

    /// <summary>
    /// Whether this editor folds: true to begin with. An editor that draws every line whatever is folded (a cell of
    /// a spreadsheet, whose entry draws its own lines) turns it off, and then it has no region, asks nothing, and its
    /// fold commands claim no key, as VS Code's <c>folding</c> option turns its folding off.
    /// </summary>
    public bool Enabled
    {
        get => _enabled;
        set
        {
            if (_enabled == value) return;
            _enabled = value;
            if (value)
            {
                Check();
                return;
            }
            _question.Drop();
            _regions = [];
            _folded = [];
            Apply();
        }
    }

    private bool _enabled = true;

    /// <summary>How long typing has to pause before the regions are asked again. VS Code's own pause.</summary>
    public TimeSpan Delay { get; set; } = TimeSpan.FromMilliseconds(200);

    /// <summary>The regions, ordered by their header line, nested or apart, never crossing.</summary>
    public IReadOnlyList<CodeFold> Regions => _regions;

    /// <summary>What the folded regions hide, for a grid to draw no row of: the lines under each folded header that no
    /// other folded region already hides.</summary>
    public IReadOnlyList<CodeCollapse> Collapses => _collapses;

    /// <summary>The folded regions whose header shows, in the order of the document: the one each of
    /// <see cref="Collapses"/> hides the lines of. One folded inside another is left out.</summary>
    public IReadOnlyList<CodeFold> FoldedRegions => _foldedRegions;

    /// <summary>The regions whose header is one of the lines <paramref name="first"/> to <paramref name="last"/>, in
    /// their order: what a view that draws those lines needs, whatever the length of the document.</summary>
    public IReadOnlyList<CodeFold> RegionsIn(int first, int last)
    {
        var from = FirstAtOrAfter(first);
        var to = from;
        while (to < _regions.Count && _regions[to].StartLine <= last) to++;
        return _regions.GetRange(from, to - from);
    }

    /// <summary>The rows of the document with what is folded hidden, or null when nothing is.</summary>
    internal CodeRows? Rows => _rows;

    /// <summary>Raised when the regions or what is folded change.</summary>
    public event Action? Changed;

    /// <summary>Raised when a provider throws, with what it threw. That answer changes nothing: the regions and what
    /// is folded stay as they were until the next one.</summary>
    public event Action<Exception>? Failed;

    /// <summary>Whether the region whose header is <paramref name="line"/> is folded.</summary>
    public bool IsFolded(int line)
    {
        var at = IndexOf(line);
        return at >= 0 && _folded[at];
    }

    /// <summary>Whether <paramref name="line"/> is under a folded header, and drawn on no row.</summary>
    public bool IsHidden(int line) => HeaderHiding(line) >= 0;

    /// <summary>The innermost region holding <paramref name="line"/>, its header or a line under it, or null.</summary>
    public CodeFold? RegionAt(int line)
    {
        var at = Innermost(line, null);
        return at >= 0 ? _regions[at] : null;
    }

    /// <summary>Asks the providers now, without waiting for the text to rest: when a document opens, or the
    /// providers change.</summary>
    public void Check() => Ask(TimeSpan.Zero);

    // ---- the commands -----------------------------------------------------------------------------------

    /// <summary>Folds the innermost open region holding <paramref name="line"/> (⌥⌘[). Answers whether there was one.</summary>
    public bool Fold(int line) => SetInnermost(line, folded: true);

    /// <summary>Unfolds the innermost folded region holding <paramref name="line"/> (⌥⌘]). Answers whether there was one.</summary>
    public bool Unfold(int line) => SetInnermost(line, folded: false);

    /// <summary>Folds the innermost region holding <paramref name="line"/> and every region inside it (⌘K ⌘[).</summary>
    public bool FoldRecursively(int line) => SetWithin(line, folded: true);

    /// <summary>Unfolds the innermost region holding <paramref name="line"/> and every region inside it (⌘K ⌘]).</summary>
    public bool UnfoldRecursively(int line) => SetWithin(line, folded: false);

    /// <summary>Folds the innermost region holding <paramref name="line"/> when it is open and unfolds it when it is
    /// folded (⌘K ⌘L, and a press on its chevron). Answers whether there was one.</summary>
    public bool Toggle(int line)
    {
        var at = Innermost(line, null);
        if (at < 0) return false;
        _folded[at] = !_folded[at];
        Folded();
        return true;
    }

    /// <summary>Folds every region (⌘K ⌘0). Answers whether one was open.</summary>
    public bool FoldAll() => SetAll(folded: true);

    /// <summary>Unfolds every region (⌘K ⌘J). Answers whether one was folded.</summary>
    public bool UnfoldAll() => SetAll(folded: false);

    /// <summary>Whether <see cref="Fold"/> would fold a region at <paramref name="line"/>.</summary>
    internal bool CanFold(int line) => Innermost(line, false) >= 0;

    /// <summary>Whether <see cref="Unfold"/> would unfold a region at <paramref name="line"/>.</summary>
    internal bool CanUnfold(int line) => Innermost(line, true) >= 0;

    /// <summary>Whether a region holds <paramref name="line"/>.</summary>
    internal bool CanToggle(int line) => Innermost(line, null) >= 0;


    /// <summary>Whether any region is folded, or open, as <paramref name="folded"/> asks.</summary>
    internal bool Any(bool folded)
    {
        foreach (var state in _folded)
            if (state == folded) return true;
        return false;
    }

    private bool SetInnermost(int line, bool folded)
    {
        var at = Innermost(line, !folded);
        if (at < 0) return false;
        _folded[at] = folded;
        Folded();
        return true;
    }

    private bool SetWithin(int line, bool folded)
    {
        var at = Innermost(line, null);
        if (at < 0) return false;
        var outer = _regions[at];
        var changed = false;
        for (var i = at; i < _regions.Count && _regions[i].StartLine <= outer.EndLine; i++)
        {
            if (_regions[i].EndLine > outer.EndLine || _folded[i] == folded) continue;
            _folded[i] = folded;
            changed = true;
        }
        if (changed) Folded();
        return changed;
    }

    private bool SetAll(bool folded)
    {
        var changed = false;
        for (var i = 0; i < _folded.Count; i++)
        {
            if (_folded[i] == folded) continue;
            _folded[i] = folded;
            changed = true;
        }
        if (changed) Folded();
        return changed;
    }

    /// <summary>The index of the innermost region holding <paramref name="line"/> whose folded state is
    /// <paramref name="folded"/>, any state when null, or -1. A region holds its header and every line under it.</summary>
    private int Innermost(int line, bool? folded)
    {
        // The regions are ordered by their header and never cross, so the last one holding the line is the innermost.
        var found = -1;
        for (var i = 0; i < _regions.Count && _regions[i].StartLine <= line; i++)
        {
            if (line > _regions[i].EndLine) continue;
            if (folded is { } state && _folded[i] != state) continue;
            found = i;
        }
        return found;
    }

    /// <summary>Whether <paramref name="region"/>, folded, would hide one of <paramref name="lines"/>.</summary>
    private static bool Hides(CodeFold region, List<int> lines)
    {
        foreach (var line in lines)
            if (region.StartLine < line && line <= region.EndLine) return true;
        return false;
    }

    /// <summary>The index of the region whose header is <paramref name="line"/>, or -1.</summary>
    private int IndexOf(int line)
    {
        var at = FirstAtOrAfter(line);
        return at < _regions.Count && _regions[at].StartLine == line ? at : -1;
    }

    /// <summary>The index of the first region whose header is <paramref name="line"/> or a line after it, or how many
    /// regions there are. They are ordered by their header, one for each, so it is searched for by halves.</summary>
    private int FirstAtOrAfter(int line)
    {
        var low = 0;
        var high = _regions.Count;
        while (low < high)
        {
            var middle = low + (high - low) / 2;
            if (_regions[middle].StartLine < line) low = middle + 1;
            else high = middle;
        }
        return low;
    }

    // ---- what is hidden ---------------------------------------------------------------------------------

    /// <summary>
    /// A command folded or unfolded: what is hidden is made again, and each end of a selection a fold hid is put at
    /// the end of the outermost header it is hidden under, the other end where it was, every caret of several, as
    /// VS Code's <c>adjustSelections</c> moves what it folds over: an anchor left on a hidden line would unfold the
    /// region at the next move of the other end.
    /// </summary>
    private void Folded()
    {
        Apply();
        var selections = new List<CodeRange>(_editor.Selections);
        var moved = false;
        for (var i = 0; i < selections.Count; i++)
        {
            var anchor = OutOfFolds(selections[i].Anchor);
            var focus = OutOfFolds(selections[i].Focus);
            if (anchor == selections[i].Anchor && focus == selections[i].Focus) continue;
            selections[i] = new CodeRange(anchor, focus);
            moved = true;
        }
        if (moved) _editor.Selections = selections;
    }

    /// <summary><paramref name="position"/>, or the end of the outermost header hiding its line.</summary>
    private CodePosition OutOfFolds(CodePosition position)
    {
        var header = HeaderHiding(position.Line);
        return header < 0 ? position : new CodePosition(header, _editor.Document.Line(header).Length);
    }

    /// <summary>The header of the outermost folded region hiding <paramref name="line"/>, or -1 when it shows.</summary>
    private int HeaderHiding(int line)
    {
        // Ordered by their header, the first folded region holding the line is the outermost.
        for (var i = 0; i < _regions.Count; i++)
            if (_folded[i] && _regions[i].StartLine < line && line <= _regions[i].EndLine) return _regions[i].StartLine;
        return -1;
    }

    /// <summary>What is folded changed: the collapses and the rows are made again, and the editor hears it.</summary>
    private void Apply()
    {
        Rebuild();
        _editor.FoldsChanged();
        Changed?.Invoke();
    }

    /// <summary>The collapses of the folded regions no other folded region holds, and the rows they make.</summary>
    private void Rebuild()
    {
        var collapses = new List<CodeCollapse>();
        var regions = new List<CodeFold>();
        var hiddenTo = -1;
        for (var i = 0; i < _regions.Count; i++)
        {
            var region = _regions[i];
            if (!_folded[i] || region.StartLine < hiddenTo) continue;
            collapses.Add(new CodeCollapse(region.StartLine + 1, region.EndLine, Placeholder: false));
            regions.Add(region);
            hiddenTo = region.EndLine + 1;
        }
        _collapses = collapses;
        _foldedRegions = regions;
        _rows = collapses.Count == 0 ? null : new CodeRows(_editor.Document.LineCount, [], collapses);
    }

    // ---- the text and the caret -------------------------------------------------------------------------

    /// <summary>
    /// The text changed. A new document drops every region and asks at once. An edit carries every region by its
    /// lines, unfolds a folded one whose hidden lines it reaches, drops one whose header line it removed or joined to
    /// the line above, and asks again once typing pauses. Typing inside a line moves no line, so it only unfolds what
    /// hides it: a key costs the same however many regions the document has (#3115).
    /// </summary>
    private void Edited(CodeChange change)
    {
        if (change.Replaced)
        {
            _regions = [];
            _folded = [];
            Apply();
            Check();
            return;
        }
        if (_carried is { } formatted)
        {
            _carried = null;
            Take(formatted, line => _carriedFolded.Contains(line));
            AskAgain();
            return;
        }
        var shifts = new List<CodeShift>();
        var moved = false;
        foreach (var edit in change.Edits)
        {
            var shift = new CodeShift(edit);
            shifts.Add(shift);
            if (!StaysInItsLine(edit, shift)) moved = true;
        }
        if (moved)
        {
            Carry(change.Edits, shifts);
            Apply();
        }
        else
        {
            var shown = false;
            foreach (var edit in change.Edits)
                if (Reveal(edit.Range.Start.Line)) shown = true;
            if (shown) Apply();
        }
        AskAgain();
    }

    /// <summary>Asks about the text an edit left, once typing pauses.</summary>
    private void AskAgain()
    {
        // A grid with rows of its own (a diff's side, a formula bar) hides no fold, so nothing is asked for it; and
        // what was asked before this edit is answered about a document that is gone, so it goes, asked again or not.
        if (_editor.HidesFolds) Ask(Delay);
        else _question.Drop();
    }

    /// <summary>Whether <paramref name="edit"/> replaced text of one line by text with no line break: no line moved.</summary>
    private static bool StaysInItsLine(CodeEdit edit, CodeShift shift) =>
        edit.Range.Start.Line == edit.Range.End.Line && shift.Lines == 0;

    /// <summary>Every region put where <paramref name="edits"/> took its lines, each one's shift in
    /// <paramref name="shifts"/>.</summary>
    private void Carry(IReadOnlyList<CodeEdit> edits, List<CodeShift> shifts)
    {
        var regions = new List<CodeFold>();
        var folded = new List<bool>();
        for (var i = 0; i < _regions.Count; i++)
        {
            var start = _regions[i].StartLine;
            var end = _regions[i].EndLine;
            var isFolded = _folded[i];
            var kept = true;
            for (var at = 0; at < shifts.Count; at++)
            {
                var edit = edits[at];
                var from = edit.Range.Start.Line;
                var to = edit.Range.End.Line;
                if (from > end) continue;
                // Above the region, its lines move together, and nothing else is asked of the edit: a hundred carets
                // make a hundred edits, each met by every region under it.
                if (to < start)
                {
                    start += shifts[at].Lines;
                    end += shifts[at].Lines;
                    continue;
                }
                // An edit that reaches a hidden line shows it.
                if (isFolded && to > start) isFolded = false;
                var carried = shifts[at].Carry(new CodeRange(new CodePosition(start, 0), new CodePosition(end, LineEnd)));
                // An edit from above the header that takes text of the header line, or leaves the header after
                // text of the line above, removed the header line: the lines above it deleted leave it a line. So
                // does one from the header's first column past its line break, which takes the whole line.
                var header = new CodePosition(start, 0);
                if ((from < start && (edit.Range.End > header || carried.Start.Column != 0))
                    || (edit.Range.Start == header && to > start))
                {
                    kept = false;
                    break;
                }
                start = carried.Start.Line;
                end = carried.End.Line;
            }
            if (!kept || end <= start) continue;
            regions.Add(start == _regions[i].StartLine && end == _regions[i].EndLine
                ? _regions[i]
                : _regions[i] with { StartLine = start, EndLine = end });
            folded.Add(isFolded);
        }
        _regions = regions;
        _folded = folded;
    }

    /// <summary>
    /// Runs <paramref name="write"/>, which writes <paramref name="rewrites"/> as one step, and leaves folded what is
    /// folded: a formatting (#1122). The regions go where the text of their first and last lines goes, whatever became
    /// of the lines, and whether the step makes an edit for each or one over them all.
    /// </summary>
    internal bool Keeping(IReadOnlyList<CodeTextEdit> rewrites, Func<bool> write)
    {
        CarryThrough(rewrites);
        try
        {
            return write();
        }
        finally
        {
            _carried = null;
        }
    }

    /// <summary>Works out where the regions go as every one of <paramref name="rewrites"/>, which are in document order
    /// and never overlap, is written.</summary>
    private void CarryThrough(IReadOnlyList<CodeTextEdit> rewrites)
    {
        // How many lines the rewrites before each one add: a file of regions is carried through thousands of them.
        var added = new List<int> { 0 };
        foreach (var rewrite in rewrites)
            added.Add(added[added.Count - 1] + CodeDocument.FromText(rewrite.Text).LineCount - 1
                - (rewrite.Range.End.Line - rewrite.Range.Start.Line));
        var carried = new List<CodeFold>();
        _carriedFolded = [];
        for (var i = 0; i < _regions.Count; i++)
        {
            var region = _regions[i];
            var header = _editor.Document.Line(region.StartLine);
            var last = _editor.Document.Line(region.EndLine);
            var from = LineOf(new CodePosition(region.StartLine, header.Length - header.TrimStart().Length), rewrites, added, end: false);
            carried.Add(region with
            {
                StartLine = from,
                EndLine = LineOf(new CodePosition(region.EndLine, last.TrimEnd().Length), rewrites, added, end: true),
            });
            if (_folded[i]) _carriedFolded.Add(from);
        }
        _carried = carried;
    }

    /// <summary>The line <paramref name="position"/>, where a region's text starts or, with <paramref name="end"/>, ends,
    /// is on once <paramref name="rewrites"/> are written. Inside one, it is where that one starts, or ends.</summary>
    private static int LineOf(CodePosition position, IReadOnlyList<CodeTextEdit> rewrites, List<int> added, bool end)
    {
        // The first rewrite that is not all before the position. Text put right where a region ends is after it.
        var low = 0;
        var high = rewrites.Count;
        while (low < high)
        {
            var middle = low + (high - low) / 2;
            var range = rewrites[middle].Range;
            if (range.End < position || (range.End == position && !(end && range.IsEmpty))) low = middle + 1;
            else high = middle;
        }
        if (low == rewrites.Count || rewrites[low].Range.Start >= position) return position.Line + added[low];
        var over = rewrites[low].Range;
        return end ? over.End.Line + added[low + 1] : over.Start.Line + added[low];
    }

    /// <summary>The selection moved: a line a selection ends on that is hidden is shown, every caret's of several,
    /// the regions hiding it unfolded.</summary>
    private void Selected(CodeRange _)
    {
        var changed = false;
        foreach (var selection in _editor.Selections)
        {
            if (Reveal(selection.Anchor.Line)) changed = true;
            if (Reveal(selection.Focus.Line)) changed = true;
        }
        if (changed) Apply();
    }

    /// <summary>Unfolds every folded region hiding <paramref name="line"/>. Answers whether one did.</summary>
    private bool Reveal(int line)
    {
        // Nothing is folded in most files, and this is asked at every key for each caret of a hundred.
        if (_collapses.Count == 0) return false;
        var changed = false;
        for (var i = 0; i < _regions.Count; i++)
        {
            if (!_folded[i] || line <= _regions[i].StartLine || line > _regions[i].EndLine) continue;
            _folded[i] = false;
            changed = true;
        }
        return changed;
    }

    // ---- asking -----------------------------------------------------------------------------------------

    /// <summary>Asks every provider about the document as it stands after <paramref name="pause"/>, or the indentation's when
    /// there is none, in the place of whatever was waiting or out, and applies their answers when the last one
    /// comes.</summary>
    private void Ask(TimeSpan pause)
    {
        _question.Drop();
        if (!_enabled) return;
        _question.Start(pause, number =>
        {
            var document = _editor.Document;
            var providers = new List<ICodeFoldProvider>(Providers);
            if (providers.Count == 0) providers.Add(new IndentationFoldProvider(_editor.Rules.IndentWidth));
            _question.Every<ICodeFoldProvider, IReadOnlyList<CodeFold>>(number, providers,
                (provider, cancellation) => provider.FoldsAsync(document, cancellation)!, answers =>
                {
                    // A provider that failed changes nothing: the regions and what is folded stay until the next answer, as
                    // a language server that timed out once must not open everything the person folded.
                    var answered = new List<IReadOnlyList<CodeFold>>();
                    foreach (var answer in answers)
                    {
                        if (answer is null) return;
                        answered.Add(answer);
                    }
                    Answered(answered, document);
                });
        });
    }

    /// <summary>The regions answered: one whose header was folded stays folded.</summary>
    private void Answered(List<IReadOnlyList<CodeFold>> answers, CodeDocument document)
    {
        var all = new List<CodeFold>();
        foreach (var answer in answers)
            foreach (var region in answer)
                if (region.StartLine >= 0 && region.EndLine < document.LineCount) all.Add(region);
        Take(all, IsFolded);
    }

    /// <summary>
    /// Takes <paramref name="all"/> as the regions, joined as VS Code joins them. One whose header
    /// <paramref name="wasFolded"/> says was folded is folded, unless it would hide a line a selection ends on, as VS
    /// Code's folding model blocks the lines its selections stand on: the caret is never hidden.
    /// </summary>
    private void Take(List<CodeFold> all, Func<int, bool> wasFolded)
    {
        var blocked = new List<int>();
        foreach (var selection in _editor.Selections)
        {
            blocked.Add(selection.Anchor.Line);
            blocked.Add(selection.Focus.Line);
        }
        // By header, and of two on one header the one reaching furthest first, which is the one kept.
        all.Sort((a, b) => a.StartLine != b.StartLine ? a.StartLine.CompareTo(b.StartLine) : b.EndLine.CompareTo(a.EndLine));
        var regions = new List<CodeFold>();
        var folded = new List<bool>();
        var open = new List<CodeFold>();
        foreach (var region in all)
        {
            if (region.EndLine <= region.StartLine) continue;
            while (open.Count > 0 && open[open.Count - 1].EndLine < region.StartLine) open.RemoveAt(open.Count - 1);
            if (open.Count > 0)
            {
                var holding = open[open.Count - 1];
                // One region for each header, and none crossing the one that holds it.
                if (region.StartLine == holding.StartLine || region.EndLine > holding.EndLine) continue;
            }
            open.Add(region);
            regions.Add(region);
            folded.Add(wasFolded(region.StartLine) && !Hides(region, blocked));
        }
        _regions = regions;
        _folded = folded;
        Apply();
    }
}
