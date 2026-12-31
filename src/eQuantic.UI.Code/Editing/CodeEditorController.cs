using System.Globalization;
using System.Text;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// THE EDITOR, minus the pixels.
/// <para>
/// Everything an editing surface does — moving, selecting, typing, indenting, commenting, undoing
/// — is a method here, on a document and a selection, with no idea what any of it looks like. That
/// is what makes it testable without a screen, identical on both targets, and usable by an IDE
/// that wants to drive the editor from its own menu, its own key map or its own language server.
/// </para>
/// <para>
/// The app owns an instance. Every mutation raises <see cref="Changed"/> with the <see cref="CodeChange"/>
/// that made it, which is what a dirty flag, a language server and a diff all subscribe to —
/// never to keystrokes, because a paste and a refactor are edits nobody typed.
/// </para>
/// <para>
/// It is also the <see cref="ICodeSurfaceModel"/> a realizer drives: the host hands it keys, text
/// and pointers, and paints the rectangles it answers. So what a click means and where a caret is
/// drawn are decided here, once, for every host.
/// </para>
/// </summary>
public sealed class CodeEditorController : ICodeSurfaceModel
{
    private CodeDocument _document;
    private CodeRange _selection;
    private bool _readOnly;

    public CodeEditorController(string text = "", ICodeLanguage? language = null)
    {
        _document = CodeDocument.FromText(text);
        _selection = new CodeRange(CodePosition.Start);
        Highlighter = new CodeHighlighter(language ?? CodeLanguages.PlainText);
        Completion = new CodeCompletion(this);
        Diagnostics = new CodeDiagnostics(this);
        Hover = new CodeHoverSession(this);
        SignatureHelp = new CodeSignatureHelpSession(this);
        Snippet = new CodeSnippetSession(this);
        Symbols = new CodeSymbols(this);
        Definitions = new CodeDefinitions(this);
        References = new CodeReferences(this);
        GoTo = new CodeGoTo(this);
        JumpList = new CodeJumpList(this);
        Folding = new CodeFolding(this);
        Find = new CodeFind(this);
        Occurrences = new CodeOccurrences(this);
        Rename = new CodeRename(this);
        Actions = new CodeActions(this);
        Formatting = new CodeFormatting(this);
        SemanticTokens = new CodeSemanticTokens(this);
        InlayHints = new CodeInlayHints(this);
        PinnedScopes = new CodePinnedScopes(this);
        // Every editor folds, by its document's indentation until a language service says otherwise (#1119).
        Folding.Check();
        FocusNode.Changed += KeyboardMoved;
    }

    /// <summary>The text, as lines. Replacing it is a full reset — a file was opened.</summary>
    public CodeDocument Document
    {
        get => _document;
        set
        {
            Completion.Dismiss();
            _document = value;
            // Before any session says it changed: whoever draws from there finds none of the other document's (#1124).
            InlayHints.Forget();
            PinnedScopes.Forget();
            _widths = null;
            _selection = new CodeRange(_document.Clamp(_selection.Focus));
            // A file opened has one caret.
            _others.Clear();
            _composition = null;
            Highlighter.Invalidate();
            History.Clear();
            Diagnostics.Reset();
            GoTo.Reset();
            _revealVersion++;
            Raise(new CodeChange([], Replaced: true), moved: false);
            JumpList.Reset();
        }
    }

    /// <summary>Where the caret is, and what it has selected: the primary caret's selection, with several
    /// (<see cref="Selections"/>). Setting it leaves that one selection, every other caret gone.</summary>
    public CodeRange Selection
    {
        get => _selection;
        set
        {
            var had = _others.Count > 0;
            _others.Clear();
            Select(value, keepCell: false, moved: had);
        }
    }

    /// <summary>
    /// The carets besides the primary, in document order (#1012). Empty with one caret, which is nearly
    /// always, and then every command runs as it ran before there were several.
    /// </summary>
    private readonly List<CodeCaret> _others = [];

    /// <summary>
    /// Every selection, the primary first and the others in document order (#1012). Two never overlap, and
    /// a caret never stands where another selection begins or ends: the carets that meet are made one, as
    /// VS Code merges its cursors. The primary is the selection placed last, as Rider's primary caret is:
    /// the one brought into view, the one an input method composes at, and the one the completion list,
    /// the panel and the card follow. Placing them makes the first the primary.
    /// </summary>
    public IReadOnlyList<CodeRange> Selections
    {
        get
        {
            var all = new List<CodeRange>(_others.Count + 1) { _selection };
            foreach (var other in _others) all.Add(other.Selection);
            return all;
        }
        set
        {
            if (value.Count == 0) return;
            _others.Clear();
            for (var i = 1; i < value.Count; i++) _others.Add(new CodeCaret(OnElementEdges(value[i]), -1));
            // Made one where they meet BEFORE anyone hears of them: heard first, the primary a listener read
            // was not the one the merge left.
            _occurrence = null;
            Placed(new CodeCaret(value[0], -1));
        }
    }

    /// <summary>
    /// Places the primary selection, the others where they are. Only a run of ↑ and ↓ keeps the cell it
    /// aims at (<paramref name="keepCell"/>); anything else that places the caret forgets it, a click, an
    /// undo and the app included, or ↓ after a click went back to the column the run before the click
    /// had aimed at. <paramref name="moved"/> says something else moved with it, the other carets gone,
    /// and is heard even when the primary stays.
    /// </summary>
    private void Select(CodeRange value, bool keepCell, bool moved = false)
    {
        if (!keepCell) _desiredAdvance = -1;
        var next = OnElementEdges(value);
        if (next == _selection && !moved) return;
        _occurrence = null;
        // Moving the caret ENDS the typing run: the next character starts a new undo step,
        // because a person who moved and typed did two things.
        _selection = next;
        _revealVersion++;
        // Inside a command's step, the move is heard once the step is made, with its edits, and it ends the
        // run once the step is recorded: ended here, the step that moved the caret started a run.
        if (_step is not null)
        {
            _stepMoved = true;
            return;
        }
        History.Break();
        SelectionChanged?.Invoke(next);
    }

    /// <summary>
    /// Puts the carets in document order and makes one of any that overlap, or that meet where one of
    /// them is a caret, as VS Code merges its cursors: two selections that only touch stay two, the text
    /// between them none. The primary stays the primary, grown by whatever it was merged with.
    /// </summary>
    private void Merge()
    {
        if (_others.Count == 0) return;
        var carets = new List<CodeCaret>(_others) { new CodeCaret(_selection, _desiredAdvance) };
        var primary = carets.Count - 1;
        var order = new List<int>();
        for (var i = 0; i < carets.Count; i++) order.Add(i);
        order.Sort((a, b) => carets[a].Selection.Start.CompareTo(carets[b].Selection.Start));

        var merged = new List<CodeCaret>();
        var primaryAt = -1;
        foreach (var i in order)
        {
            var caret = carets[i];
            if (merged.Count > 0)
            {
                var last = merged[^1].Selection;
                var next = caret.Selection;
                var meets = last.IsEmpty || next.IsEmpty ? next.Start <= last.End : next.Start < last.End;
                if (meets)
                {
                    var end = next.End > last.End ? next.End : last.End;
                    // The one that keeps its direction is the primary, if either is; the later otherwise.
                    var keeps = i == primary ? next : merged.Count - 1 == primaryAt ? last : next;
                    var backwards = keeps.Focus < keeps.Anchor;
                    var range = backwards ? new CodeRange(end, last.Start) : new CodeRange(last.Start, end);
                    merged[^1] = new CodeCaret(range, i == primary ? caret.Advance : merged[^1].Advance);
                    if (i == primary) primaryAt = merged.Count - 1;
                    continue;
                }
            }
            if (i == primary) primaryAt = merged.Count;
            merged.Add(caret);
        }

        _others.Clear();
        for (var i = 0; i < merged.Count; i++)
        {
            if (i == primaryAt)
            {
                _selection = merged[i].Selection;
                _desiredAdvance = merged[i].Advance;
            }
            else _others.Add(merged[i]);
        }
    }

    /// <summary>
    /// <paramref name="value"/> in the document, with no end inside a text element. A position INSIDE one
    /// is one no caret may hold: an edit from there splits the element (a Backspace at column 1 of an
    /// emoji took its high half). A caret goes to the element's start, where it is drawn, and a range
    /// grows to take in the elements it cuts, keeping its direction. Every selection is placed through
    /// it, the one an edit leaves included.
    /// </summary>
    private CodeRange OnElementEdges(CodeRange value)
    {
        var anchor = _document.Clamp(value.Anchor);
        var focus = _document.Clamp(value.Focus);
        var backwards = new CodeRange(anchor, focus).Start != anchor;
        return anchor == focus
            ? new CodeRange(Boundary(anchor, after: false))
            : new CodeRange(Boundary(anchor, after: backwards), Boundary(focus, after: !backwards));
    }

    /// <summary>The caret — the moving end of the selection.</summary>
    public CodePosition Caret => _selection.Focus;

    public CodeHighlighter Highlighter { get; }
    public CodeHistory History { get; } = new();

    /// <summary>
    /// The completion this editor offers as a word is typed: its providers, and the list while one
    /// is open. An IDE adds its language service to <see cref="CodeCompletion.Providers"/>.
    /// </summary>
    public CodeCompletion Completion { get; }

    /// <summary>
    /// The problems this editor shows: what the app reports and what its providers answer as the text
    /// changes, carried through every edit. An IDE adds its compiler to
    /// <see cref="CodeDiagnostics.Providers"/>, or reports a build's output itself.
    /// </summary>
    public CodeDiagnostics Diagnostics { get; }

    /// <summary>The card that explains the code under the pointer or the caret. An IDE adds its language
    /// service to <see cref="CodeHoverSession.Providers"/>.</summary>
    public CodeHoverSession Hover { get; }

    /// <summary>The panel that explains the call being written: its signatures and the argument the caret is
    /// on. An IDE adds its language service to <see cref="CodeSignatureHelpSession.Providers"/>.</summary>
    public CodeSignatureHelpSession SignatureHelp { get; }

    /// <summary>The snippet being filled in, and the stop the carets stand at: what Tab, ⇧Tab and Escape walk
    /// and end (#1013). A snippet starts one through <see cref="InsertSnippet"/>.</summary>
    public CodeSnippetSession Snippet { get; }

    /// <summary>What the document declares, as its language services answer it. An IDE adds its language
    /// service to <see cref="CodeSymbols.Providers"/>.</summary>
    public CodeSymbols Symbols { get; }

    /// <summary>Where a name is defined, as its language services answer it, and the link ⌘ shows over one. An
    /// IDE adds its language service to <see cref="CodeDefinitions.Providers"/> (#1084).</summary>
    public CodeDefinitions Definitions { get; }

    /// <summary>Where a name is used, as its language services answer it. An IDE adds its language service to
    /// <see cref="CodeReferences.Providers"/> (#1084).</summary>
    public CodeReferences References { get; }

    /// <summary>The go-to field: ⌃G to a line, ⇧⌘O to a symbol (#1083), and the places a name is defined and
    /// used, which F12 and ⇧F12 go to or list and F4 walks (#1084).</summary>
    public CodeGoTo GoTo { get; }

    /// <summary>The places the caret has been, which ⌃- and ⌃⇧- walk (#1083).</summary>
    public CodeJumpList JumpList { get; }

    /// <summary>The regions the document folds into and which of them are folded (#1119). An IDE adds its language
    /// service to <see cref="CodeFolding.Providers"/>.</summary>
    public CodeFolding Folding { get; }

    /// <summary>The find and replace of this editor (#1120): what is looked for, its matches, the walk through them
    /// and what replaces them. An app's menu runs its commands, or drives it here.</summary>
    public CodeFind Find { get; }

    /// <summary>The places of the name at the caret (#1121), which the editor washes. An IDE adds its language service
    /// to <see cref="CodeOccurrences.Providers"/>.</summary>
    public CodeOccurrences Occurrences { get; }

    /// <summary>The rename of the name at the caret (#1121). An IDE adds its language service to
    /// <see cref="CodeRename.Providers"/>.</summary>
    public CodeRename Rename { get; }

    /// <summary>What can be done at the caret (#1122): the bulb, and the list ⌘. opens. An IDE adds its language service to
    /// <see cref="CodeActions.Providers"/>.</summary>
    public CodeActions Actions { get; }

    /// <summary>The formatting of the document and of the selection (#1122). An IDE adds its formatter to
    /// <see cref="CodeFormatting.Providers"/>.</summary>
    public CodeFormatting Formatting { get; }

    /// <summary>The colours a language service gives the names a grammar cannot tell apart (#1123).</summary>
    public CodeSemanticTokens SemanticTokens { get; }

    /// <summary>What language services say inside the lines (#1124): a parameter's name, an inferred type. An IDE adds its
    /// language service to <see cref="CodeInlayHints.Providers"/>.</summary>
    public CodeInlayHints InlayHints { get; }

    /// <summary>The scopes the top of the view is inside, whose first lines stay over the code as it scrolls (#1126), read
    /// from <see cref="Symbols"/>.</summary>
    public CodePinnedScopes PinnedScopes { get; }

    /// <summary>
    /// Raised when the person goes to a place in another document (#1084): a definition or a reference a language
    /// service answered there, gone to by a key, a click or a walk. The editor holds one document and never opens
    /// another, so the app does, and puts the caret at the location's start. The caret, the selection and the jump
    /// list of this editor are left as they were.
    /// </summary>
    public event Action<CodeLocation>? OpenRequested;

    /// <summary>Hands <paramref name="place"/>, in another document, to the app.</summary>
    internal void RequestOpen(CodeLocation place) => OpenRequested?.Invoke(place);

    /// <summary>
    /// Raised when something the person asked for changes other documents too (#1121): a rename whose name is used in
    /// other files. All of them come in one call, each with its document's name, once the edits of this editor's own
    /// document are written. The editor holds one document and changes no other, so the app writes them.
    /// </summary>
    public event Action<IReadOnlyList<CodeDocumentEdit>>? EditRequested;

    /// <summary>
    /// Writes <paramref name="edits"/>: those of this document as one undo step, <paramref name="written"/> to say so, and
    /// then those of the others to the app, all in one call. An app that saves its files as it writes them has this one's
    /// new text already. Writes nothing, in any document, in a read-only editor, and answers whether it did.
    /// </summary>
    internal bool Write(CodeEditSet edits, Action written)
    {
        if (ReadOnly) return false;
        Rewrite(edits.Here);
        written();
        if (edits.Elsewhere.Count > 0) EditRequested?.Invoke(edits.Elsewhere);
        return true;
    }

    // ---- the view ---------------------------------------------------------------------------------------

    private Rect _view;
    private int _scrollVersion;

    /// <summary>
    /// The part of the code on screen, in the surface's own coordinates: where the view's left and top edges
    /// stand, and how wide and tall it is. Reported by whatever draws the editor (the <c>CodeEditor</c>, from
    /// the scroll views it draws the code in), and empty until it does. With it the editor knows whether a
    /// position is in view and what scroll centres it, which <see cref="RevealInCenter"/> asks for.
    /// </summary>
    public Rect View
    {
        get => _view;
        set
        {
            var scrolled = value.X != _view.X || value.Y != _view.Y;
            var shows = value.Y != _view.Y || value.Height != _view.Height;
            _view = value;
            // The link stands under a pointer that rests: the code scrolling under it moves the word away, and VS
            // Code takes its link down as the view scrolls (#1084).
            if (scrolled) Definitions.ClearLink();
            if (shows) InlayHints.Viewed();
        }
    }

    /// <summary>Where the editor asks its view to scroll down to, in the surface's coordinates: a request
    /// honoured once per version (<see cref="ScrollRequest"/>), or null before the first.</summary>
    public ScrollRequest? VerticalScroll { get; private set; }

    /// <summary>Where the editor asks its view to scroll across to, in the surface's coordinates, or null
    /// when it has not asked.</summary>
    public ScrollRequest? HorizontalScroll { get; private set; }

    /// <summary>Raised when the editor asks its view to scroll (<see cref="VerticalScroll"/>,
    /// <see cref="HorizontalScroll"/>), for whatever draws it to hand the request on.</summary>
    public event Action? ScrollRequested;

    /// <summary>
    /// Brings <paramref name="position"/>'s line to the middle of the view, and the position across into it
    /// by the least movement, as Monaco's <c>revealPositionInCenter</c> does. The caret does not move. Before
    /// the view is known it asks nothing.
    /// </summary>
    public void RevealInCenter(CodePosition position) => Center(position, onlyOutside: false);

    /// <summary>Brings <paramref name="position"/> to the middle of the view only when its line is not in
    /// view, as Monaco's <c>revealPositionInCenterIfOutsideViewport</c> does.</summary>
    public void RevealInCenterIfOutsideView(CodePosition position) => Center(position, onlyOutside: true);

    /// <summary>
    /// Brings <paramref name="position"/>'s line near the top of the view when it is not in view, as VS Code
    /// reveals what it goes to (<c>NearTopIfOutsideViewport</c>): a fifth of the view above it, five lines at the
    /// least, without pushing the line out of the view; across, into it by the least movement. The caret does not
    /// move, and a line in view moves nothing.
    /// </summary>
    public void RevealNearTopIfOutsideView(CodePosition position)
    {
        var caret = CaretRect(_document.Clamp(position));
        float? top = null;
        if (_view.Height > 0)
        {
            if (InView(caret, position)) return;
            // Never under the lines pinned over it (#1126).
            var gap = MathF.Max(PinnedScopes.HeightOver(position.Line), MathF.Max(5 * Grid.Cell.Height, _view.Height * 0.2f));
            top = MathF.Max(0, MathF.Max(caret.Y + caret.Height - _view.Height, caret.Y - gap));
        }
        Scroll(top, Across(caret));
    }

    private void Center(CodePosition position, bool onlyOutside)
    {
        var caret = CaretRect(_document.Clamp(position));
        // Down only in a view that scrolls down: an editor as tall as its code is all on screen, its page
        // scrolling instead. Across in any view whose width is known.
        float? top = null;
        if (_view.Height > 0)
        {
            if (onlyOutside && InView(caret, position)) return;
            top = MathF.Max(0, caret.Y + caret.Height / 2 - _view.Height / 2);
        }
        Scroll(top, Across(caret));
    }

    /// <summary>Whether all of <paramref name="caret"/>, at <paramref name="position"/>, is in the view, and under none of the
    /// lines pinned over it (#1126).</summary>
    private bool InView(Rect caret, CodePosition position) =>
        caret.Y >= _view.Y + PinnedScopes.HeightOver(position.Line) && caret.Y + caret.Height <= _view.Y + _view.Height;

    /// <summary>Brings <paramref name="position"/>'s line to <paramref name="over"/> down from the view's top, whether it is
    /// in view or not, and the position across into it by the least movement.</summary>
    internal void RevealUnder(CodePosition position, float over)
    {
        var caret = CaretRect(_document.Clamp(position));
        Scroll(_view.Height > 0 ? MathF.Max(0, caret.Y - over) : null, Across(caret));
    }

    /// <summary>Where the view slides across to bring <paramref name="caret"/> into it by the least movement, or
    /// null when it is in view or the view's width is not known.</summary>
    private float? Across(Rect caret)
    {
        if (_view.Width <= 0) return null;
        if (caret.X < _view.X) return caret.X;
        if (caret.X + caret.Width > _view.X + _view.Width) return caret.X + caret.Width - _view.Width;
        return null;
    }

    /// <summary>
    /// Runs <paramref name="change"/>, the primary caret's line kept at the height of the view it stood at, as VS Code keeps
    /// it when it formats (#1122): lines written above it would push it down under the person's eyes. A view never known
    /// asks nothing.
    /// </summary>
    internal void HoldingTheCaretsLine(Action change)
    {
        var height = CaretRect(Caret).Y - _view.Y;
        change();
        if (_view.Height > 0) Scroll(MathF.Max(0, CaretRect(Caret).Y - height), null);
    }

    /// <summary>Asks the view to stand where <paramref name="view"/> stood: what closing the go-to field gives
    /// back, down where it scrolls down and across where its width is known. A view never known asks nothing.</summary>
    internal void ScrollTo(Rect view) =>
        Scroll(view.Height > 0 ? view.Y : null, view.Width > 0 ? view.X : null);

    private void Scroll(float? top, float? left)
    {
        if (top is null && left is null) return;
        _scrollVersion++;
        if (top is { } down) VerticalScroll = new ScrollRequest(_scrollVersion) { Offset = down };
        if (left is { } across) HorizontalScroll = new ScrollRequest(_scrollVersion) { Offset = across };
        ScrollRequested?.Invoke();
    }

    /// <summary>The first key of a chord the keymap is waiting for the second of (⌘K, for ⌘K ⌘I), or
    /// null. Any key that is not a modifier ends the wait.</summary>
    internal KeyChord? PendingChord { get; set; }

    /// <summary>
    /// An app's own key bindings, tried before the defaults (<see cref="CodeKeymap.Defaults"/>): a chord
    /// bound here is the app's alone, and one bound to <see cref="CodeCommand.None"/> is given back to the
    /// host. Empty to begin with.
    /// </summary>
    public IList<CodeKeyBinding> KeyBindings { get; } = [];

    public CodeLanguageRules Rules => Highlighter.Language.Rules;

    /// <summary>Whether edits are refused — a viewer, a diff pane, a running debugger. Turning it on
    /// closes a list showing and drops an answer still on its way, since a read-only editor
    /// completes nothing.</summary>
    public bool ReadOnly
    {
        get => _readOnly;
        set
        {
            _readOnly = value;
            if (!value) return;
            Completion.Dismiss();
            Actions.Dismiss();
        }
    }

    /// <summary>
    /// Whether the document is ONE line, as a single-line field's is (Flutter's <c>maxLines: 1</c>, #983): a
    /// line break typed, pasted or composed is left out of the text, as Flutter's single-line formatter
    /// leaves it out, and an edit that would still make a second line, a line copied down or one inserted
    /// below, is refused at the door every edit goes through. The name box's entry is one; a cell's is not.
    /// </summary>
    public bool SingleLine { get; set; }

    /// <summary><paramref name="text"/> as the document takes it from an input: whole, or without its line
    /// breaks when the document is one line.</summary>
    private string Admitted(string text) =>
        SingleLine ? text.Replace("\r", "", StringComparison.Ordinal).Replace("\n", "", StringComparison.Ordinal) : text;

    /// <summary>
    /// Whether the next Tab LEAVES the editor instead of indenting. Escape sets it — the one way out
    /// a keyboard user has from a surface that takes Tab — and any other key, or coming back into
    /// the editor, clears it (see <see cref="CodeKeymap"/>).
    /// </summary>
    public bool TabMovesFocus { get; set; }

    /// <summary>
    /// Raised after every change, once, with the edits that made it (<see cref="CodeChange"/>): one for
    /// a character typed, two for a line moved, and as many as it took back for an undo, in the order
    /// made, each with the selection the change found and the one it left. THE event an IDE builds on.
    /// The document is the change's result by the time it is raised. A change a listener makes while it
    /// hears one is already in the document and is heard after it, by every listener, so a range read
    /// from the document while a change is heard is ahead of the changes heard so far: the editor's own
    /// problems follow each replacement the moment the document takes it, as its colours do.
    /// </summary>
    public event Action<CodeChange>? Changed;

    /// <summary>Raised when the caret or selection moved, however it moved.</summary>
    public event Action<CodeRange>? SelectionChanged;

    /// <summary>
    /// Raised once a <see cref="CodeCommand.Paste"/> has put the clipboard's text in the document. The web's
    /// clipboard answers after the key that asked (<see cref="ITextClipboard.ReadAsync"/>), so the views are told
    /// to draw the paste, and the app to hear it, as they are told of a definition gone to after its key (#1028).
    /// </summary>
    public event Action? Pasted;

    /// <summary>
    /// Where along the line a vertical move AIMS: a count of cells on a monospaced grid, a distance in
    /// a measured one (<see cref="AdvanceOf"/>), -1 when no move aims. Moving down through a short line
    /// and on to a long one returns to where you started from — losing it on the short line is the
    /// classic bug, and remembering it is why this field exists.
    /// </summary>
    private float _desiredAdvance = -1;

    /// <summary>The cells of the lines read lately, by line: the caret, the bands and every click
    /// read them, several times a frame, and a line's cells change only with its text.</summary>
    private readonly Dictionary<int, CodeLineCells> _cells = new();

    /// <summary>The measured advances of the lines read lately, by line, on a grid that measures: kept
    /// while the line's text and the grid's measurer are the ones they were taken with.</summary>
    private readonly Dictionary<int, CodeLineAdvances> _advances = new();

    /// <summary>
    /// Each line's width in cells, kept beside the document from the first time
    /// <see cref="WidestLine"/> is asked, and spliced by every edit rather than measured again. Every
    /// keystroke makes a new document, so a width kept per document measured the whole file again
    /// per key. Null until asked, and again whenever the document is replaced wholesale.
    /// </summary>
    private List<int>? _widths;
    private int _widthsTabs;
    private int _widest;

    /// <summary>
    /// How many cells the widest line of the document takes. A view is as wide as the widest line
    /// of the FILE, so its width does not breathe as the window scrolls, and measuring every line on
    /// every build cost a scroll step 14 ms over 50,000 lines on the web. An edit measures the lines
    /// it touched, and only an edit to the widest line looks at the others' widths again. What stands in
    /// a line that is no text of it (<see cref="InlayHints"/>) counts.
    /// </summary>
    public int WidestLine
    {
        get
        {
            var tabSize = Rules.IndentWidth;
            if (_widths is null || _widthsTabs != tabSize)
            {
                _widths = new List<int>(_document.LineCount);
                for (var line = 0; line < _document.LineCount; line++)
                    _widths.Add(CodeLineCells.WidthOf(_document.Line(line), tabSize));
                _widthsTabs = tabSize;
                _widest = Widest(_widths);
            }
            return Math.Max(_widest, InlayHints.Widest(_widths));
        }
    }

    /// <summary>
    /// The widths after an edit replaced lines <paramref name="line"/> to <paramref name="line"/> +
    /// <paramref name="linesRemoved"/> with lines <paramref name="line"/> to <paramref name="line"/> +
    /// <paramref name="linesInserted"/> of the new document: those are measured, the rest are
    /// kept, and the widest is looked for again only when a line that was it is gone.
    /// </summary>
    private void WidthsChanged(int line, int linesInserted, int linesRemoved)
    {
        if (_widths is null) return;
        var old = _widths;
        var gone = Math.Min(linesRemoved + 1, old.Count - line);
        var lostTheWidest = false;
        for (var i = line; i < line + gone; i++)
            if (old[i] >= _widest) lostTheWidest = true;
        if (linesInserted == linesRemoved && gone == linesRemoved + 1)
        {
            // As many lines as before, which is nearly every keystroke: the widths change in place,
            // and nothing is copied.
            var widestHere = 0;
            for (var i = line; i <= line + linesInserted; i++)
            {
                var width = CodeLineCells.WidthOf(_document.Line(i), _widthsTabs);
                old[i] = width;
                if (width > widestHere) widestHere = width;
            }
            if (lostTheWidest && widestHere < _widest) _widest = Widest(old);
            else if (widestHere > _widest) _widest = widestHere;
            return;
        }
        // Lines came or went: the list is built again, as the document's own list of lines is by
        // every edit. Copied one by one, never inserted as a range: on the web a range becomes one
        // argument per item, and a paste of a large file would pass more than an engine takes.
        var next = new List<int>(old.Count - gone + linesInserted + 1);
        for (var i = 0; i < line; i++) next.Add(old[i]);
        var measuredWidest = 0;
        for (var i = line; i <= line + linesInserted; i++)
        {
            var width = CodeLineCells.WidthOf(_document.Line(i), _widthsTabs);
            if (width > measuredWidest) measuredWidest = width;
            next.Add(width);
        }
        for (var i = line + gone; i < old.Count; i++) next.Add(old[i]);
        _widths = next;
        if (lostTheWidest) _widest = Widest(next);
        else if (measuredWidest > _widest) _widest = measuredWidest;
    }

    private static int Widest(List<int> widths)
    {
        var widest = 0;
        foreach (var width in widths)
            if (width > widest) widest = width;
        return widest;
    }

    /// <summary>
    /// Where line <paramref name="line"/>'s columns land on the grid: tabs to their stops, wide
    /// characters two cells, every text element whole, and what a language service says inside it on
    /// cells of its own (see <see cref="CodeLineCells"/>). The tab stops are the language's indent width.
    /// </summary>
    public CodeLineCells CellsOf(int line)
    {
        var text = _document.Line(line);
        var tabSize = Rules.IndentWidth;
        var hints = InlayHints.On(line);
        if (_cells.TryGetValue(line, out var cells) && cells.Text == text && cells.TabSize == tabSize
            && CodeInlayHints.Same(cells.Hints, hints))
            return cells;
        cells = new CodeLineCells(text, tabSize, hints);
        _cells[line] = cells;
        return cells;
    }

    private CodeIndentGuides? _guides;
    private ICodeLanguage? _guidesLanguage;

    /// <summary>The indentation guides of the text there is (#1125), kept with what was read of them until the text or its
    /// language is another.</summary>
    public CodeIndentGuides IndentGuides
    {
        get
        {
            var language = Highlighter.Language;
            if (_guides is { } kept && kept.Document == _document && _guidesLanguage == language) return kept;
            var guides = new CodeIndentGuides(_document, language);
            _guides = guides;
            _guidesLanguage = language;
            return guides;
        }
    }

    /// <summary>Line <paramref name="line"/>'s advances, measured by <paramref name="measure"/>.</summary>
    private CodeLineAdvances AdvancesOf(int line, Func<string, float> measure)
    {
        var cells = CellsOf(line);
        if (_advances.TryGetValue(line, out var advances) && advances.Text == cells.Text && advances.Measure == measure)
            return advances;
        advances = new CodeLineAdvances(cells, measure);
        _advances[line] = advances;
        return advances;
    }

    /// <summary>
    /// How far along line <paramref name="line"/> a caret before <paramref name="column"/> stands, in the
    /// grid's own unit: cells on a monospaced grid, the measured width of the text before it on a grid
    /// that measures. Every placement, every press and the column a vertical move aims at go through this
    /// and its inverse, <see cref="ColumnAtAdvance"/>, which is what lets one engine place both faces.
    /// </summary>
    private float AdvanceOf(int line, int column) =>
        Grid.Measure is { } measure ? AdvancesOf(line, measure).Of(column) : CellsOf(line).CellOf(column);

    /// <summary>The column nearest to <paramref name="advance"/> on line <paramref name="line"/>, on the
    /// nearer side of the element there.</summary>
    private int ColumnAtAdvance(int line, float advance) =>
        Grid.Measure is { } measure ? AdvancesOf(line, measure).ColumnAt(advance) : CellsOf(line).ColumnAt(advance);

    /// <summary>The point <paramref name="x"/> on the surface as an advance along a line.</summary>
    private float AdvanceAtX(float x) =>
        Grid.Measure is null ? (x - Grid.Origin.X) / Grid.Cell.Width : x - Grid.Origin.X;

    /// <summary>An advance along a line as a point across the surface.</summary>
    private float XAtAdvance(float advance) =>
        Grid.Measure is null ? Grid.Origin.X + advance * Grid.Cell.Width : Grid.Origin.X + advance;

    /// <summary>How far line <paramref name="line"/> reaches, in the grid's own unit.</summary>
    private float WidthOf(int line) => AdvanceOf(line, _document.Line(line).Length);

    /// <summary>The top of the row line <paramref name="line"/> is drawn on.</summary>
    private float TopOf(int line) => Grid.Origin.Y + Grid.RowOf(line) * Grid.Cell.Height;

    /// <summary>
    /// The position one character BEFORE this one, which crosses a line break. A character is a
    /// text element: an emoji is one step and one Backspace, where a step of one UTF-16 unit left
    /// half of it behind. Through the line's cached cells (<see cref="CellsOf"/>), because every
    /// arrow and every Backspace asks, and segmenting the line anew each time is what a long line
    /// cannot afford.
    /// </summary>
    private CodePosition Before(CodePosition position)
    {
        var here = _document.Clamp(position);
        if (here.Column > 0) return here with { Column = CellsOf(here.Line).Previous(here.Column) };
        if (here.Line == 0) return CodePosition.Start;
        return new CodePosition(here.Line - 1, _document.Line(here.Line - 1).Length);
    }

    /// <summary>
    /// <paramref name="position"/> itself when it stands on a text element's boundary; inside one, the
    /// element's start, or its end when <paramref name="after"/>.
    /// </summary>
    private CodePosition Boundary(CodePosition position, bool after)
    {
        var cells = CellsOf(position.Line);
        if (position.Column <= 0 || position.Column >= cells.Text.Length) return position;
        var element = cells.ElementAt(cells.IndexOf(position.Column));
        if (element.Start == position.Column) return position;
        return position with { Column = after ? element.End : element.Start };
    }

    /// <summary>The position one character (one text element) AFTER this one.</summary>
    private CodePosition After(CodePosition position)
    {
        var here = _document.Clamp(position);
        if (here.Column < _document.Line(here.Line).Length)
            return here with { Column = CellsOf(here.Line).Next(here.Column) };
        if (here.Line == _document.LineCount - 1) return here;
        return new CodePosition(here.Line + 1, 0);
    }

    // ---- the surface: what a realizer drives and paints ---------------------------------------

    /// <summary>How wide a caret is drawn, in dp — one number for every host.</summary>
    public const float CaretWidth = 2;

    /// <summary>
    /// The grid the code is drawn on. The composing component measures it — the face, the density,
    /// the padding — and hands it over on every build; this is the only place that turns a position
    /// into a point with it, and a point back into a position.
    /// </summary>
    public CodeGrid Grid
    {
        get => _grid;
        set
        {
            // A grid that brings rows of its own (a diff's side) keeps them; one that brings none hides what is
            // folded (#1119).
            var hid = _rowsFromFolds;
            // A grid handed back with the folds' own rows (one whose geometry alone changed, `Grid with { … }`)
            // still takes them from the folds.
            _rowsFromFolds = value.Rows is null || (Folding.Rows is { } folds && ReferenceEquals(value.Rows, folds));
            _grid = _rowsFromFolds ? value with { Rows = Folding.Rows } : value;
            // Back to a grid that hides folds: its regions were not asked while another one's rows stood.
            if (_rowsFromFolds && !hid) Folding.Check();
        }
    }

    private CodeGrid _grid = CodeGrid.Default;
    private bool _rowsFromFolds = true;

    /// <summary>What is folded changed: a grid whose rows are the folds' takes the new ones, and the line at the top of
    /// the view stays there.</summary>
    internal void FoldsChanged()
    {
        if (!_rowsFromFolds) return;
        var before = _grid.Rows;
        _grid = _grid with { Rows = Folding.Rows };
        KeepTheTopLine(before);
        // Fewer rows show lines further down.
        InlayHints.Viewed();
    }

    /// <summary>
    /// Asks the view to keep the line at its top where it stands when the rows change under it, as VS Code keeps its
    /// viewport's first line when what it hides changes: the scroll stays a number of pixels, so a fold above the
    /// view would otherwise slide other lines into it, carry the caret out of it, or leave it past the end of rows
    /// that grew fewer. A line that went into a fold keeps the header that hides it at the top. A view never known
    /// asks nothing.
    /// </summary>
    private void KeepTheTopLine(CodeRows? before)
    {
        if (_view.Height <= 0) return;
        var origin = _grid.Origin.Y;
        var lineHeight = _grid.Cell.Height;
        if (lineHeight <= 0) return;
        var topRow = (int)MathF.Floor(MathF.Max(0, _view.Y - origin) / lineHeight);
        var within = _view.Y - origin - topRow * lineHeight;
        var line = before?.LineAtRow(topRow) ?? Math.Min(topRow, _document.LineCount - 1);
        var row = _grid.Rows?.RowOf(line) ?? line;
        var top = MathF.Max(0, origin + row * lineHeight + within);
        if (MathF.Abs(top - _view.Y) < 0.5f) return;
        Scroll(top, null);
    }

    /// <summary>Whether the grid's rows are the folds', so a fold hides lines. A diff's side and a formula bar bring
    /// rows of their own, and there the fold commands claim nothing.</summary>
    internal bool HidesFolds => _rowsFromFolds && Folding.Enabled;

    /// <summary>Whether a press that began on the surface is still drawing a selection.</summary>
    private bool _dragging;

    /// <summary>The line a press with ⌘ alone was made on, whose release there follows the link (#1084), or -1.</summary>
    private int _linkPress = -1;

    /// <summary>
    /// The selection, as one band per line it covers from <paramref name="first"/> to
    /// <paramref name="last"/>, in the surface's own coordinates — drawn by the COMPONENT in the code's
    /// own layers, under the text and over the active line, so it reads the same on every target. A
    /// single rectangle over a multi-line range would cover the indentation of lines the range never
    /// touched, which is why these are per line.
    /// <para>
    /// Asked for the lines a view BUILDS, never for the whole range. A band is measured through its
    /// line's cells, and a select-all over 50,000 lines measured every one of them on every build (a
    /// scroll step builds) and kept all 50,000 maps, where the view drew fifty.
    /// </para>
    /// </summary>
    public IReadOnlyList<Rect> SelectionBandsIn(int first, int last)
    {
        var bands = new List<Rect>();
        foreach (var selection in SelectionsIn(first, last)) BandsOf(selection, first, last, bands);
        return bands;
    }

    /// <summary>Every selection that reaches lines <paramref name="first"/> to <paramref name="last"/>, the
    /// carets included, in document order: what a view builds marks for (#1012).</summary>
    public IReadOnlyList<CodeRange> SelectionsIn(int first, int last)
    {
        var all = new List<CodeRange>();
        var placed = false;
        foreach (var other in _others)
        {
            if (!placed && _selection.Start < other.Selection.Start)
            {
                if (Reaches(_selection, first, last)) all.Add(_selection);
                placed = true;
            }
            if (Reaches(other.Selection, first, last)) all.Add(other.Selection);
        }
        if (!placed && Reaches(_selection, first, last)) all.Add(_selection);
        return all;
    }

    /// <summary>The lines of lines <paramref name="first"/> to <paramref name="last"/> a caret stands on, each
    /// once, in order: the lines a view washes (#1012).</summary>
    public IReadOnlyList<int> CaretLinesIn(int first, int last)
    {
        var lines = new List<int>();
        foreach (var selection in SelectionsIn(first, last))
        {
            var line = selection.Focus.Line;
            if (line < first || line > last || (lines.Count > 0 && lines[^1] == line)) continue;
            lines.Add(line);
        }
        return lines;
    }

    private static bool Reaches(CodeRange selection, int first, int last) =>
        selection.End.Line >= first && selection.Start.Line <= last;

    /// <summary>One selection's bands on lines <paramref name="first"/> to <paramref name="last"/>, added to
    /// <paramref name="bands"/>.</summary>
    private void BandsOf(CodeRange selection, int first, int last, List<Rect> bands)
    {
        if (selection.IsEmpty) return;
        var start = selection.Start;
        var end = selection.End;
        for (var line = Math.Max(start.Line, first); line <= Math.Min(end.Line, last); line++)
        {
            var from = line == start.Line ? start.Column : 0;
            // One cell past the end of every line but the last: the band shows that the line
            // BREAK is held too, which is what makes a selection ending at column 0 of the next
            // line read as the whole line it is.
            // A line a fold hides has no row of its own to draw a band on: its band would lie over
            // the placeholder that stands for it, once for every line selected under it.
            if (Grid.Rows is { } rows && !rows.IsVisible(line)) continue;
            // From where its first character begins to where its last one ends, so a hint at either end is left out
            // (#1124). A measured line has none.
            var fromAdvance = Grid.Measure is null ? CellsOf(line).StartOf(from) : AdvanceOf(line, from);
            // A measured line's break is one cell's width of the grid past its end, as a monospaced
            // line's is one cell.
            var toAdvance = line == end.Line
                ? Grid.Measure is null ? CellsOf(line).EndOf(end.Column) : AdvanceOf(line, end.Column)
                : Grid.Measure is null ? CellsOf(line).Width + 1
                : AdvanceOf(line, _document.Line(line).Length) + Grid.Cell.Width;
            if (toAdvance <= fromAdvance) continue;
            var width = Grid.Measure is null ? (toAdvance - fromAdvance) * Grid.Cell.Width : toAdvance - fromAdvance;
            bands.Add(new Rect(XAtAdvance(fromAdvance), TopOf(line), width, Grid.Cell.Height));
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<Rect> Carets
    {
        get
        {
            var carets = new List<Rect>(_others.Count + 1) { CaretRect(Caret) };
            foreach (var other in _others) carets.Add(CaretRect(other.Selection.Focus));
            return carets;
        }
    }

    private int _revealVersion;

    /// <inheritdoc />
    public int RevealVersion => _revealVersion;

    /// <inheritdoc />
    /// <remarks><c>editor.FocusNode.RequestFocus()</c> is what an IDE calls when a file opens or a panel over the code
    /// closes: the editor takes the keyboard on the next frame that draws it, its first one if none has yet.</remarks>
    public FocusNode FocusNode { get; } = new();

    /// <summary>How many lines on each side of the caret's line a screen reader is handed: a page of them,
    /// as a code editor in a browser hands its reader, so a keystroke in a long file never rewrites all of
    /// it and a reader moving by line still finds the next one there (#1333).</summary>
    public const int ReadingLines = 10;

    /// <inheritdoc />
    /// <remarks>The lines around the primary caret, <see cref="ReadingLines"/> on each side, and the
    /// primary selection inside them; an end of it beyond them stands at their start or their end.</remarks>
    public TextReading Reading
    {
        get
        {
            var anchor = _document.Clamp(_selection.Anchor);
            var focus = _document.Clamp(_selection.Focus);
            var first = Math.Max(0, focus.Line - ReadingLines);
            var last = Math.Min(_document.LineCount - 1, focus.Line + ReadingLines);
            var lines = new List<string>(last - first + 1);
            for (var line = first; line <= last; line++) lines.Add(_document.Line(line));
            var text = string.Join("\n", lines);
            int OffsetOf(CodePosition position)
            {
                if (position.Line < first) return 0;
                if (position.Line > last) return text.Length;
                var offset = position.Column;
                for (var line = first; line < position.Line; line++) offset += lines[line - first].Length + 1;
                return offset;
            }
            return new TextReading(text, OffsetOf(anchor), OffsetOf(focus));
        }
    }

    /// <inheritdoc />
    [ServerOnly]
    public WholeReading ReadWhole()
    {
        var (text, hidden) = CodeEditorWholeText.Of(this);
        return new(text, _document.OffsetOf(_selection.Anchor), _document.OffsetOf(_selection.Focus), hidden);
    }

    /// <summary>What goes as the keyboard leaves the code for a field of the editor's own, the go-to's, the find's or
    /// the rename's: whatever was over the code (the completion's list, the card, the panel, the rename's field), and a
    /// composition in flight, whose text is not the code's yet.</summary>
    internal void LeaveCode()
    {
        Rename.Dismiss();
        Completion.Dismiss();
        Hover.Dismiss();
        SignatureHelp.Dismiss();
        if (Composition is not null) SetComposition("");
    }

    /// <summary>Where a caret at <paramref name="position"/> is drawn, in the surface's coordinates.</summary>
    public Rect CaretRect(CodePosition position)
    {
        return new Rect(XAtAdvance(AdvanceOf(position.Line, position.Column)), TopOf(position.Line), CaretWidth,
            Grid.Cell.Height);
    }

    /// <summary>
    /// The (line, column) a point on the surface lands on: the row by division, the column through
    /// the line's cells (<see cref="CellsOf"/>), on the nearer side of whatever the point hit. So a
    /// click on the right half of a character, a tab or a wide character puts the caret after it,
    /// which is what makes a click feel aimed rather than approximate, and no click lands inside a
    /// text element. Past the end of a line it lands at the end; below every row the grid draws, at
    /// the end of the document, as a press under the code does in any editor. A diff's fillers after
    /// the last line are rows, and land on the last line as any filler lands on its line.
    /// </summary>
    public CodePosition PositionAt(Point point)
    {
        var rows = Grid.Rows?.RowCount ?? _document.LineCount;
        if (point.Y >= Grid.Origin.Y + rows * Grid.Cell.Height) return _document.End;
        var target = _document.Clamp(new CodePosition(Math.Max(0, Grid.LineAt(point.Y)), 0)).Line;
        return new CodePosition(target, ColumnAtAdvance(target, AdvanceAtX(point.X)));
    }

    /// <summary>
    /// The character a point on the surface is over, or null when it is over none: left of the code (the
    /// gutter), past the end of its line, above the first row or under the last, or on a row that is no
    /// line of the document (a diff's filler, a folded run). What a pointer resting there explains; a
    /// press asks <see cref="PositionAt"/>, which lands between characters.
    /// </summary>
    public CodePosition? CharacterAt(Point point)
    {
        var rows = Grid.Rows?.RowCount ?? _document.LineCount;
        if (point.X < Grid.Origin.X || point.Y < Grid.Origin.Y) return null;
        var row = (int)MathF.Floor((point.Y - Grid.Origin.Y) / Grid.Cell.Height);
        if (row >= rows) return null;
        if (Grid.Rows is { } map && map.RowAt(row).Kind != CodeRowKind.Line) return null;
        var line = Grid.LineAt(point.Y);
        if (line < 0 || line >= _document.LineCount) return null;
        var advance = AdvanceAtX(point.X);
        var column = Grid.Measure is { } measure
            ? AdvancesOf(line, measure).ColumnUnder(advance)
            : CellsOf(line).ColumnUnder(advance);
        return column < 0 ? null : new CodePosition(line, column);
    }

    /// <inheritdoc />
    public bool HandleKey(string key, KeyModifiers modifiers, KeyboardConvention convention,
        ITextClipboard? clipboard, string? unmodified = null)
    {
        // A key that is not a modifier takes the link down, as VS Code's does when another key joins ⌘, and what
        // was said about nothing found; Escape that took that down is claimed for it, as VS Code's message closes
        // on Escape (#1084).
        if (!CodeKeymap.IsModifierKey(key))
        {
            Definitions.ClearLink();
            if (Unsay() && key == "Escape" && modifiers == KeyModifiers.None) return true;
        }
        if (Actions.Key(key, modifiers)) return true;
        return GoTo.IsOpen
            ? GoTo.Key(key, modifiers)
            : CodeKeymap.Handle(this, key, modifiers, convention, clipboard, unmodified);
    }

    /// <inheritdoc />
    /// <remarks>Read in the order <see cref="HandleKey"/> takes Escape: what was said about nothing found, the list of
    /// what can be done, the go-to field, then the keymap.</remarks>
    public bool ClaimsEscape(KeyboardConvention convention) =>
        GoTo.NotFound is not null || Rename.Refusal is not null || Actions.NothingAt is not null || Actions.TakesKeys || GoTo.IsOpen
        || CodeKeymap.Claims(this, KeyChord.Escape, convention);

    /// <summary>Takes down what the editor said at the caret: that nothing was found, that nothing was renamed, or that
    /// there is nothing to do there. Answers whether it said something.</summary>
    private bool Unsay()
    {
        var found = GoTo.Unsay();
        var refused = Rename.Unsay();
        return Actions.Unsay() || refused || found;
    }

    /// <summary>
    /// Runs <paramref name="command"/> as its key would, with no key: what a menu, a command palette or an
    /// app's own shortcut calls. Answers whether it did anything, which is whether the key would have been
    /// claimed: a list's command with no list showing does nothing and answers false. The clipboard is the
    /// one a copy writes and a paste reads; with none, they do nothing, and a host whose clipboard arrives
    /// as events of its own (a browser's copy, cut and paste) keeps the key for those events.
    /// </summary>
    public bool Execute(CodeCommand command, ITextClipboard? clipboard = null)
    {
        switch (command)
        {
            case CodeCommand.CursorLeft: return Step(CodeMotion.Character, CodeDirection.Backward, false);
            case CodeCommand.CursorLeftSelect: return Step(CodeMotion.Character, CodeDirection.Backward, true);
            case CodeCommand.CursorRight: return Step(CodeMotion.Character, CodeDirection.Forward, false);
            case CodeCommand.CursorRightSelect: return Step(CodeMotion.Character, CodeDirection.Forward, true);
            case CodeCommand.CursorUp: return Step(CodeMotion.Line, CodeDirection.Backward, false);
            case CodeCommand.CursorUpSelect: return Step(CodeMotion.Line, CodeDirection.Backward, true);
            case CodeCommand.CursorDown: return Step(CodeMotion.Line, CodeDirection.Forward, false);
            case CodeCommand.CursorDownSelect: return Step(CodeMotion.Line, CodeDirection.Forward, true);
            case CodeCommand.CursorWordLeft: return Step(CodeMotion.Word, CodeDirection.Backward, false);
            case CodeCommand.CursorWordLeftSelect: return Step(CodeMotion.Word, CodeDirection.Backward, true);
            case CodeCommand.CursorWordRight: return Step(CodeMotion.Word, CodeDirection.Forward, false);
            case CodeCommand.CursorWordRightSelect: return Step(CodeMotion.Word, CodeDirection.Forward, true);
            case CodeCommand.CursorLineStart: return Step(CodeMotion.LineBoundary, CodeDirection.Backward, false);
            case CodeCommand.CursorLineStartSelect: return Step(CodeMotion.LineBoundary, CodeDirection.Backward, true);
            case CodeCommand.CursorLineEnd: return Step(CodeMotion.LineBoundary, CodeDirection.Forward, false);
            case CodeCommand.CursorLineEndSelect: return Step(CodeMotion.LineBoundary, CodeDirection.Forward, true);
            case CodeCommand.CursorDocumentStart: return Step(CodeMotion.DocumentBoundary, CodeDirection.Backward, false);
            case CodeCommand.CursorDocumentStartSelect: return Step(CodeMotion.DocumentBoundary, CodeDirection.Backward, true);
            case CodeCommand.CursorDocumentEnd: return Step(CodeMotion.DocumentBoundary, CodeDirection.Forward, false);
            case CodeCommand.CursorDocumentEndSelect: return Step(CodeMotion.DocumentBoundary, CodeDirection.Forward, true);
            case CodeCommand.CursorPageUp: return Step(CodeMotion.Page, CodeDirection.Backward, false);
            case CodeCommand.CursorPageUpSelect: return Step(CodeMotion.Page, CodeDirection.Backward, true);
            case CodeCommand.CursorPageDown: return Step(CodeMotion.Page, CodeDirection.Forward, false);
            case CodeCommand.CursorPageDownSelect: return Step(CodeMotion.Page, CodeDirection.Forward, true);
            case CodeCommand.SelectAll:
                SelectAll();
                return true;
            case CodeCommand.NewLine: return InsertNewLine();
            case CodeCommand.DeleteLeft: return DeleteBackward(CodeMotion.Character);
            case CodeCommand.DeleteRight: return DeleteForward(CodeMotion.Character);
            case CodeCommand.DeleteWordLeft: return DeleteBackward(CodeMotion.Word);
            case CodeCommand.DeleteWordRight: return DeleteForward(CodeMotion.Word);
            case CodeCommand.DeleteToLineStart: return DeleteBackward(CodeMotion.LineBoundary);
            case CodeCommand.Indent: return !ReadOnly && !TabMovesFocus && Indent();
            case CodeCommand.Outdent: return !ReadOnly && !TabMovesFocus && Outdent();
            case CodeCommand.ToggleLineComment: return ToggleLineComment();
            case CodeCommand.Undo: return Undo();
            case CodeCommand.Redo: return Redo();
            case CodeCommand.MoveLinesUp: return MoveLines(CodeDirection.Backward);
            case CodeCommand.MoveLinesDown: return MoveLines(CodeDirection.Forward);
            case CodeCommand.CopyLinesUp: return CopyLines(CodeDirection.Backward);
            case CodeCommand.CopyLinesDown: return CopyLines(CodeDirection.Forward);
            case CodeCommand.DeleteLines: return DeleteLines();
            case CodeCommand.JoinLines: return JoinLines();
            case CodeCommand.SortLinesAscending: return SortLines(descending: false);
            case CodeCommand.SortLinesDescending: return SortLines(descending: true);
            case CodeCommand.InsertLineAbove: return InsertLine(CodeDirection.Backward);
            case CodeCommand.InsertLineBelow: return InsertLine(CodeDirection.Forward);
            case CodeCommand.AddCursorAbove: return AddCursor(CodeDirection.Backward);
            case CodeCommand.AddCursorBelow: return AddCursor(CodeDirection.Forward);
            case CodeCommand.AddNextOccurrence: return AddNextOccurrence();
            case CodeCommand.SelectAllOccurrences: return SelectAllOccurrences();
            case CodeCommand.RemoveSecondaryCursors: return DroppingAnUnshownList(RemoveSecondaryCursors());
            case CodeCommand.NextTabStop: return !ReadOnly && !TabMovesFocus && Snippet.Next();
            case CodeCommand.PreviousTabStop: return !ReadOnly && !TabMovesFocus && Snippet.Previous();
            case CodeCommand.LeaveSnippet: return DroppingAnUnshownList(Snippet.Leave());
            case CodeCommand.GoToLine:
                if (!GoTo.HasField) return false;
                GoTo.Open(CodeGoToMode.Line);
                return true;
            case CodeCommand.GoToSymbol:
                if (!GoTo.HasField) return false;
                GoTo.Open(CodeGoToMode.Symbol);
                return true;
            case CodeCommand.Find:
                if (!Find.HasBar) return false;
                Find.Open();
                return true;
            case CodeCommand.FindReplace:
                if (!Find.HasBar || ReadOnly) return false;
                Find.Open(replacing: true);
                return true;
            // Claimed while there is something to look for, though nothing matches it, so the key never reaches the
            // browser's own find.
            case CodeCommand.FindNext:
                if (!Find.HasSomethingToLookFor) return false;
                Find.Next();
                return true;
            case CodeCommand.FindPrevious:
                if (!Find.HasSomethingToLookFor) return false;
                Find.Previous();
                return true;
            case CodeCommand.ToggleFindMatchCase: return LookFor(Find.Search with { MatchCase = !Find.Search.MatchCase });
            case CodeCommand.ToggleFindWholeWord: return LookFor(Find.Search with { WholeWord = !Find.Search.WholeWord });
            case CodeCommand.ToggleFindRegex: return LookFor(Find.Search with { IsRegex = !Find.Search.IsRegex });
            case CodeCommand.ReplaceOne:
                if (!Find.IsReplacing) return false;
                Find.Replace();
                return true;
            case CodeCommand.ReplaceAll:
                if (!Find.IsReplacing) return false;
                Find.ReplaceAll();
                return true;
            case CodeCommand.SelectAllMatches: return Find.IsOpen && Find.SelectAll();
            case CodeCommand.Rename: return Rename.Start();
            case CodeCommand.ShowActions: return Actions.Show();
            case CodeCommand.FormatDocument: return Formatting.Format();
            case CodeCommand.FormatSelection: return Formatting.FormatSelection();
            case CodeCommand.NavigateBack: return JumpList.Back();
            case CodeCommand.NavigateForward: return JumpList.Forward();
            case CodeCommand.GoToDefinition: return GoTo.Definition(CodeDefinitionKind.Definition);
            case CodeCommand.GoToDeclaration: return GoTo.Definition(CodeDefinitionKind.Declaration);
            case CodeCommand.GoToTypeDefinition: return GoTo.Definition(CodeDefinitionKind.TypeDefinition);
            case CodeCommand.GoToImplementation: return GoTo.Definition(CodeDefinitionKind.Implementation);
            case CodeCommand.FindReferences: return GoTo.References();
            case CodeCommand.NextReference: return GoTo.NextPlace();
            case CodeCommand.PreviousReference: return GoTo.PreviousPlace();
            case CodeCommand.Fold: return HidesFolds && Folding.Fold(_selection.Focus.Line);
            case CodeCommand.Unfold: return HidesFolds && Folding.Unfold(_selection.Focus.Line);
            case CodeCommand.FoldRecursively: return HidesFolds && Folding.FoldRecursively(_selection.Focus.Line);
            case CodeCommand.UnfoldRecursively: return HidesFolds && Folding.UnfoldRecursively(_selection.Focus.Line);
            case CodeCommand.ToggleFold: return HidesFolds && Folding.Toggle(_selection.Focus.Line);
            case CodeCommand.FoldAll: return HidesFolds && Folding.FoldAll();
            case CodeCommand.UnfoldAll: return HidesFolds && Folding.UnfoldAll();
            case CodeCommand.Copy:
                if (clipboard is null) return false;
                clipboard.Write(CopyText());
                return true;
            case CodeCommand.Cut:
                if (clipboard is null) return false;
                // The copy reaches the clipboard before anything is deleted: a clipboard that refuses the
                // text leaves the document as it was. Copying first takes what the cut takes, the whole
                // line included when nothing is selected.
                clipboard.Write(CopyText());
                Cut();
                return true;
            case CodeCommand.Paste:
                // Claimed even when it finds nothing to paste: going on to another command could only do
                // something nobody asked for.
                if (clipboard is null) return false;
                _ = PasteFromAsync(clipboard);
                return true;
            case CodeCommand.CompletionShow: return Completion.Invoke();
            case CodeCommand.CompletionNext: return Completion.TakesKeys && Completion.Move(1);
            case CodeCommand.CompletionPrevious: return Completion.TakesKeys && Completion.Move(-1);
            case CodeCommand.CompletionNextPage: return Completion.TakesKeys && Completion.MovePage(1);
            case CodeCommand.CompletionPreviousPage: return Completion.TakesKeys && Completion.MovePage(-1);
            case CodeCommand.CompletionAccept: return Completion.TakesKeys && Completion.Accept();
            case CodeCommand.CompletionAcceptChangingText:
                return Completion.TakesKeys && Completion.AcceptChangesText && Completion.Accept();
            case CodeCommand.CompletionHide: return Completion.TakesKeys && Completion.Dismiss();
            case CodeCommand.SignatureHelpShow: return SignatureHelp.Invoke();
            // A card showing hides the panel, and so does a window with no room for it: keys of a panel nobody can see
            // would walk it unseen.
            case CodeCommand.SignatureHelpNext: return !Hover.IsOpen && SignatureHelp.TakesKeys && SignatureHelp.Move(1);
            case CodeCommand.SignatureHelpPrevious: return !Hover.IsOpen && SignatureHelp.TakesKeys && SignatureHelp.Move(-1);
            case CodeCommand.SignatureHelpHide: return DroppingAnUnshownList(SignatureHelp.IsDrawn && SignatureHelp.Dismiss());
            // False when no card could show (a list showing, nothing to explain at the caret), so the next
            // command a chord names runs.
            case CodeCommand.HoverShow: return Hover.ShowAt(Caret);
            case CodeCommand.HoverHide: return DroppingAnUnshownList(Hover.IsDrawn && Hover.Dismiss());
            case CodeCommand.ProblemNext: return Diagnostics.Next(backward: false) is not null;
            case CodeCommand.ProblemPrevious: return Diagnostics.Next(backward: true) is not null;
            case CodeCommand.ReleaseKeyboard:
                // A list asked for and not yet showing is dropped: Escape means it was not wanted.
                Completion.Dismiss();
                TabMovesFocus = true;
                return false;
            default:
                return false;
        }
    }

    /// <summary>
    /// What closing the card or the panel does to a completion list asked for and not yet showing, when it
    /// closed one (<paramref name="closed"/>): it drops the list too. Escape means nothing over the caret
    /// was wanted, and the list's answer, landing after the key, opened a list nobody had asked to see
    /// (#1009's third review round). A list showing is left to its own command.
    /// </summary>
    private bool DroppingAnUnshownList(bool closed)
    {
        if (closed && !Completion.IsOpen) Completion.Dismiss();
        return closed;
    }

    /// <summary>
    /// Whether <paramref name="command"/> would do something now: a menu greys an item out from it, and the
    /// keymap waits for the second half of a chord only when its command could run. The clipboard's
    /// commands answer true, since the clipboard they are given is the caller's.
    /// </summary>
    public bool CanExecute(CodeCommand command) => command switch
    {
        CodeCommand.None or CodeCommand.ReleaseKeyboard => false,
        CodeCommand.NewLine or CodeCommand.Cut or CodeCommand.Paste => !ReadOnly,
        // A deletion has something to take: a selection, or text on its side of the caret. ⌘⌫ at column
        // zero of a later line joins it to the line above, as Backspace does. With several carets, one of
        // them always has.
        CodeCommand.DeleteLeft or CodeCommand.DeleteWordLeft or CodeCommand.DeleteToLineStart =>
            !ReadOnly && (_others.Count > 0 || !_selection.IsEmpty || Caret != CodePosition.Start),
        CodeCommand.DeleteRight or CodeCommand.DeleteWordRight =>
            !ReadOnly && (_others.Count > 0 || !_selection.IsEmpty || Caret != _document.End),
        // A language with no comment (JSON, plain text) has nothing to toggle.
        CodeCommand.ToggleLineComment => !ReadOnly && HasComment(Highlighter.LanguageOf(_document, Caret.Line).Rules),
        CodeCommand.Indent or CodeCommand.Outdent => !ReadOnly && !TabMovesFocus,
        CodeCommand.Undo => !ReadOnly && History.CanUndo,
        CodeCommand.Redo => !ReadOnly && History.CanRedo,
        CodeCommand.CompletionShow => !ReadOnly && Completion.Providers.Count > 0,
        // A list of one entry has nowhere to walk: Move and MovePage refuse it, and the arrows are the
        // overloads' or the caret's.
        CodeCommand.CompletionNext or CodeCommand.CompletionPrevious or CodeCommand.CompletionNextPage
            or CodeCommand.CompletionPreviousPage => Completion.TakesKeys && Completion.Items.Count > 1,
        CodeCommand.CompletionAccept or CodeCommand.CompletionHide => Completion.TakesKeys,
        CodeCommand.CompletionAcceptChangingText => Completion.TakesKeys && Completion.AcceptChangesText,
        CodeCommand.SignatureHelpShow => SignatureHelp.Providers.Count > 0,
        CodeCommand.SignatureHelpNext or CodeCommand.SignatureHelpPrevious =>
            !Hover.IsOpen && SignatureHelp.TakesKeys && SignatureHelp.Help is { } help && help.Signatures.Count > 1,
        CodeCommand.SignatureHelpHide => SignatureHelp.TakesKeys,
        CodeCommand.HoverShow => Hover.CanShowAt(Caret),
        CodeCommand.HoverHide => Hover.TakesKeys,
        CodeCommand.ProblemNext or CodeCommand.ProblemPrevious => Diagnostics.Items.Count > 0,
        // A move needs a line to pass, a delete something to take, a join a line to join, and a sort
        // lines out of order: the primary's, which is all a command with several carets is asked about.
        CodeCommand.MoveLinesUp => !ReadOnly && (_others.Count > 0 || SelectedLines().First > 0),
        CodeCommand.MoveLinesDown => !ReadOnly && (_others.Count > 0 || _selection.End.Line < _document.LineCount - 1),
        CodeCommand.CopyLinesUp or CodeCommand.CopyLinesDown or CodeCommand.InsertLineAbove
            or CodeCommand.InsertLineBelow => !ReadOnly,
        CodeCommand.DeleteLines => !ReadOnly && (_document.LineCount > 1 || _document.Line(0).Length > 0),
        CodeCommand.JoinLines => !ReadOnly && (_others.Count > 0 || CanJoin()),
        CodeCommand.RemoveSecondaryCursors => _others.Count > 0,
        CodeCommand.NextTabStop => !ReadOnly && !TabMovesFocus && Snippet.IsActive,
        CodeCommand.PreviousTabStop => !ReadOnly && !TabMovesFocus && Snippet.HasPrevious,
        CodeCommand.LeaveSnippet => Snippet.IsActive,
        CodeCommand.Find => Find.HasBar,
        CodeCommand.FindReplace => Find.HasBar && !ReadOnly,
        CodeCommand.FindNext or CodeCommand.FindPrevious => Find.HasSomethingToLookFor,
        CodeCommand.ToggleFindMatchCase or CodeCommand.ToggleFindWholeWord or CodeCommand.ToggleFindRegex => Find.IsOpen,
        CodeCommand.ReplaceOne or CodeCommand.ReplaceAll => Find.IsReplacing,
        CodeCommand.SelectAllMatches => Find.IsOpen && Find.Matches.Count > 0,
        CodeCommand.Rename => Rename.CanStart,
        CodeCommand.ShowActions => Actions.CanShow,
        CodeCommand.FormatDocument or CodeCommand.FormatSelection => Formatting.CanFormat,
        CodeCommand.GoToLine or CodeCommand.GoToSymbol => GoTo.HasField,
        CodeCommand.NavigateBack => JumpList.CanGoBack,
        CodeCommand.NavigateForward => JumpList.CanGoForward,
        CodeCommand.GoToDefinition or CodeCommand.GoToDeclaration or CodeCommand.GoToTypeDefinition
            or CodeCommand.GoToImplementation => Definitions.Providers.Count > 0,
        CodeCommand.FindReferences => References.Providers.Count > 0,
        CodeCommand.NextReference or CodeCommand.PreviousReference => GoTo.Places.Count > 0,
        CodeCommand.Fold => HidesFolds && Folding.CanFold(_selection.Focus.Line),
        CodeCommand.Unfold => HidesFolds && Folding.CanUnfold(_selection.Focus.Line),
        CodeCommand.FoldRecursively or CodeCommand.UnfoldRecursively or CodeCommand.ToggleFold =>
            HidesFolds && Folding.CanToggle(_selection.Focus.Line),
        CodeCommand.FoldAll => HidesFolds && Folding.Any(folded: false),
        CodeCommand.UnfoldAll => HidesFolds && Folding.Any(folded: true),
        CodeCommand.SortLinesAscending => !ReadOnly && (_others.Count > 0 || Unsorted(descending: false)),
        CodeCommand.SortLinesDescending => !ReadOnly && (_others.Count > 0 || Unsorted(descending: true)),
        _ => true,
    };

    /// <summary>Whether the primary selection's lines are out of order, for a sort to have something to do.</summary>
    private bool Unsorted(bool descending)
    {
        var (first, last) = SelectedLines();
        return !LinesInOrder(first, last, descending);
    }

    /// <summary>Whether ⌃J has lines to join: the selection's, or the caret's line and a line after it.</summary>
    private bool CanJoin()
    {
        var (first, last) = JoinedLines();
        return last > first || first < _document.LineCount - 1;
    }

    /// <summary>
    /// The lines ⌃J joins: every line the selection touches, the one it ends at the start of included, as
    /// VS Code's join takes them, where the other line operations leave that line out.
    /// </summary>
    private (int First, int Last) JoinedLines() => (_selection.Start.Line, _selection.End.Line);

    /// <summary>A move of the caret, which always claims its key.</summary>
    private bool Step(CodeMotion motion, CodeDirection direction, bool extend)
    {
        Move(motion, direction, extend);
        return true;
    }

    /// <inheritdoc />
    public bool HandleText(string text)
    {
        // The go-to field's, while it shows: typed before the field took the keyboard (#1083).
        if (GoTo.IsOpen)
        {
            GoTo.Type(text);
            return true;
        }
        text = Admitted(text);
        if (ReadOnly || text.Length == 0) return false;
        TabMovesFocus = false;
        // An input method's commit REPLACES what it was composing: the composition comes out first,
        // so the commit is one ordinary edit from the document the composition began over — one undo
        // step, whatever the candidate window went through on the way.
        var committing = _composition is not null;
        EndComposition();
        // A character the selected completion commits on accepts it first, and is then typed after
        // it: `Console.` takes `Console` and goes on to its members. Only once the composition is
        // out: taking it out writes back over the range it was recorded at, and an entry accepted
        // before that had moved the text the range named.
        if (text.Length == 1 && Completion.AcceptsOn(text[0])) Completion.Accept();
        // Element by element: a character goes through Type, which pairs brackets and quotes, and
        // an element of more than one unit (an emoji, a letter with its accent) goes in WHOLE, never
        // a half of a surrogate pair at a time.
        var typed = false;
        var starts = StringInfo.ParseCombiningCharacters(text);
        for (var i = 0; i < starts.Length; i++)
        {
            var end = i + 1 < starts.Length ? starts[i + 1] : text.Length;
            var element = text.Substring(starts[i], end - starts[i]);
            typed |= element.Length == 1
                ? Type(element[0])
                : AtEveryCaret(() => Edit(_selection, element, true));
        }
        // A step of its OWN, after as well as before (SetComposition broke the run it began at):
        // the typing that follows a commit does not join it.
        if (committing) History.Break();
        if (typed)
        {
            Completion.Typed(text[text.Length - 1]);
            SignatureHelp.Typed(text[text.Length - 1]);
        }
        return typed;
    }

    // ---- composition (an input method building text) -----------------------------------------

    /// <summary>Where the composition in flight sits in the document, or null when there is none —
    /// what the component underlines.</summary>
    public CodeRange? Composition => _composition;

    private CodeRange? _composition;

    /// <summary>What the composition replaced when it began (the selection typed over) — put back
    /// if it is cancelled.</summary>
    private string _compositionReplaced = "";

    /// <summary>The selection the composition began over — restored if it is cancelled.</summary>
    private CodeRange _compositionSelection;

    /// <summary>
    /// The composition an input method is building. It lives IN the document while it grows — so
    /// the line reflows around it, the highlighter colours it and the caret sits after it, exactly
    /// as the committed text will — but none of its steps reaches the undo history: a commit is
    /// recorded as one edit (<see cref="HandleText"/>), and a cancellation leaves no trace at all.
    /// </summary>
    public bool SetComposition(string text)
    {
        // While the go-to field shows a composition starts nowhere in the code, and one in flight can still be
        // cancelled: the keyboard leaving cancels it with "".
        if (ReadOnly || (GoTo.IsOpen && text.Length > 0)) return false;
        text = Admitted(text);
        if (_composition is not { } current)
        {
            if (text.Length == 0) return false;
            // The run of typing it began at ends here, or the commit would coalesce with it and one
            // undo would take both.
            History.Break();
            // Composing over a selection replaces it, as typing does.
            _compositionSelection = _selection;
            var over = new CodeRange(_document.Clamp(_selection.Start), _document.Clamp(_selection.End));
            _compositionReplaced = _document.TextIn(over);
            _composition = ReplaceUnrecorded(over, text);
            return true;
        }

        if (text.Length == 0)
        {
            // Cancelled: the document goes back to what it was before the composition began.
            ReplaceUnrecorded(current, _compositionReplaced);
            _composition = null;
            _selection = new CodeRange(_document.Clamp(_compositionSelection.Anchor),
                _document.Clamp(_compositionSelection.Focus));
            _revealVersion++;
            SelectionChanged?.Invoke(_selection);
            return true;
        }

        _composition = ReplaceUnrecorded(current, text);
        return true;
    }

    /// <summary>Takes the composition out again, restoring what it replaced, so an edit can be made
    /// from the document as it was. Nothing happens when nothing is composing.</summary>
    private void EndComposition()
    {
        if (_composition is not { } current) return;
        ReplaceUnrecorded(current, _compositionReplaced);
        _composition = null;
        _selection = new CodeRange(_document.Clamp(_compositionSelection.Anchor),
            _document.Clamp(_compositionSelection.Focus));
    }

    /// <summary>
    /// A replacement that is REAL — the document, the colours and every listener see it — but that
    /// the undo history does not: a composition's intermediate steps. Answers the range the text
    /// now occupies.
    /// </summary>
    private CodeRange ReplaceUnrecorded(CodeRange range, string text)
    {
        var ordered = new CodeRange(_document.Clamp(range.Start), _document.Clamp(range.End));
        var removed = _document.TextIn(ordered);
        var before = _selection;
        var next = _document.Replace(ordered, text, out var caret);

        _document = next;
        _selection = new CodeRange(caret);
        _revealVersion++;
        _desiredAdvance = -1;
        var edit = new CodeEdit(ordered, removed, next.TextIn(new CodeRange(ordered.Start, caret)), before,
            _selection, false);
        Took(edit);
        // A composition is made at the primary caret, and the other carets keep their text as it moves.
        if (_others.Count > 0) CarryOthers(edit);
        Raise(new CodeChange([edit]));
        return new CodeRange(ordered.Start, caret);
    }

    // ---- focus --------------------------------------------------------------------------------

    /// <summary>The surface's node said the keyboard arrived or left.</summary>
    private void KeyboardMoved()
    {
        if (!FocusNode.HasFocus)
        {
            KeyboardLeft();
            return;
        }
        // Arriving ends the typing run as leaving does: the next character is a new step.
        History.Break();
        TabMovesFocus = false;
        Rename.CodeFocusChanged(true);
        Actions.CodeFocusChanged(true);
    }

    /// <summary>
    /// The keyboard left the text: what the editor does when its own <see cref="FocusNode"/> loses the focus, and what a
    /// surface that draws this editor inside itself and holds the keyboard for it says when it loses its own, as a sheet
    /// does for the cell being edited.
    /// </summary>
    public void KeyboardLeft()
    {
        History.Break();
        TabMovesFocus = false;
        Rename.CodeFocusChanged(false);
        Actions.CodeFocusChanged(false);
        // A list and a card belong to the editor being typed in, and this one no longer is; so does a
        // chord half typed, what was said about nothing found, and a link whose ⌘ may be released elsewhere.
        Completion.Dismiss();
        Hover.Dismiss();
        SignatureHelp.Dismiss();
        Unsay();
        Definitions.ClearLink();
        _linkPress = -1;
        PendingChord = null;
        // A composition cannot survive the keyboard leaving: the platform has already dropped it,
        // and text still underlined in the document would claim an input method nobody is using.
        if (_composition is not null) SetComposition("");
        _dragging = false;
    }

    /// <summary>
    /// What a pointer MEANS on a code surface, for every host: a press places the caret (Shift
    /// extends the selection to it instead), two select the word under it, three the line; a drag
    /// that began with a single press moves the selection's focus with the pointer while the anchor
    /// stays where the press was. A drag after a double click keeps the word — the second press
    /// already said what to select.
    /// </summary>
    public bool HandlePointer(PointerPhase phase, Point position, KeyModifiers modifiers, int clicks)
    {
        switch (phase)
        {
            case PointerPhase.Down:
            {
                // A press in the code while the go-to field shows closes it where the view stands, and lands
                // where the person pointed (#1083), and takes down what was said about nothing found (#1084).
                GoTo.Dismiss();
                Rename.Dismiss();
                Actions.Leave();
                Unsay();
                // A press closes a card, as it does in every editor, even one that leaves the caret
                // where it was, and ends a chord half typed.
                Hover.Dismiss();
                PendingChord = null;
                // A folded run's row opens on a press, which the component drawing it answers: the
                // caret stays. It landed in the run's first line, at the column pressed, and revealing
                // it slid a diff's side sideways as the run opened.
                if (OnPlaceholder(position)) return false;
                var at = PositionAt(position);
                // ⌘ alone and one press on a character: the press places the caret as any does, and its release on
                // the same line goes to the definition there (#1084), as VS Code's ClickLinkGesture records the
                // modifier at the press, so ⌘ pressed during a drag to copy goes nowhere.
                _linkPress = clicks == 1 && CodeDefinitions.Follows(modifiers) && Definitions.Providers.Count > 0
                    && CharacterAt(position) is not null ? at.Line : -1;
                var alt = (modifiers & KeyModifiers.Alt) != 0;
                if (alt && clicks < 2 && (modifiers & KeyModifiers.Shift) != 0)
                {
                    // A column from the primary's anchor, as the press found it, to the cell pressed.
                    var anchor = _selection.Anchor;
                    _column = new CodeCaret(new CodeRange(anchor), AdvanceOf(anchor.Line, anchor.Column));
                    SelectColumn(at.Line, AdvanceAtX(position.X));
                    _dragging = true;
                    return true;
                }
                if (alt && clicks < 2)
                {
                    ToggleCaret(at);
                    _dragging = true;
                    return true;
                }
                if (alt && clicks == 2)
                {
                    // ⌥ and a double press adds the word, as VS Code's does, where it left that word alone.
                    _others.Add(new CodeCaret(_selection, _desiredAdvance));
                    Placed(new CodeCaret(WordRange(at), -1));
                    return true;
                }
                if (clicks >= 3) SelectLine(at.Line);
                else if (clicks == 2) SelectWord(at);
                else if ((modifiers & KeyModifiers.Shift) != 0) Selection = new CodeRange(_selection.Anchor, at);
                else Selection = new CodeRange(at);
                _dragging = clicks < 2;
                return true;
            }
            case PointerPhase.Move:
            {
                // A drag that crosses a folded run does not enter it.
                if (!_dragging || OnPlaceholder(position)) return false;
                var at = PositionAt(position);
                if (_column is not null)
                {
                    SelectColumn(at.Line, AdvanceAtX(position.X));
                    return true;
                }
                if (at == _selection.Focus) return false;
                // A drag is a selection, never a click on a link.
                _linkPress = -1;
                // The primary's focus follows the pointer, and a caret ⌥ added keeps the others.
                Select(new CodeRange(_selection.Anchor, at), keepCell: false);
                return true;
            }
            case PointerPhase.Up:
            case PointerPhase.Cancel:
            {
                _dragging = false;
                _column = null;
                var press = _linkPress;
                _linkPress = -1;
                // The release of a ⌘ press on the line it was pressed on goes to the definition at the caret the
                // press placed, saying nothing when there is none, and the link it followed goes, as VS Code takes its
                // decoration down once it has gone.
                if (phase == PointerPhase.Up && press >= 0 && PositionAt(position).Line == press)
                {
                    Definitions.ClearLink();
                    GoTo.FollowLink();
                }
                return false;
            }
            // A pointer passing over the code: the hover waits for it to rest on something to explain, and the link
            // asks at once while ⌘ is held (#1084); the card and the link arrive through their own events, not as a
            // change of the model. A host says it again when the modifiers change with the pointer at rest.
            case PointerPhase.Hover:
            {
                var character = CharacterAt(position);
                Hover.PointerAt(character);
                Definitions.PointerAt(character, modifiers);
                return false;
            }
            case PointerPhase.Exit:
                Hover.PointerLeft();
                Definitions.ClearLink();
                return false;
            default:
                return false;
        }
    }

    /// <inheritdoc />
    /// <remarks>The text cursor over the code, and the hand over the word ⌘ links to its definition (#1084).</remarks>
    public PointerCursor CursorAt(Point position) =>
        Definitions.OnLink(CharacterAt(position)) ? PointerCursor.Pointer : PointerCursor.Text;

    /// <summary>Whether <paramref name="point"/> is on a row that stands for a folded run.</summary>
    private bool OnPlaceholder(Point point)
    {
        if (Grid.Rows is not { } rows) return false;
        var row = (int)MathF.Floor((point.Y - Grid.Origin.Y) / Grid.Cell.Height);
        return row >= 0 && row < rows.RowCount && rows.RowAt(row).Kind == CodeRowKind.Placeholder;
    }

    // ---- editing ------------------------------------------------------------------------------

    /// <summary>Replaces a range with text — the primitive every other edit is written in, and the
    /// one an IDE calls to apply a refactor, a formatter or a language server's edit.</summary>
    public bool Apply(CodeRange range, string text) => Edit(range, text, false);

    /// <summary>
    /// The one door every change to the document goes through. <paramref name="typed"/> says a
    /// person typed it, which is what lets undo join it to the run before (see <see cref="CodeEdit.Typed"/>).
    /// <paramref name="after"/> is the selection the edit leaves, the caret at the end of what it wrote when
    /// none is given, and the history records it as the edit's selection after: redo of a line moved
    /// selects the lines again, where it came back to that caret alone.
    /// </summary>
    private bool Edit(CodeRange range, string text, bool typed, CodeRange? after = null)
    {
        if (ReadOnly) return false;
        // What reaches here with a break in it is a command making a line: a one-line document has none.
        if (SingleLine && (text.Contains('\n') || text.Contains('\r'))) return false;

        var ordered = new CodeRange(_document.Clamp(range.Start), _document.Clamp(range.End));
        var removed = _document.TextIn(ordered);
        if (removed.Length == 0 && text.Length == 0) return false;

        var before = _selection;
        var found = _step is null ? Selections : [];
        var next = _document.Replace(ordered, text, out var caret);

        _document = next;
        _selection = after is { } left ? OnElementEdges(left) : new CodeRange(caret);
        _revealVersion++;
        // The edit carries the text the document HOLDS, its line breaks as the document broke them.
        // Handed on raw, a pasted lone CR was one line to the history and two to the document, and
        // undo after pasting "x\ry" into "abc" left "a" and "ybc" (#600).
        var edit = new CodeEdit(ordered, removed, next.TextIn(new CodeRange(ordered.Start, caret)), before,
            _selection, typed);
        Took(edit);
        _desiredAdvance = -1;
        // Inside a command's step, the edit is heard with the others once the step is made.
        if (_step is { } step) step.Add(edit);
        else
        {
            // An edit made outside a command at every caret (an app's, a language server's) carries the
            // other carets, as it carries a problem.
            if (_others.Count > 0) CarryOthers(edit);
            History.Record(new CodeStep([edit], found, Selections));
            Raise(new CodeChange([edit]));
        }
        return true;
    }

    /// <summary>The carets besides the primary where they stand once <paramref name="edit"/> is made, made one
    /// where they meet.</summary>
    private void CarryOthers(CodeEdit edit)
    {
        var shift = new CodeShift(edit);
        for (var i = 0; i < _others.Count; i++)
            _others[i] = _others[i] with { Selection = shift.Carry(_others[i].Selection) };
        Merge();
    }

    /// <summary>The edits of the command being made while it makes several as ONE undo step (#1031); null
    /// otherwise, when every edit is a step of its own.</summary>
    private List<CodeEdit>? _step;

    /// <summary>
    /// Runs <paramref name="edits"/>, which make their edits through <see cref="Edit"/> one after another,
    /// and records what they made as one undo step, which undo takes back last first. Each edit brings the
    /// colours and the widths up to date as it is made, and <see cref="Changed"/> is raised once all are
    /// made, with all of them: a listener that edits while it hears them makes its edit on the text the
    /// step left, as a step of its own, where, raised in between, its edit moved the text the next edit's
    /// range was taken from, and that edit deleted the wrong line. Answers what <paramref name="edits"/>
    /// answers, or true once any edit is made; inside another step, it is part of that one.
    /// </summary>
    private bool AsOneStep(Func<bool> edits)
    {
        if (_step is not null) return edits();
        var step = new List<CodeEdit>();
        var before = _selection;
        var found = Selections;
        _step = step;
        _stepMoved = false;
        try
        {
            // An edit made is a step made, whatever the edits after it answered: the document changed.
            return edits() || step.Count > 0;
        }
        finally
        {
            _step = null;
            History.Record(new CodeStep(step, found, Selections));
            // A caret the command placed itself ends the run, once the step is recorded (see Select).
            if (_stepMoved) History.Break();
            if (step.Count > 0) Raise(new CodeChange(Heard(step, before)));
            else if (_stepMoved) SelectionChanged?.Invoke(_selection);
        }
    }

    /// <summary>Whether a command placed the primary caret itself while its step was being made.</summary>
    private bool _stepMoved;

    /// <summary>Where the next caret's text begins while a command runs at every caret, so a command that
    /// reaches forward, a word deleted to the right, stops short of it; null otherwise.</summary>
    private CodePosition? _ahead;

    /// <summary>
    /// Runs <paramref name="command"/>, written for the primary caret, at every caret (#1012): from the last
    /// to the first, so each runs on text no caret before it in the document has moved yet, and as ONE undo
    /// step. Each caret stands where its own run left it, carried through the edits the carets before it
    /// made afterwards. With one caret, it is the command.
    /// </summary>
    private bool AtEveryCaret(Func<bool> command)
    {
        if (_others.Count == 0) return command();
        var carets = CaretsInOrder(out var primary);
        var units = new List<List<CodeCaret>>();
        foreach (var caret in carets) units.Add(new List<CodeCaret> { caret });
        return AtEvery(units, primary, 0, unit =>
        {
            _selection = units[unit][0].Selection;
            _desiredAdvance = units[unit][0].Advance;
            var made = command();
            return (made, new List<CodeCaret> { new CodeCaret(_selection, _desiredAdvance) });
        });
    }

    /// <summary>
    /// Runs <paramref name="command"/>, a line command, once for each block of carets (#1012): the carets
    /// whose lines, by <paramref name="lines"/>, share a line make one block, and so do the ones whose lines
    /// only follow each other when <paramref name="touching"/>, as a line moved past another block's line
    /// would move that block's text. The command is handed the block's carets, in document order, makes its
    /// edits, and answers where each caret stands in the document it left, or null when it changed nothing.
    /// From the last block to the first, as ONE undo step; with one caret, its lines are the one block.
    /// </summary>
    private bool AtEveryBlock(Func<CodeRange, (int First, int Last)> lines, bool touching,
        Func<List<CodeCaret>, List<CodeCaret>?> command)
    {
        var carets = CaretsInOrder(out var primary);
        var units = new List<List<CodeCaret>>();
        var last = -1;
        var primaryUnit = 0;
        var primaryIndex = 0;
        for (var i = 0; i < carets.Count; i++)
        {
            var taken = lines(carets[i].Selection);
            if (units.Count > 0 && taken.First <= last + (touching ? 1 : 0)) units[^1].Add(carets[i]);
            else units.Add(new List<CodeCaret> { carets[i] });
            if (taken.Last > last) last = taken.Last;
            if (i == primary)
            {
                primaryUnit = units.Count - 1;
                primaryIndex = units[^1].Count - 1;
            }
        }
        return AtEvery(units, primaryUnit, primaryIndex, unit =>
        {
            var left = command(units[unit]);
            return left is null ? (false, units[unit]) : (true, left);
        });
    }

    /// <summary>The lines a block of <paramref name="carets"/> takes, from the first caret's first line to the
    /// furthest last line, as a line operation takes them (<see cref="SelectedLines"/>).</summary>
    private static (int First, int Last) BlockLines(List<CodeCaret> carets)
    {
        var first = int.MaxValue;
        var last = -1;
        foreach (var caret in carets)
        {
            var taken = SelectedLinesOf(caret.Selection);
            if (taken.First < first) first = taken.First;
            if (taken.Last > last) last = taken.Last;
        }
        return (first, last);
    }

    /// <summary>Every caret, the primary among them, in document order, and the primary's place in it.</summary>
    private List<CodeCaret> CaretsInOrder(out int primary)
    {
        var carets = new List<CodeCaret>(_others);
        primary = 0;
        while (primary < carets.Count && carets[primary].Selection.Start < _selection.Start) primary++;
        carets.Insert(primary, new CodeCaret(_selection, _desiredAdvance));
        return carets;
    }

    /// <summary>
    /// Runs <paramref name="run"/> for each unit of carets, a caret or a block, from the last unit to the
    /// first, as ONE undo step (#1012), and places the carets each run answered (see <see cref="Place"/>).
    /// A unit whose text a later unit's edit already took is not run: its carets go where that edit left
    /// their text, and are made one with the caret that took it, where running it again on the text the
    /// other left took a word too many.
    /// </summary>
    private bool AtEvery(List<List<CodeCaret>> units, int primaryUnit, int primaryIndex,
        Func<int, (bool Made, List<CodeCaret> Left)> run) =>
        AsOneStep(() =>
        {
            // Cleared once the step has taken every caret as the ones it found: each unit runs as the only
            // one, and an edit it makes carries no other caret.
            _others.Clear();
            var step = _step!;
            var count = units.Count;
            var left = new List<List<CodeCaret>>();
            var from = new List<int>();
            var to = new List<int>();
            for (var unit = 0; unit < count; unit++)
            {
                left.Add(units[unit]);
                from.Add(0);
                to.Add(0);
            }
            var any = false;
            var reached = false;
            var earliest = CodePosition.Start;
            try
            {
                for (var unit = count - 1; unit >= 0; unit--)
                {
                    from[unit] = step.Count;
                    to[unit] = step.Count;
                    var carets = units[unit];
                    if (reached && earliest < carets[^1].Selection.End)
                    {
                        var carried = new List<CodeCaret>();
                        var shifts = new List<CodeShift>();
                        foreach (var edit in step) shifts.Add(new CodeShift(edit));
                        foreach (var caret in carets)
                        {
                            var range = caret.Selection;
                            foreach (var shift in shifts) range = shift.Carry(range);
                            carried.Add(new CodeCaret(range, -1));
                        }
                        left[unit] = carried;
                        continue;
                    }
                    _ahead = unit + 1 < count ? left[unit + 1][0].Selection.Start : null;
                    var (made, placed) = run(unit);
                    any = any || made;
                    left[unit] = placed;
                    to[unit] = step.Count;
                    for (var i = from[unit]; i < to[unit]; i++)
                    {
                        if (reached && step[i].Range.Start >= earliest) continue;
                        earliest = step[i].Range.Start;
                        reached = true;
                    }
                }
            }
            finally
            {
                // Never left behind for a command at one caret, whatever a run threw.
                _ahead = null;
            }
            Place(left, from, to, primaryUnit, primaryIndex);
            return any;
        });

    /// <summary>
    /// Places the carets a command left at every unit, <paramref name="left"/>, each in the document as the
    /// units after it left it: carried through the edits the units before it made, which all lie before it,
    /// in one pass. A unit's edits move what follows them by a number of lines, and the rest of their last
    /// line by a number of columns; composed from the first unit on, that is one line, one line count and
    /// one column count, so ⇧⌘L over thousands of words places them all in time linear in their number.
    /// Then the carets that meet are made one.
    /// </summary>
    private void Place(List<List<CodeCaret>> left, List<int> from, List<int> to, int primaryUnit, int primaryIndex)
    {
        var step = _step!;
        var placed = new List<CodeCaret>();
        var primary = default(CodeCaret);
        // What the units before this one did, as a map from the document this unit left to the one the
        // command leaves, for whatever follows them: lines move by `lines`, and the rest of line `shifted`
        // by `columns`.
        var shifted = -1;
        var lines = 0;
        var columns = 0;
        for (var unit = 0; unit < left.Count; unit++)
        {
            var carets = left[unit];
            for (var i = 0; i < carets.Count; i++)
            {
                var anchor = carets[i].Selection.Anchor;
                var focus = carets[i].Selection.Focus;
                var caret = carets[i] with
                {
                    Selection = new CodeRange(
                        new CodePosition(anchor.Line + lines, anchor.Column + (anchor.Line == shifted ? columns : 0)),
                        new CodePosition(focus.Line + lines, focus.Column + (focus.Line == shifted ? columns : 0))),
                };
                // A block made one of its carets answers fewer carets than it was handed: the primary is
                // then the first it answered.
                if (unit == primaryUnit && i == (primaryIndex < carets.Count ? primaryIndex : 0)) primary = caret;
                else placed.Add(caret);
            }
            if (unit + 1 == left.Count) break;
            // Where this unit's own edits take the start of the next unit's text.
            var probe = left[unit + 1][0].Selection.Start;
            var image = probe;
            for (var i = from[unit]; i < to[unit]; i++) image = step[i].Carry(new CodeRange(image)).Start;
            columns = image.Column - probe.Column + (image.Line == shifted ? columns : 0);
            lines += image.Line - probe.Line;
            shifted = probe.Line;
        }

        // Held to the document the command left, and to its text elements' edges, as an edit's selection is.
        _selection = OnElementEdges(primary.Selection);
        _desiredAdvance = primary.Advance;
        _others.Clear();
        foreach (var caret in placed) _others.Add(caret with { Selection = OnElementEdges(caret.Selection) });
        Merge();
    }

    /// <summary>The changes made and not heard yet, in the order made, while <see cref="Changed"/> is being
    /// raised, and whether any of them moved the selection.</summary>
    private readonly List<CodeChange> _unheard = [];
    private bool _raising;
    private bool _unheardMoved;

    /// <summary>
    /// Raises <see cref="Changed"/> with <paramref name="change"/>, and then, when <paramref name="moved"/>,
    /// <see cref="SelectionChanged"/>, with the selection as it stands. A change a listener makes while it
    /// hears one waits for it, and every listener hears it after it: raised at once, the listeners after
    /// that one heard it before the change it answered, and carried a range through the two in the wrong
    /// order.
    /// </summary>
    private void Raise(CodeChange change, bool moved = true)
    {
        _unheard.Add(change);
        _unheardMoved = _unheardMoved || moved;
        if (_raising) return;
        _raising = true;
        try
        {
            for (var i = 0; i < _unheard.Count; i++) Changed?.Invoke(_unheard[i]);
        }
        finally
        {
            _unheard.Clear();
            _raising = false;
        }
        if (!_unheardMoved) return;
        _unheardMoved = false;
        SelectionChanged?.Invoke(_selection);
    }

    /// <summary><paramref name="made"/> as a listener hears them: each with the selection the command found,
    /// <paramref name="before"/>, and the one it left, where each held the selection of the moment it was
    /// made, which no listener saw, or the selection the history recorded for it, long gone.</summary>
    private List<CodeEdit> Heard(IReadOnlyList<CodeEdit> made, CodeRange before)
    {
        var heard = new List<CodeEdit>();
        foreach (var edit in made) heard.Add(edit with { SelectionBefore = before, SelectionAfter = _selection });
        return heard;
    }

    /// <summary>Types text at every caret, replacing each selection — including a paste.</summary>
    public bool Insert(string text) => AtEveryCaret(() => Edit(_selection, text, false));

    /// <summary>
    /// Types one character at every caret, with the pairing behaviours a code editor is expected to have:
    /// an opening bracket auto-closes, a closing bracket typed over its own auto-inserted twin steps
    /// over it instead of doubling it, and a quote around a selection wraps rather than replaces.
    /// </summary>
    public bool Type(char c) => AtEveryCaret(() => TypeAtCaret(c));

    /// <summary><see cref="Type"/> at the primary caret alone.</summary>
    private bool TypeAtCaret(char c)
    {
        if (ReadOnly) return false;
        var language = LanguageAtCaret;
        var rules = RulesAtCaret;

        // Wrapping a selection in a pair keeps the selection — that is the point of doing it.
        if (!_selection.IsEmpty)
        {
            foreach (var (open, close) in rules.Brackets)
            {
                if (c != open) continue;
                var text = _document.TextIn(_selection);
                return Edit(_selection, open + text + close, true);
            }
            foreach (var quote in rules.Quotes)
            {
                if (c != quote) continue;
                var text = _document.TextIn(_selection);
                return Edit(_selection, quote + text + quote, true);
            }
        }

        var line = _document.Line(Caret.Line);
        var after = Caret.Column < line.Length ? line[Caret.Column] : '\0';

        // Typing the closing half over the one that was auto-inserted just steps over it.
        foreach (var (_, close) in rules.Brackets)
        {
            if (c == close && after == close)
            {
                Select(new CodeRange(Caret with { Column = Caret.Column + 1 }), keepCell: false);
                return true;
            }
        }
        foreach (var quote in rules.Quotes)
        {
            if (c == quote && after == quote)
            {
                Select(new CodeRange(Caret with { Column = Caret.Column + 1 }), keepCell: false);
                return true;
            }
        }

        // Auto-close, but only where a closing character would not be in the way of real text.
        foreach (var (open, close) in rules.Brackets)
        {
            if (c != open) continue;
            if (after == '\0' || char.IsWhiteSpace(after) || rules.Brackets.Any(p => p.Close == after))
            {
                if (!Edit(_selection, $"{open}{close}", true)) return false;
                Select(new CodeRange(Caret with { Column = Caret.Column - 1 }), keepCell: false);
                return true;
            }
        }
        foreach (var quote in rules.Quotes)
        {
            if (c != quote) continue;
            var before = Caret.Column > 0 ? line[Caret.Column - 1] : '\0';
            // Never inside a word: an apostrophe in `don't` is not an opening quote. Nor after another one, where it goes on with a
            // run: the three that open a fence or a raw string.
            if (before == quote || CodeDocument.IsWordChar(before) || CodeDocument.IsWordChar(after)) break;
            if (after == '\0' || char.IsWhiteSpace(after))
            {
                if (!Edit(_selection, $"{quote}{quote}", true)) return false;
                Select(new CodeRange(Caret with { Column = Caret.Column - 1 }), keepCell: false);
                return true;
            }
        }

        // What closes a block, typed where only indentation stands before it, steps back one level, to the block it
        // closes: what the language says closes one, and nothing read. The document's own language is asked too, whose
        // tag is what closes a script. A word steps back when Enter leaves it (IndentLeft): `fi` may go on into `file`.
        if (_selection.IsEmpty && !CodeDocument.IsWordChar(c))
        {
            var head = line[..Caret.Column];
            var indent = head.Length - head.TrimStart().Length;
            if (indent > 0 && (Closes(language, head[indent..], c) || Closes(Highlighter.Language, head[indent..], c)))
            {
                var off = StepOff(head, rules);
                return Edit(new CodeRange(new CodePosition(Caret.Line, 0), Caret), head[off..] + c, true);
            }
        }

        return Edit(_selection, c.ToString(), true);
    }

    /// <summary>The language the primary caret is in: the document's, or the one held there (<see cref="CodeHighlighter.LanguageAt"/>).</summary>
    private ICodeLanguage LanguageAtCaret => Highlighter.LanguageAt(_document, Caret);

    /// <summary>What <see cref="LanguageAtCaret"/> is edited by.</summary>
    private CodeLanguageRules RulesAtCaret => LanguageAtCaret.Rules;

    /// <summary>Whether <paramref name="c"/> is what makes <paramref name="head"/> close a block.</summary>
    private static bool Closes(ICodeLanguage language, string head, char c) => !language.ClosesBlock(head) && language.ClosesBlock(head + c);

    /// <summary>
    /// Enter, at every caret, with the indentation a reader expects: the new line inherits the current
    /// one's, and gains a level when the line ends on something that opens one. Between a pair — the
    /// caret sitting inside <c>{}</c> — it opens the block and puts the closing brace on its own line. A line
    /// of a list goes on with the list, and one with nothing after its mark ends it. A line that is the word that
    /// closes a block, <c>end</c>, steps back as it is left.
    /// </summary>
    public bool InsertNewLine() => AtEveryCaret(NewLineAtCaret);

    /// <summary><see cref="InsertNewLine"/> at the primary caret alone.</summary>
    private bool NewLineAtCaret()
    {
        if (ReadOnly) return false;
        // The line's language, and not the caret's: after the tag that opens a script the caret is in the script, and the block
        // that opens there is the page's.
        var language = Highlighter.LanguageOf(_document, Caret.Line);
        var line = _document.Line(Caret.Line);
        var indent = _document.IndentOf(Caret.Line);
        var step = IndentStep(language.Rules);
        var before = line[..Math.Min(Caret.Column, line.Length)];
        var afterCaret = Caret.Column < line.Length ? line[Caret.Column..].TrimStart() : string.Empty;

        var mark = language.Continues(before);
        if (mark is null)
        {
            if (_selection.IsEmpty && afterCaret.Length == 0)
                return Edit(new CodeRange(new CodePosition(Caret.Line, indent.Length), Caret), string.Empty, false);
            mark = language.Continues(line) ?? string.Empty;
        }

        var state = Highlighter.StateOf(_document, Caret.Line, language);
        var opens = language.OpensBlock(before, state);
        if (opens && language.ClosesBlock(afterCaret))
        {
            // Between the pair: an empty indented line, and the closer drops below it.
            if (!Edit(_selection, $"\n{indent}{step}\n{indent}", false)) return false;
            Select(new CodeRange(new CodePosition(Caret.Line - 1, indent.Length + step.Length)), keepCell: false);
            return true;
        }
        var left = afterCaret.Length == 0 && _selection.IsEmpty ? IndentLeft(language, Caret.Line) : indent;
        var next = left + (opens ? step : string.Empty);
        if (language.EndsBlock(before, state)) next = next[StepOff(next, language.Rules)..];
        return left == indent
            ? Edit(_selection, "\n" + next + mark, false)
            : Edit(new CodeRange(new CodePosition(Caret.Line, 0), Caret), left + before[indent.Length..] + "\n" + next + mark, false);
    }

    /// <summary>
    /// The indentation Enter leaves <paramref name="line"/> with: the one of the line that opened its block, when it starts with a word that
    /// closes one and stands deeper than that line, and its own in any other case.
    /// </summary>
    private string IndentLeft(ICodeLanguage language, int line)
    {
        var own = _document.IndentOf(line);
        var text = _document.Line(line)[own.Length..];
        if (own.Length == 0 || text.Length == 0 || !CodeDocument.IsWordChar(text[0]) || !language.ClosesBlock(text)) return own;
        // Up the lines no deeper than the last one looked at, past the blocks that closed on the way.
        var width = CellsOf(own);
        var depth = width;
        var closed = 0;
        for (var above = line - 1; above >= 0; above--)
        {
            var indent = _document.IndentOf(above);
            var cells = CellsOf(indent);
            if (cells > depth || indent.Length == _document.Line(above).Length) continue;
            if (Highlighter.LanguageOf(_document, above) != language) return own;
            depth = cells;
            closed -= language.BlocksOf(_document.Line(above), text);
            if (closed < 0) return cells < width ? indent : own;
        }
        return own;

        int CellsOf(string indent) => CodeLineCells.WidthOf(indent, language.Rules.IndentWidth);
    }

    /// <summary>One step of indentation, as Tab writes it in a language: its spaces, or a tab.</summary>
    private static string IndentStep(CodeLanguageRules rules) => rules.InsertSpaces ? new string(' ', rules.IndentWidth) : "\t";

    /// <summary>Backspace, at every caret: the selection if there is one, else the character before the
    /// caret — and a whole indent step when the caret sits in leading whitespace, because that is what put
    /// it there.</summary>
    public bool DeleteBackward(CodeMotion motion = CodeMotion.Character) =>
        AtEveryCaret(() => DeleteBackwardAtCaret(motion));

    /// <summary><see cref="DeleteBackward"/> at the primary caret alone.</summary>
    private bool DeleteBackwardAtCaret(CodeMotion motion)
    {
        if (ReadOnly) return false;
        if (!_selection.IsEmpty) return Edit(_selection, string.Empty, false);

        if (motion == CodeMotion.Word)
        {
            var start = MoveTo(Caret, CodeMotion.Word, CodeDirection.Backward);
            return Edit(new CodeRange(start, Caret), string.Empty, false);
        }

        // Everything left of the caret on its line (⌘⌫). At column zero there is nothing to its left
        // on this line, so it joins the line above, as a plain Backspace would.
        if (motion == CodeMotion.LineBoundary && Caret.Column > 0)
            return Edit(new CodeRange(Caret with { Column = 0 }, Caret), string.Empty, false);

        var rules = RulesAtCaret;
        var line = _document.Line(Caret.Line);
        var indent = _document.IndentOf(Caret.Line).Length;
        if (Caret.Column > 0 && Caret.Column <= indent && rules.InsertSpaces)
        {
            // Back to the previous stop ON SCREEN, over a tab in the indent too.
            var width = rules.IndentWidth;
            var cells = CellsOf(Caret.Line).WithoutHints;
            var cell = cells.CellOf(Caret.Column);
            var stop = cell % width == 0 ? cell - width : cell - cell % width;
            return Edit(new CodeRange(Caret with { Column = cells.ColumnAt(stop) }, Caret), string.Empty, false);
        }

        // Deleting the opening half of an auto-inserted pair takes the closing half with it.
        if (Caret.Column > 0 && Caret.Column < line.Length)
        {
            var before = line[Caret.Column - 1];
            var after = line[Caret.Column];
            var paired = rules.Brackets.Any(p => p.Open == before && p.Close == after)
                || (rules.Quotes.Contains(before) && before == after);
            if (paired)
            {
                return Edit(new CodeRange(Caret with { Column = Caret.Column - 1 },
                    Caret with { Column = Caret.Column + 1 }), string.Empty, false);
            }
        }

        var previous = Before(Caret);
        return previous != Caret && Edit(new CodeRange(previous, Caret), string.Empty, false);
    }

    /// <summary>Delete forward, at every caret — the key labelled Delete on a full keyboard, fn+Backspace on
    /// a Mac.</summary>
    public bool DeleteForward(CodeMotion motion = CodeMotion.Character) =>
        AtEveryCaret(() => DeleteForwardAtCaret(motion));

    /// <summary><see cref="DeleteForward"/> at the primary caret alone. With several carets it stops where the
    /// next caret's text begins, as VS Code keeps the first of two deletions that would overlap: a word
    /// deleted to the right otherwise ran on into the text the next caret's own deletion had joined to it.</summary>
    private bool DeleteForwardAtCaret(CodeMotion motion)
    {
        if (ReadOnly) return false;
        if (!_selection.IsEmpty) return Edit(_selection, string.Empty, false);

        var to = motion == CodeMotion.Word
            ? MoveTo(Caret, CodeMotion.Word, CodeDirection.Forward)
            : After(Caret);
        if (_ahead is { } ahead && to > ahead) to = ahead < Caret ? Caret : ahead;
        return to != Caret && Edit(new CodeRange(Caret, to), string.Empty, false);
    }

    // ---- indentation and comments -------------------------------------------------------------

    /// <summary>
    /// Tab. With a selection it indents every line it touches (that is what Tab means in an
    /// editor); with a caret it inserts one step — to the NEXT tab stop, not a fixed number of
    /// spaces, so a column stays a column. With several carets, a step at each while none selects
    /// anything, and every caret's lines indented once any does.
    /// </summary>
    public bool Indent()
    {
        if (ReadOnly) return false;
        if (!_selection.IsEmpty) return ShiftLines(add: true);
        foreach (var other in _others)
            if (!other.Selection.IsEmpty) return ShiftLines(add: true);
        return AtEveryCaret(IndentAtCaret);
    }

    /// <summary>One step of indentation typed at the primary caret alone.</summary>
    private bool IndentAtCaret()
    {
        var rules = RulesAtCaret;
        if (!rules.InsertSpaces) return Edit(_selection, "\t", false);
        // The stop is ON SCREEN: counted in columns, a caret after a tab or a wide character
        // stopped short of it or ran past it.
        var width = rules.IndentWidth;
        var cell = CellsOf(Caret.Line).WithoutHints.CellOf(Caret.Column);
        return Edit(_selection, new string(' ', width - cell % width), false);
    }

    /// <summary>Shift+Tab: takes one step off every selected line, and off the caret's line when
    /// there is no selection.</summary>
    public bool Outdent() => !ReadOnly && ShiftLines(add: false);

    /// <summary>
    /// Tab and Shift+Tab over lines: every caret's lines gain or lose one step at column 0, each block of
    /// lines once, an edit a line, so a problem on a line travels with its text, where one replacement of
    /// every line took it to the replacement's ends. Claimed whatever it changed, so Shift+Tab with nothing
    /// to take off stays in the editor.
    /// </summary>
    private bool ShiftLines(bool add)
    {
        AtEveryBlock(SelectedLinesOf, touching: false, carets => ShiftBlock(carets, add));
        return true;
    }

    /// <summary>One block's lines shifted: what each line gains (Tab) or loses (Shift+Tab), all of it at
    /// column 0, and each selection's two ends moved by their OWN line's change, which is what keeps it what
    /// it was. Null when no line changes.</summary>
    private List<CodeCaret>? ShiftBlock(List<CodeCaret> carets, bool add)
    {
        var (first, last) = BlockLines(carets);
        var rules = Highlighter.LanguageOf(_document, first).Rules;
        var step = IndentStep(rules);
        var changes = new List<int>();
        var changed = false;
        for (var line = first; line <= last; line++)
        {
            var text = _document.Line(line);
            var change = add ? (text.Length == 0 ? 0 : step.Length) : StepOff(text, rules);
            changes.Add(change);
            changed = changed || change > 0;
        }
        if (!changed) return null;
        // The last line first, so each edit is made on lines no edit before it moved.
        for (var line = last; line >= first; line--)
        {
            var change = changes[line - first];
            if (change == 0) continue;
            var start = new CodePosition(line, 0);
            if (add) Edit(new CodeRange(start), step, false);
            else Edit(new CodeRange(start, new CodePosition(line, change)), string.Empty, false);
        }
        var left = new List<CodeCaret>();
        foreach (var caret in carets)
        {
            left.Add(caret with
            {
                Selection = new CodeRange(ShiftedBy(caret.Selection.Anchor, first, last, changes, add),
                    ShiftedBy(caret.Selection.Focus, first, last, changes, add)),
            });
        }
        return left;
    }

    /// <summary>Where a selection's end goes when the lines it may be on gained or lost
    /// <paramref name="changes"/> at column 0 (see <see cref="Shifted"/>).</summary>
    private static CodePosition ShiftedBy(CodePosition position, int first, int last, List<int> changes,
        bool add)
    {
        if (position.Line < first || position.Line > last) return position;
        var change = changes[position.Line - first];
        return new CodePosition(position.Line,
            add ? Shifted(position.Column, 0, 0, change) : Shifted(position.Column, 0, change, 0));
    }

    /// <summary>
    /// Where <paramref name="column"/> ends up after its line had <paramref name="removed"/> units
    /// taken out at <paramref name="at"/> and <paramref name="inserted"/> put in there: before the
    /// change it stays, inside what went it lands where that began, after it it moves with the text.
    /// A column exactly at <paramref name="at"/> stays before what was put in, which is what keeps a
    /// selection of whole lines whole when they are indented.
    /// </summary>
    private static int Shifted(int column, int at, int removed, int inserted) =>
        column <= at ? column : column < at + removed ? at : column - removed + inserted;

    /// <summary>How much of one step of indentation <paramref name="text"/> begins with: a tab is a
    /// whole step, and a line indented by fewer spaces than a step gives up all of them.</summary>
    private static int StepOff(string text, CodeLanguageRules rules)
    {
        if (text.Length > 0 && text[0] == '\t') return 1;
        var off = 0;
        while (off < text.Length && off < rules.IndentWidth && text[off] == ' ') off++;
        return off;
    }

    /// <summary>
    /// ⌘/ — comments every caret's lines, or un-comments them when they are ALL commented already, each
    /// block of lines deciding for itself, as each of VS Code's cursors does, in the language its first line is
    /// written in. An edit a line, so a problem travels with its text. A language with a block comment alone gets
    /// one around the lines, and one with neither does nothing, which is the only correct answer for JSON.
    /// </summary>
    public bool ToggleLineComment()
    {
        if (!CanExecute(CodeCommand.ToggleLineComment)) return false;
        AtEveryBlock(SelectedLinesOf, touching: false, CommentLines);
        return true;
    }

    private static bool HasComment(CodeLanguageRules rules) => rules.LineComment is not null || rules.BlockComment is not null;

    /// <summary>One block's lines commented as their language does it. Null when no line changes.</summary>
    private List<CodeCaret>? CommentLines(List<CodeCaret> carets)
    {
        var (first, last) = BlockLines(carets);
        var rules = Highlighter.LanguageOf(_document, first).Rules;
        var page = Rules;
        // The page's own comment comes off a line it made another language's: the tag that closes a script, commented, is the script's.
        if (page.LineComment is null && page.BlockComment is { } around && IsWrapped(first, last, around.Open, around.Close)) rules = page;
        if (rules.LineComment is { } marker) return CommentBlock(carets, marker);
        return rules.BlockComment is { } marks ? WrapInComment(carets, first, last, marks.Open, marks.Close) : null;
    }

    /// <summary>Whether the lines from <paramref name="first"/> to <paramref name="last"/> are one comment, from the first character that
    /// is no space to the last. Two of them with code between are not. The marks are counted, since the command puts one around lines
    /// that hold another, and takes it back off.</summary>
    private bool IsWrapped(int first, int last, string open, string close)
    {
        var depth = 0;
        var end = _document.Line(last).TrimEnd().Length;
        for (var line = first; line <= last; line++)
        {
            var text = _document.Line(line);
            var at = line == first ? _document.IndentOf(first).Length : 0;
            while (at < text.Length)
            {
                if (string.CompareOrdinal(text, at, open, 0, open.Length) == 0)
                {
                    depth++;
                    at += open.Length;
                }
                else if (depth == 0) return false;
                else if (string.CompareOrdinal(text, at, close, 0, close.Length) == 0)
                {
                    at += close.Length;
                    depth--;
                    if (line == last && at == end) return true;
                    if (depth == 0) return false;
                }
                else at++;
            }
        }
        return false;
    }

    /// <summary>The lines from <paramref name="first"/> to <paramref name="last"/> in one comment, from the first character of the
    /// first that is no space to the end of the last, or out of it when they already are.</summary>
    private List<CodeCaret> WrapInComment(List<CodeCaret> carets, int first, int last, string open, string close)
    {
        var start = new CodePosition(first, _document.IndentOf(first).Length);
        var end = new CodePosition(last, _document.Line(last).TrimEnd().Length);
        if (end < start) end = start;
        var head = _document.Line(first)[start.Column..];
        var tail = _document.Line(last)[..end.Column];
        var room = first == last ? end.Column - start.Column : int.MaxValue;
        var wrapped = IsWrapped(first, last, open, close);

        // How many of each line the opening mark and the closing one put in, or take out, at the two places.
        var opening = open.Length + 1;
        var closing = close.Length + 1;
        if (wrapped)
        {
            if (head.Length <= open.Length || head[open.Length] != ' ') opening--;
            if (room < opening + closing || tail.Length <= close.Length || tail[^(close.Length + 1)] != ' ') closing--;
            Edit(new CodeRange(end with { Column = end.Column - closing }, end), string.Empty, false);
            Edit(new CodeRange(start, start with { Column = start.Column + opening }), string.Empty, false);
        }
        else
        {
            Edit(new CodeRange(end), " " + close, false);
            Edit(new CodeRange(start), open + " ", false);
        }

        var left = new List<CodeCaret>();
        foreach (var caret in carets)
            left.Add(caret with { Selection = new CodeRange(Moved(caret.Selection.Anchor), Moved(caret.Selection.Focus)) });
        return left;

        CodePosition Moved(CodePosition position)
        {
            var column = position.Column;
            if (position.Line == last && wrapped) column = Shifted(column, end.Column - closing, closing, 0);
            if (position.Line != first) return position with { Column = column };
            // What stands where the comment opens goes in it with the text it stands before.
            if (!wrapped) return position with { Column = column < start.Column ? column : column + opening };
            return position with { Column = Shifted(column, start.Column, opening, 0) };
        }
    }

    /// <summary>One block's lines commented, or un-commented when every one of them that holds text is.
    /// Null when no line changes.</summary>
    private List<CodeCaret>? CommentBlock(List<CodeCaret> carets, string marker)
    {
        var (first, last) = BlockLines(carets);
        var allCommented = true;
        for (var line = first; line <= last; line++)
        {
            var text = _document.Line(line).TrimStart();
            if (text.Length == 0) continue;
            if (!text.StartsWith(marker, StringComparison.Ordinal)) { allCommented = false; break; }
        }

        // Each line's change as (where, how much went, how much came), so the selections' ends can follow
        // their own line's markers instead of collapsing to the caret an edit leaves.
        var ats = new List<int>();
        var removals = new List<int>();
        var insertions = new List<int>();
        for (var line = first; line <= last; line++)
        {
            var text = _document.Line(line);
            if (allCommented)
            {
                var at = text.IndexOf(marker, StringComparison.Ordinal);
                if (at < 0)
                {
                    ats.Add(0);
                    removals.Add(0);
                    insertions.Add(0);
                    continue;
                }
                var after = at + marker.Length;
                if (after < text.Length && text[after] == ' ') after++;
                ats.Add(at);
                removals.Add(after - at);
                insertions.Add(0);
            }
            else
            {
                ats.Add(text.Length == 0 ? 0 : _document.IndentOf(line).Length);
                removals.Add(0);
                insertions.Add(marker.Length + 1);
            }
        }

        var changed = false;
        // The last line first, so each edit is made on lines no edit before it moved.
        for (var line = last; line >= first; line--)
        {
            var index = line - first;
            if (removals[index] == 0 && insertions[index] == 0) continue;
            changed = true;
            var at = new CodePosition(line, ats[index]);
            Edit(new CodeRange(at, at with { Column = ats[index] + removals[index] }),
                insertions[index] > 0 ? marker + " " : string.Empty, false);
        }
        if (!changed) return null;
        var left = new List<CodeCaret>();
        foreach (var caret in carets)
        {
            left.Add(caret with
            {
                Selection = new CodeRange(Commented(caret.Selection.Anchor, first, last, ats, removals, insertions),
                    Commented(caret.Selection.Focus, first, last, ats, removals, insertions)),
            });
        }
        return left;
    }

    /// <summary>Where a selection's end goes when the lines it may be on had their markers put in
    /// or taken out (see <see cref="Shifted"/>).</summary>
    private static CodePosition Commented(CodePosition position, int first, int last, List<int> ats,
        List<int> removals, List<int> insertions)
    {
        if (position.Line < first || position.Line > last) return position;
        var index = position.Line - first;
        return new CodePosition(position.Line,
            Shifted(position.Column, ats[index], removals[index], insertions[index]));
    }

    // ---- movement -----------------------------------------------------------------------------

    /// <summary>
    /// Moves the caret, optionally EXTENDING the selection — the one method behind every arrow,
    /// Home, End, PageUp and their shifted twins. Every caret moves, each by its own line and the cell it
    /// aims at, and the carets that meet are made one.
    /// </summary>
    public void Move(CodeMotion motion, CodeDirection direction, bool extend = false, int pageLines = 20) =>
        AtEveryCaret(() =>
        {
            MoveCaret(motion, direction, extend, pageLines);
            return true;
        });

    /// <summary><see cref="Move"/> for the primary caret alone.</summary>
    private void MoveCaret(CodeMotion motion, CodeDirection direction, bool extend, int pageLines)
    {
        // A plain arrow with a selection collapses to its edge rather than moving from the caret —
        // pressing → with text selected puts you after it, not one character further on.
        if (!extend && !_selection.IsEmpty && motion == CodeMotion.Character)
        {
            Select(new CodeRange(direction == CodeDirection.Forward ? _selection.End : _selection.Start), keepCell: false);
            return;
        }

        var target = MoveTo(Caret, motion, direction, pageLines);
        Select(extend ? _selection with { Focus = target } : new CodeRange(target),
            keepCell: motion is CodeMotion.Line or CodeMotion.Page);
    }

    /// <summary>Where a movement LANDS, without moving anything — an IDE computing a jump.</summary>
    public CodePosition MoveTo(CodePosition from, CodeMotion motion, CodeDirection direction,
        int pageLines = 20)
    {
        var forward = direction == CodeDirection.Forward;
        switch (motion)
        {
            case CodeMotion.Character:
                _desiredAdvance = -1;
                return forward ? After(from) : Before(from);

            case CodeMotion.Word:
                _desiredAdvance = -1;
                return WordStep(from, forward);

            case CodeMotion.Line:
            {
                // The remembered ADVANCE is what makes a run of ↓ through ragged lines come back to
                // where it started instead of collapsing to the shortest one, and what keeps it in
                // the same place on screen across a line indented with tabs, or written in a face
                // whose characters are not one width.
                if (_desiredAdvance < 0) _desiredAdvance = AdvanceOf(from.Line, from.Column);
                var line = VisibleLineFrom(from.Line, forward ? 1 : -1);
                return new CodePosition(line, ColumnAtAdvance(line, _desiredAdvance));
            }

            case CodeMotion.Page:
            {
                if (_desiredAdvance < 0) _desiredAdvance = AdvanceOf(from.Line, from.Column);
                var line = VisibleLineFrom(from.Line, forward ? pageLines : -pageLines);
                return new CodePosition(line, ColumnAtAdvance(line, _desiredAdvance));
            }

            case CodeMotion.LineBoundary:
                _desiredAdvance = -1;
                return forward ? _document.LineEnd(from) : _document.LineStart(from);

            default:
                _desiredAdvance = -1;
                return forward ? _document.End : CodePosition.Start;
        }
    }

    /// <summary>
    /// The line <paramref name="steps"/> lines of the VIEW away from <paramref name="line"/>: lines a
    /// fold hides are not counted and not landed on, as an editor steps over a fold, and a step past
    /// either end stops at the last line that is drawn. With no rows every line is drawn, and a step
    /// is a line.
    /// </summary>
    private int VisibleLineFrom(int line, int steps)
    {
        var last = _document.LineCount - 1;
        if (Grid.Rows is not { } rows) return Math.Clamp(line + steps, 0, last);
        var direction = steps < 0 ? -1 : 1;
        var here = line;
        var left = Math.Abs(steps);
        for (var next = line + direction; left > 0 && next >= 0 && next <= last; next += direction)
        {
            if (!rows.IsVisible(next)) continue;
            here = next;
            left--;
        }
        return here;
    }

    /// <summary>
    /// A word step, over whole TEXT ELEMENTS: an element is a word character when its first character
    /// is, so the accent written as a mark after its letter belongs to the letter's word. It read one
    /// unit at a time and stopped between the e of a decomposed café and its accent, a column no
    /// caret should hold.
    /// </summary>
    private CodePosition WordStep(CodePosition from, bool forward)
    {
        var here = _document.Clamp(from);
        var line = _document.Line(here.Line);
        var cells = CellsOf(here.Line);

        if (forward)
        {
            if (here.Column >= line.Length) return After(here);
            var i = here.Column;
            // Skip what we are on, then the whitespace after it — one press lands on the next word.
            if (CodeDocument.IsWordChar(line[i]))
                while (i < line.Length && CodeDocument.IsWordChar(line[i])) i = cells.Next(i);
            else if (!char.IsWhiteSpace(line[i]))
                while (i < line.Length && !CodeDocument.IsWordChar(line[i])
                       && !char.IsWhiteSpace(line[i])) i = cells.Next(i);
            while (i < line.Length && char.IsWhiteSpace(line[i])) i = cells.Next(i);
            return here with { Column = i };
        }

        if (here.Column == 0) return Before(here);
        // The element that ends at a column begins at Previous(column), and its first character is
        // what it is.
        var back = here.Column;
        while (back > 0 && char.IsWhiteSpace(line[cells.Previous(back)])) back = cells.Previous(back);
        if (back > 0 && CodeDocument.IsWordChar(line[cells.Previous(back)]))
            while (back > 0 && CodeDocument.IsWordChar(line[cells.Previous(back)])) back = cells.Previous(back);
        else
            while (back > 0 && !CodeDocument.IsWordChar(line[cells.Previous(back)])
                   && !char.IsWhiteSpace(line[cells.Previous(back)])) back = cells.Previous(back);
        return here with { Column = back };
    }

    // ---- selection ----------------------------------------------------------------------------

    public void SelectAll() => Selection = new CodeRange(CodePosition.Start, _document.End);

    /// <summary>The word under a position — a double click.</summary>
    /// <summary>
    /// The word at <paramref name="at"/> — a double click — widened to whole text elements, so the
    /// accent written as a mark after the word's last letter is in it.
    /// </summary>
    public void SelectWord(CodePosition at) => Selection = WordRange(at);

    /// <summary>The word at <paramref name="at"/>, widened to whole text elements; empty on an empty line.</summary>
    private CodeRange WordRange(CodePosition at)
    {
        var word = _document.WordAt(at);
        if (word.IsEmpty) return word;
        var cells = CellsOf(word.Start.Line);
        return new CodeRange(
            word.Start with { Column = cells.ElementAt(cells.IndexOf(word.Start.Column)).Start },
            word.End with { Column = cells.Next(word.End.Column - 1) });
    }

    /// <summary>The whole line — a triple click.</summary>
    public void SelectLine(int line)
    {
        var last = Math.Clamp(line, 0, _document.LineCount - 1);
        Selection = new CodeRange(new CodePosition(last, 0),
            last + 1 < _document.LineCount
                ? new CodePosition(last + 1, 0)
                : new CodePosition(last, _document.Line(last).Length));
    }

    /// <summary>What a copy puts on the clipboard: the selection, or the whole line when there is
    /// none — copying with nothing selected takes the line, in every editor worth using. With several
    /// carets, every selection's text, a line each, or every caret's line when none selects anything,
    /// as VS Code copies them (#1012); a paste at as many carets gives each its own again.</summary>
    public string CopyText()
    {
        if (_others.Count > 0) return CopyEvery();
        _copied = null;
        if (!_selection.IsEmpty)
        {
            _wholeLineCopy = null;
            return _document.TextIn(_selection);
        }
        var line = _document.Line(Caret.Line) + "\n";
        _wholeLineCopy = line;
        return line;
    }

    /// <summary>What every caret copies, in document order, remembered for a paste at as many carets.</summary>
    private string CopyEvery()
    {
        var carets = CaretsInOrder(out _);
        var lines = true;
        foreach (var caret in carets)
            if (!caret.Selection.IsEmpty) lines = false;
        // A piece for every caret, two carets on one line taking it twice, so a paste at as many carets
        // gives each its own: taken once, the pieces were fewer than the carets, and the lines went in
        // whole, in the middle of every caret's line.
        var pieces = new List<string>();
        foreach (var caret in carets)
            pieces.Add(lines ? _document.Line(caret.Selection.Focus.Line) : _document.TextIn(caret.Selection));
        var text = lines ? string.Join("\n", pieces) + "\n" : string.Join("\n", pieces);
        _copied = pieces;
        _copiedText = text;
        _wholeLineCopy = lines ? text : null;
        return text;
    }

    /// <summary>The pieces the last copy with several carets took, one for each caret, and the text it put on
    /// the clipboard; null after any other copy.</summary>
    private List<string>? _copied;
    private string _copiedText = "";

    /// <summary>Cut is copy, then delete — and with no selection it takes the whole line. With several carets,
    /// every caret cuts its own, as one undo step.</summary>
    public string Cut()
    {
        if (GoTo.IsOpen) return "";
        var text = CopyText();
        AtEveryCaret(() =>
        {
            if (_selection.IsEmpty) SelectLine(Caret.Line);
            return Edit(_selection, string.Empty, false);
        });
        return text;
    }

    /// <summary>
    /// The LINE the last copy or cut took with nothing selected, or null. The clipboard carries text
    /// and nothing else, so this is how a paste recognises its own whole-line copy: a line copied that
    /// way goes back in as a line, above the caret's, never into the middle of one.
    /// </summary>
    private string? _wholeLineCopy;

    /// <summary>
    /// Pastes what <paramref name="clipboard"/> holds once it hands it over: at once on Photon, whose shells
    /// answer at once, and on the web when the browser has, after the key that asked (#1028). A clipboard that
    /// holds no text, or was refused it, pastes nothing.
    /// </summary>
    private async Task PasteFromAsync(ITextClipboard clipboard)
    {
        if (await clipboard.ReadAsync() is not { Length: > 0 } pasted) return;
        Paste(pasted);
        Pasted?.Invoke();
    }

    /// <summary>
    /// Text from the clipboard, placed the way a paste places it: over the selection, or — when it is
    /// the whole line a copy with nothing selected just took — as a line of its own ABOVE the caret's,
    /// with the caret staying where it was in its text. Every editor worth using pastes a copied line
    /// that way; inserting it at the caret splits the line you were on in two.
    /// </summary>
    public bool Paste(string text)
    {
        if (GoTo.IsOpen)
        {
            GoTo.Type(text);
            return true;
        }
        text = Admitted(text);
        if (ReadOnly || text.Length == 0) return false;
        TabMovesFocus = false;
        EndComposition();
        if (_others.Count > 0) return PasteEvery(text);
        var normalized = CodeDocument.FromText(text).Text;
        if (_selection.IsEmpty && _wholeLineCopy is { } line && normalized == line)
        {
            var caret = Caret;
            var lineStart = new CodePosition(caret.Line, 0);
            if (!Apply(new CodeRange(lineStart), normalized)) return false;
            Selection = new CodeRange(new CodePosition(caret.Line + 1, caret.Column));
            return true;
        }
        return Insert(text);
    }

    /// <summary>
    /// A paste at several carets, as VS Code spreads one (#1012): what a copy at as many carets took goes back
    /// a piece to each, and so does a text with a line for each caret, its one last line break aside; any
    /// other text goes whole to every caret. Whole lines a copy took with nothing selected go in as lines of
    /// their own, each above its caret's line.
    /// </summary>
    private bool PasteEvery(string text)
    {
        var carets = CaretsInOrder(out var primary);
        var normalized = CodeDocument.FromText(text).Text;
        List<string>? pieces = null;
        if (_copied is { } copied && normalized == _copiedText && copied.Count == carets.Count) pieces = copied;
        else
        {
            var body = normalized.EndsWith('\n') ? normalized[..^1] : normalized;
            var lines = CodeDocument.FromText(body).Lines;
            if (lines.Count == carets.Count)
            {
                pieces = [];
                foreach (var line in lines) pieces.Add(line);
            }
        }
        if (pieces is not null && _wholeLineCopy is { } whole && normalized == whole)
        {
            // Whole lines go in above each caret's line, the lines of the carets one line holds in one edit:
            // made a caret at a time, the first one's line pushed the next caret on that line along, and it
            // read as a caret whose text was taken.
            var piece = new Dictionary<CodeRange, string>();
            for (var i = 0; i < carets.Count; i++) piece[carets[i].Selection] = pieces[i];
            return AtEveryBlock(SelectedLinesOf, touching: false, block =>
            {
                var first = BlockLines(block).First;
                var text = new StringBuilder();
                foreach (var caret in block) text.Append(piece[caret.Selection]).Append('\n');
                Edit(new CodeRange(new CodePosition(first, 0)), text.ToString(), false);
                return MovedBy(block, block.Count);
            });
        }
        var units = new List<List<CodeCaret>>();
        foreach (var caret in carets) units.Add(new List<CodeCaret> { caret });
        return AtEvery(units, primary, 0, unit =>
        {
            _selection = units[unit][0].Selection;
            _desiredAdvance = -1;
            var text = pieces is null ? normalized : pieces[unit];
            return (Edit(_selection, text, false), new List<CodeCaret> { new CodeCaret(_selection, -1) });
        });
    }

    /// <summary>
    /// An accepted completion at every caret, as VS Code applies one suggestion at each of its cursors
    /// (#1012): before each caret, as many characters as the entry replaces before the primary, and after
    /// it as many as it replaces after, on the caret's own line. A caret that already holds the text only
    /// steps past it.
    /// </summary>
    internal bool ReplaceAroundEveryCaret(int before, int after, string text) =>
        AtEveryCaret(() =>
        {
            var range = AroundCaret(Caret, before, after);
            if (_document.TextIn(range) != text) return Edit(range, text, false);
            Select(new CodeRange(range.End), keepCell: false);
            return true;
        });

    /// <summary>Whether there are carets besides the primary: what a completion asks before it accepts at
    /// them all.</summary>
    internal bool HasOtherCarets => _others.Count > 0;

    // ---- snippets (#1013) -------------------------------------------------------------------------

    /// <summary>
    /// Inserts <paramref name="snippet"/> in place of every selection, a copy at each caret, as one undo step,
    /// and starts its session at its first stop (<see cref="Snippet"/>): what an app's own command calls, a
    /// toolbar's "insert a loop". A snippet whose only stop is <c>$0</c>, or with none, leaves a caret at
    /// <c>$0</c>, or at its end, and starts none. False when the editor reads only.
    /// </summary>
    public bool InsertSnippet(CodeSnippet snippet) => InsertCopies(snippet, selection => selection);

    /// <summary>A snippet accepted from the completion at every caret, as an entry of text is
    /// (<see cref="ReplaceAroundEveryCaret"/>): before each caret as many characters as the entry replaces
    /// before the primary, and after it as many as it replaces after, on the caret's own line.</summary>
    internal bool InsertSnippetAround(CodeSnippet snippet, int before, int after) =>
        InsertCopies(snippet, selection => AroundCaret(selection.Focus, before, after));

    /// <summary>The range around <paramref name="caret"/> an accepted entry replaces: <paramref name="before"/>
    /// characters before it and <paramref name="after"/> after it, on its own line.</summary>
    private CodeRange AroundCaret(CodePosition caret, int before, int after)
    {
        var line = _document.Line(caret.Line);
        return new CodeRange(caret with { Column = Math.Max(0, caret.Column - before) },
            caret with { Column = Math.Min(line.Length, caret.Column + after) });
    }

    /// <summary>
    /// The insertion itself: at every caret, the copy of <paramref name="snippet"/> that caret's variables and
    /// line make, over the range <paramref name="at"/> answers for the caret's selection, its caret left at the
    /// copy's start, which the placement of #1012 carries through the copies inserted before it in the document.
    /// Each stop is then the copy's start and where the stop lies in the copy, which no other copy's edit reaches
    /// into. The carets go to the first stop inside the step, so redo selects it again, and the session starts
    /// once the step is heard, so it does not carry its stops through the edits that made them.
    /// </summary>
    private bool InsertCopies(CodeSnippet snippet, Func<CodeRange, CodeRange> at)
    {
        if (ReadOnly) return false;
        // Every copy is made against the document as it stands before any goes in, as VS Code resolves a
        // snippet's variables: made between the edits, a caret's $TM_CURRENT_LINE read a line a copy at a caret
        // after it was already in (Copilot on #1079). A caret's selection is the one it had then, since the
        // copies go in from the last caret to the first.
        var ranges = new Dictionary<CodeRange, CodeRange>();
        var planned = new Dictionary<CodeRange, CodeSnippetExpansion>();
        foreach (var caret in CaretsInOrder(out _))
        {
            var selection = caret.Selection;
            var range = at(selection);
            ranges[selection] = range;
            var copy = CodeSnippetExpansion.Of(snippet, name => SnippetVariable(name, selection),
                _document.IndentOf(_document.Clamp(range.Start).Line),
                IndentStep(Highlighter.LanguageAt(_document, range.Start).Rules));
            // An editor of one line takes no copy that breaks one, and then nothing changes, the session
            // before it included: refused copy by copy, the stops were placed on text never written (Copilot
            // on #1079).
            if (SingleLine && (copy.Text.Contains('\n') || copy.Text.Contains('\r'))) return false;
            planned[selection] = copy;
        }
        Snippet.End();
        var copies = new List<CodeSnippetExpansion>();
        var stops = new List<CodeSnippetStop>();
        var made = AsOneStep(() =>
        {
            AtEveryCaret(() =>
            {
                if (!ranges.TryGetValue(_selection, out var range) || !planned.TryGetValue(_selection, out var copy))
                    return false;
                var start = _document.Clamp(range.Start);
                copies.Add(copy);
                var edited = Edit(range, copy.Text, false);
                Select(new CodeRange(start), keepCell: false, moved: true);
                return edited;
            });
            // The copies were made from the last caret to the first; the carets stand at their starts.
            copies.Reverse();
            var carets = CaretsInOrder(out var primary);
            if (carets.Count != copies.Count) return false;
            stops.AddRange(StopsOf(copies, carets, primary));
            PlaceSelections(stops[0].Ranges);
            return true;
        });
        if (stops.Count > 0 && !stops[0].Final) Snippet.Start(stops);
        return made;
    }

    /// <summary>
    /// The stops of the copies of a snippet that start where <paramref name="carets"/> stand, in the order Tab
    /// walks them: their numbers ascending, then <c>$0</c>, or the end of every copy when the snippet has none.
    /// Each stop's places are every place it is written in every copy, its first place in the primary caret's
    /// copy first.
    /// </summary>
    private static List<CodeSnippetStop> StopsOf(List<CodeSnippetExpansion> copies, List<CodeCaret> carets, int primary)
    {
        var byIndex = new Dictionary<int, CodeSnippetStop>();
        for (var k = 0; k < copies.Count; k++)
        {
            var start = carets[k].Selection.Start;
            foreach (var place in copies[k].Places)
            {
                if (!byIndex.TryGetValue(place.Stop, out var stop))
                {
                    stop = new CodeSnippetStop(place.Stop, place.Stop == 0);
                    byIndex[place.Stop] = stop;
                }
                if (stop.Choices is null && place.Choices is not null) stop.Choices = place.Choices;
                var range = new CodeRange(CodeSnippetPlace.At(start, place.Start), CodeSnippetPlace.At(start, place.End));
                stop.Add(range, place.Enclosing, k == primary && !stop.HasPrimary);
            }
        }
        var order = new List<int>(byIndex.Keys);
        order.Remove(0);
        order.Sort();
        var stops = new List<CodeSnippetStop>();
        foreach (var index in order) stops.Add(byIndex[index]);
        if (byIndex.TryGetValue(0, out var final)) stops.Add(final);
        else
        {
            var end = new CodeSnippetStop(0, final: true);
            for (var k = 0; k < copies.Count; k++)
                end.Add(new CodeRange(CodeSnippetPlace.At(carets[k].Selection.Start, copies[k].End)), [], k == primary);
            stops.Add(end);
        }
        return stops;
    }

    /// <summary>The selections <paramref name="ranges"/> make, the first the primary, placed inside a step:
    /// heard with its edits once it is made.</summary>
    private void PlaceSelections(IReadOnlyList<CodeRange> ranges)
    {
        _others.Clear();
        for (var i = 1; i < ranges.Count; i++) _others.Add(new CodeCaret(OnElementEdges(ranges[i]), -1));
        Select(ranges[0], keepCell: false, moved: true);
        Merge();
    }

    /// <summary>What a snippet's variable <paramref name="name"/> is for the copy at a caret selecting
    /// <paramref name="selection"/>, or null for a name the editor does not know, as VS Code reads them: the
    /// selection's text, the line the caret is on, and the word at the selection's start, whatever range the copy
    /// replaces (an entry accepted replaces the word typed, which nobody selected).</summary>
    private string? SnippetVariable(string name, CodeRange selection) => name switch
    {
        "TM_SELECTED_TEXT" => _document.TextIn(selection),
        "TM_CURRENT_LINE" => _document.Line(selection.Focus.Line),
        "TM_CURRENT_WORD" => _document.TextIn(WordRange(selection.Start)),
        "TM_LINE_INDEX" => selection.Focus.Line.ToString(),
        "TM_LINE_NUMBER" => (selection.Focus.Line + 1).ToString(),
        _ => null,
    };

    /// <summary>Writes <paramref name="text"/> over every one of <paramref name="ranges"/>, as one undo step,
    /// a caret after each: a snippet's choice taken.</summary>
    internal bool ReplaceEvery(IReadOnlyList<CodeRange> ranges, string text)
    {
        if (ReadOnly || ranges.Count == 0) return false;
        return AsOneStep(() =>
        {
            PlaceSelections(ranges);
            return AtEveryCaret(() => Edit(_selection, text, false));
        });
    }

    // ---- carets (#1012) -------------------------------------------------------------------------

    /// <summary>
    /// ⌥⌘↑ and ⌥⌘↓: adds a caret on the line above every caret (<see cref="CodeDirection.Backward"/>) or below
    /// it, at the cell it aims at, as VS Code adds one for each of its cursors; a caret that would stand where
    /// one is, is made one with it. The caret added furthest that way is the primary, the one brought into
    /// view and the one the next press goes on from, as Rider's primary caret is the one placed last. False
    /// when none could be added: every caret on the first line going up, or on the last going down.
    /// </summary>
    public bool AddCursor(CodeDirection direction)
    {
        var carets = CaretsInOrder(out _);
        var up = direction == CodeDirection.Backward;
        var added = new List<CodeCaret>();
        foreach (var caret in carets)
        {
            var from = caret.Selection.Focus;
            var line = VisibleLineFrom(from.Line, up ? -1 : 1);
            if (line == from.Line) continue;
            var advance = caret.Advance >= 0 ? caret.Advance : AdvanceOf(from.Line, from.Column);
            added.Add(new CodeCaret(new CodeRange(new CodePosition(line, ColumnAtAdvance(line, advance))), advance));
        }
        if (added.Count == 0) return false;
        var primary = up ? added[0] : added[^1];
        _others.Clear();
        foreach (var caret in carets) _others.Add(caret);
        foreach (var caret in added)
            if (caret != primary) _others.Add(caret);
        Placed(primary);
        return true;
    }

    /// <summary>The text ⌘D found by expanding an empty caret to its word, and so searches whole and by its
    /// case; null once the primary's selection is anything else.</summary>
    private string? _occurrence;

    /// <summary>
    /// ⌘D: with the primary empty, selects the word at every empty caret; then each press adds the next
    /// occurrence of the primary's text after the primary, wrapping at the document's end, as the new primary.
    /// A word found from a caret is searched whole and by its case, as VS Code searches it, and a selection
    /// made otherwise by its text, its case kept. Claimed while there is a word or a selection to search,
    /// though every occurrence is already selected, so the key never reaches a browser's bookmarks.
    /// </summary>
    public bool AddNextOccurrence()
    {
        if (_selection.IsEmpty)
        {
            var carets = CaretsInOrder(out var at);
            var words = new List<CodeCaret>();
            foreach (var caret in carets)
                words.Add(caret.Selection.IsEmpty ? new CodeCaret(WordRange(caret.Selection.Focus), -1) : caret);
            var primary = words[at];
            if (primary.Selection.IsEmpty) return false;
            _others.Clear();
            for (var i = 0; i < words.Count; i++)
                if (i != at) _others.Add(words[i]);
            Placed(primary);
            _occurrence = _document.TextIn(primary.Selection);
            return true;
        }
        var needle = _document.TextIn(_selection);
        var whole = _occurrence == needle;
        var matches = FindAll(new CodeSearch(needle, MatchCase: true, WholeWord: whole));
        var taken = new HashSet<CodeRange>();
        foreach (var selection in Selections) taken.Add(new CodeRange(selection.Start, selection.End));
        CodeRange? next = null;
        foreach (var match in matches)
        {
            if (match.Start < _selection.End || taken.Contains(match)) continue;
            next = match;
            break;
        }
        if (next is null)
        {
            foreach (var match in matches)
            {
                if (taken.Contains(match)) continue;
                next = match;
                break;
            }
        }
        if (next is not { } found) return true;
        _others.Add(new CodeCaret(_selection, _desiredAdvance));
        Placed(new CodeCaret(found, -1));
        _occurrence = whole ? needle : null;
        return true;
    }

    /// <summary>
    /// ⇧⌘L: selects every occurrence of the primary's text, or of the word at the primary caret, searched as
    /// ⌘D searches it, the one the primary stood in the primary. False with no word at the caret.
    /// </summary>
    public bool SelectAllOccurrences()
    {
        var target = _selection.IsEmpty ? WordRange(Caret) : new CodeRange(_selection.Start, _selection.End);
        if (target.IsEmpty) return false;
        var needle = _document.TextIn(target);
        var whole = _selection.IsEmpty || _occurrence == needle;
        var matches = FindAll(new CodeSearch(needle, MatchCase: true, WholeWord: whole));
        if (matches.Count == 0) return false;
        var primary = 0;
        for (var i = 0; i < matches.Count; i++)
        {
            if (matches[i] != target) continue;
            primary = i;
            break;
        }
        SelectEach(matches, primary);
        _occurrence = whole ? needle : null;
        return true;
    }

    /// <summary>Selects every one of <paramref name="ranges"/>, the one at <paramref name="primary"/> the primary: every
    /// occurrence of a word, every match of a search.</summary>
    internal void SelectEach(IReadOnlyList<CodeRange> ranges, int primary)
    {
        _others.Clear();
        for (var i = 0; i < ranges.Count; i++)
            if (i != primary) _others.Add(new CodeCaret(ranges[i], -1));
        Placed(new CodeCaret(ranges[primary], -1));
    }

    /// <summary>Escape with several carets: every caret but the primary taken away. False with one caret, so
    /// Escape goes on to what it means next.</summary>
    public bool RemoveSecondaryCursors()
    {
        if (_others.Count == 0) return false;
        _others.Clear();
        History.Break();
        _revealVersion++;
        SelectionChanged?.Invoke(_selection);
        return true;
    }

    /// <summary>
    /// Makes <paramref name="primary"/> the primary caret, the other carets as <see cref="_others"/> holds them,
    /// made one where they meet: a caret added, by key, by pointer or by occurrence. It is brought into view,
    /// it ends the typing run, and the selection is heard to change.
    /// </summary>
    private void Placed(CodeCaret primary)
    {
        _selection = OnElementEdges(primary.Selection);
        _desiredAdvance = primary.Advance;
        Merge();
        History.Break();
        _revealVersion++;
        SelectionChanged?.Invoke(_selection);
    }

    /// <summary>⌥ and a press: a caret where it lands, the new primary, or, while there are others, the caret it
    /// lands on taken away.</summary>
    private void ToggleCaret(CodePosition at)
    {
        var carets = CaretsInOrder(out var primary);
        if (carets.Count > 1)
        {
            for (var i = 0; i < carets.Count; i++)
            {
                var selection = carets[i].Selection;
                if (at < selection.Start || selection.End < at) continue;
                carets.RemoveAt(i);
                // The primary taken away: the caret before it in the document is the primary now, or the first.
                var next = i == primary ? (i > 0 ? i - 1 : 0) : (primary > i ? primary - 1 : primary);
                _others.Clear();
                for (var k = 0; k < carets.Count; k++)
                    if (k != next) _others.Add(carets[k]);
                Placed(carets[next]);
                return;
            }
        }
        _others.Add(new CodeCaret(_selection, _desiredAdvance));
        Placed(new CodeCaret(new CodeRange(at), -1));
    }

    /// <summary>Where a column selection began: the line and the cell of the primary's anchor when ⇧⌥ was
    /// pressed; null while none is being made.</summary>
    private CodeCaret? _column;

    /// <summary>
    /// ⇧⌥ and a press or a drag: one selection on every line from the column's start to the line pressed, each
    /// from the start's advance to the advance pressed, as VS Code's column selection makes them; a line that
    /// ends before the box's left edge has none, unless every line does, and then each has a caret at its end.
    /// The one on the line pressed is the primary. On a monospaced grid the advance pressed is the nearest
    /// cell's edge; on a grid that measures each line places it on its own text.
    /// </summary>
    private void SelectColumn(int line, float advance)
    {
        if (_column is not { } start) return;
        var anchorLine = start.Selection.Anchor.Line;
        var anchor = start.Advance;
        var focus = Grid.Measure is null ? MathF.Round(advance) : advance;
        var first = Math.Min(anchorLine, line);
        var last = Math.Max(anchorLine, line);
        var left = MathF.Min(anchor, focus);
        var reached = false;
        for (var at = first; at <= last; at++)
            if ((Grid.Rows is not { } rows || rows.IsVisible(at)) && WidthOf(at) >= left) reached = true;
        var column = new List<CodeCaret>();
        var primary = -1;
        for (var at = first; at <= last; at++)
        {
            if (Grid.Rows is { } rows && !rows.IsVisible(at)) continue;
            if (reached && WidthOf(at) < left) continue;
            if (at == line) primary = column.Count;
            column.Add(new CodeCaret(new CodeRange(new CodePosition(at, ColumnAtAdvance(at, anchor)),
                new CodePosition(at, ColumnAtAdvance(at, focus))), focus));
        }
        // Every line of the box folded away: nothing to select.
        if (column.Count == 0) return;
        // The line pressed may be one too short to have a selection: the one nearest it is the primary then.
        if (primary < 0) primary = line >= anchorLine ? column.Count - 1 : 0;
        _others.Clear();
        for (var i = 0; i < column.Count; i++)
            if (i != primary) _others.Add(column[i]);
        Placed(column[primary]);
    }

    // ---- lines --------------------------------------------------------------------------------

    /// <summary>
    /// The lines a line operation takes, Tab and ⌘/ among them: the selection's, or the caret's. A
    /// selection that ends at column 0 does not include that line — the same rule every editor uses, and
    /// the reason shift+down then Tab does not indent one line too many.
    /// </summary>
    private (int First, int Last) SelectedLines() => SelectedLinesOf(_selection);

    /// <summary>The lines a line operation takes for <paramref name="range"/> (see <see cref="SelectedLines"/>).</summary>
    private static (int First, int Last) SelectedLinesOf(CodeRange range)
    {
        var first = range.Start.Line;
        var last = range.End.Line;
        if (last > first && range.End.Column == 0) last--;
        return (first, last);
    }

    /// <summary>Lines <paramref name="first"/> to <paramref name="last"/>, from the first's start to the last's
    /// end.</summary>
    private CodeRange WholeLines(int first, int last) =>
        new(new CodePosition(first, 0), new CodePosition(last, _document.Line(last).Length));

    /// <summary>The text of lines <paramref name="first"/> to <paramref name="last"/>, a line each.</summary>
    private List<string> LinesOf(int first, int last)
    {
        var lines = new List<string>();
        for (var line = first; line <= last; line++) lines.Add(_document.Line(line));
        return lines;
    }

    /// <summary>The selection moved <paramref name="lines"/> lines down, or up when negative, each end at its
    /// column.</summary>
    private CodeRange SelectionMovedBy(int lines) =>
        new(_selection.Anchor with { Line = _selection.Anchor.Line + lines },
            _selection.Focus with { Line = _selection.Focus.Line + lines });

    /// <summary>
    /// ⌥↑ and ⌥↓: moves the lines every caret takes one line up (<see cref="CodeDirection.Backward"/>) or
    /// down, past the line beside them, and the carets with them, as one undo step. The carets whose lines
    /// share or follow each other move as one block. False when no block can move: up from the first line,
    /// or down from the last.
    /// </summary>
    public bool MoveLines(CodeDirection direction)
    {
        if (ReadOnly) return false;
        EndComposition();
        var up = direction == CodeDirection.Backward;
        return AtEveryBlock(SelectedLinesOf, touching: true, carets => MoveBlock(carets, up));
    }

    /// <summary>One block of lines moved past the line beside it, and its carets with it; null when it cannot
    /// move.</summary>
    private List<CodeCaret>? MoveBlock(List<CodeCaret> carets, bool up)
    {
        var (first, last) = BlockLines(carets);
        // Down, while the selection reaches the last line, its end at the start of that line included, the
        // move is refused, as VS Code's MoveLinesCommand refuses it: that end would have no line to stand at
        // once the block passed it, and at the start of an empty last line it would leave that line out of
        // the next move.
        // The line passed is the one written again, on the block's other side, and deleted where it was, as
        // one step: the block's lines are never rewritten, so a problem on them travels with them, where one
        // replacement over both took it to the replacement's ends (#1031). The later edit first, so the
        // earlier one is made on text it did not move. Neither writes where the block's lines start or end,
        // so a problem of no width there, a missing semicolon at a line's end, stays on them too: the passed
        // line goes in at the start of the line after the block and comes out from the start of its own,
        // with its line break, where written after the block's last line it took that problem along. Only at
        // the document's end, with no line after the block, is it written there.
        if (up ? first == 0 : carets[^1].Selection.End.Line == _document.LineCount - 1) return null;
        if (up)
        {
            var passed = _document.Line(first - 1);
            var atEnd = last + 1 == _document.LineCount;
            var at = atEnd ? new CodePosition(last, _document.Line(last).Length) : new CodePosition(last + 1, 0);
            var written = atEnd ? "\n" + passed : passed + "\n";
            Edit(new CodeRange(at), written, false);
            Edit(new CodeRange(new CodePosition(first - 1, 0), new CodePosition(first, 0)), string.Empty, false);
        }
        else
        {
            var below = _document.Line(last + 1);
            var taken = last + 2 == _document.LineCount
                ? new CodeRange(new CodePosition(last, _document.Line(last).Length), new CodePosition(last + 1, below.Length))
                : new CodeRange(new CodePosition(last + 1, 0), new CodePosition(last + 2, 0));
            Edit(taken, string.Empty, false);
            Edit(new CodeRange(new CodePosition(first, 0)), below + "\n", false);
        }
        return MovedBy(carets, up ? -1 : 1);
    }

    /// <summary><paramref name="carets"/> moved <paramref name="lines"/> lines down, or up when negative, each
    /// end at its column.</summary>
    private static List<CodeCaret> MovedBy(List<CodeCaret> carets, int lines)
    {
        var moved = new List<CodeCaret>();
        foreach (var caret in carets)
        {
            var selection = caret.Selection;
            moved.Add(caret with
            {
                Selection = new CodeRange(selection.Anchor with { Line = selection.Anchor.Line + lines },
                    selection.Focus with { Line = selection.Focus.Line + lines }),
            });
        }
        return moved;
    }

    /// <summary>
    /// ⇧⌥↑ and ⇧⌥↓: copies the lines every caret takes above (<see cref="CodeDirection.Backward"/>) or below
    /// themselves, as one undo step, the carets on the upper copy going up and on the lower one going down.
    /// </summary>
    public bool CopyLines(CodeDirection direction)
    {
        if (ReadOnly) return false;
        EndComposition();
        var up = direction == CodeDirection.Backward;
        return AtEveryBlock(SelectedLinesOf, touching: false, carets =>
        {
            var (first, last) = BlockLines(carets);
            var block = string.Join("\n", LinesOf(first, last));
            if (up)
            {
                Edit(new CodeRange(new CodePosition(first, 0)), block + "\n", false);
                return carets;
            }
            Edit(new CodeRange(new CodePosition(last, _document.Line(last).Length)), "\n" + block, false);
            return MovedBy(carets, last - first + 1);
        });
    }

    /// <summary>
    /// ⇧⌘K: deletes the lines every caret takes, a line break with them, as one undo step. A block's caret goes
    /// to the line that takes their place, at the column its first caret had, or to the line before when the
    /// last lines go. False when there is nothing to delete, a document of one empty line.
    /// </summary>
    public bool DeleteLines()
    {
        if (ReadOnly) return false;
        EndComposition();
        return AtEveryBlock(SelectedLinesOf, touching: false, carets =>
        {
            var (first, last) = BlockLines(carets);
            var column = carets[0].Selection.Focus.Column;
            CodeRange left;
            if (last < _document.LineCount - 1)
            {
                var next = _document.Line(last + 1);
                if (!Edit(new CodeRange(new CodePosition(first, 0), new CodePosition(last + 1, 0)), string.Empty, false))
                    return null;
                left = new CodeRange(new CodePosition(first, Math.Min(column, next.Length)));
            }
            else if (first > 0)
            {
                var before = _document.Line(first - 1);
                if (!Edit(new CodeRange(new CodePosition(first - 1, before.Length), new CodePosition(last, _document.Line(last).Length)),
                        string.Empty, false))
                    return null;
                left = new CodeRange(new CodePosition(first - 1, Math.Min(column, before.Length)));
            }
            else
            {
                if (!Edit(WholeLines(first, last), string.Empty, false)) return null;
                left = new CodeRange(CodePosition.Start);
            }
            return new List<CodeCaret> { new CodeCaret(left, -1) };
        });
    }

    /// <summary>
    /// ⌃J: joins the lines each caret's selection touches into one, or the caret's line with the next when
    /// nothing spanning lines is selected, as one undo step and as VS Code's <c>JoinLinesAction</c> joins them:
    /// each next line's leading spaces and tabs go, one space joins the text unless the text before is empty
    /// or ends with a space or a tab, which collapse to one space, and a next line of spaces and tabs alone
    /// adds nothing. Spaces and tabs alone, as VS Code's: a no-break space is text, in a string literal as
    /// anywhere. With nothing selected the caret stands where the lines met. Carets whose joins would share a
    /// line join as one selection from the first to the last, as VS Code merges them. False on the last line
    /// with nothing to join it to.
    /// </summary>
    public bool JoinLines()
    {
        if (ReadOnly) return false;
        EndComposition();
        return AtEveryBlock(JoinedLinesOf, touching: false, carets =>
        {
            _selection = carets.Count == 1
                ? carets[0].Selection
                : new CodeRange(carets[0].Selection.Start, carets[^1].Selection.End);
            return JoinSelected() ? new List<CodeCaret> { new CodeCaret(_selection, -1) } : null;
        });
    }

    /// <summary>The lines a join of <paramref name="range"/> touches: its own, and the next one when it holds
    /// one line.</summary>
    private static (int First, int Last) JoinedLinesOf(CodeRange range) =>
        (range.Start.Line, range.End.Line > range.Start.Line ? range.End.Line : range.Start.Line + 1);

    /// <summary>⌃J for the primary selection alone.</summary>
    private bool JoinSelected()
    {
        var (first, last) = JoinedLines();
        if (last == first)
        {
            if (first == _document.LineCount - 1) return false;
            last = first + 1;
        }
        // The joined line is written once, from its parts: appended to the text so far, each line copied all
        // the lines before it, 32 GB of copies for 12,000 lines of 80 characters. The white space a join
        // collapses is always the last part's end, since every part after the first line starts with text,
        // so only that part is cut.
        var parts = new List<string> { _document.Line(first) };
        var length = parts[0].Length;
        // How far before the joined text's end the last join happened, VS Code's columnDeltaOffset.
        var met = 0;
        // Where the selection's end stands in the joined text, once its line is joined; none while its
        // line adds nothing.
        var end = -1;
        // Where the first line's trailing spaces and tabs began, when the first join collapsed them to one
        // space; none while they stand. Only the first join can: every later one collapses what an earlier
        // one appended.
        var cut = -1;
        var appended = false;
        for (var line = first + 1; line <= last; line++)
        {
            var text = _document.Line(line);
            var rest = text.TrimStart(' ', '\t');
            if (rest.Length == 0)
            {
                met = 0;
                continue;
            }
            var space = length > 0;
            var tail = parts[parts.Count - 1];
            if (space && tail[^1] is ' ' or '\t')
            {
                space = false;
                var kept = tail.TrimEnd(' ', '\t');
                parts[parts.Count - 1] = kept;
                length -= tail.Length - kept.Length;
                parts.Add(" ");
                length++;
                if (!appended) cut = length - 1;
            }
            if (space)
            {
                parts.Add(" ");
                length++;
            }
            parts.Add(rest);
            length += rest.Length;
            appended = true;
            met = rest.Length + (space ? 1 : 0);
            if (line == _selection.End.Line)
                end = length - rest.Length + Math.Max(0, _selection.End.Column - (text.Length - rest.Length));
        }
        var joined = string.Concat(parts);
        CodeRange after;
        if (_selection.IsEmpty)
        {
            after = new CodeRange(new CodePosition(first, joined.Length - met));
        }
        else if (_selection.Start.Line == _selection.End.Line)
        {
            // An end in the white space the join collapsed stands after the one space left: the white space
            // it held is gone, and the text after it was never selected.
            after = new CodeRange(new CodePosition(first, Collapsed(_selection.Anchor.Column, cut)),
                new CodePosition(first, Collapsed(_selection.Focus.Column, cut)));
        }
        else
        {
            // The end keeps its place in its text, as VS Code's join keeps it, so the text after it stays
            // unselected: one in the indentation that went stands where the text begins, and one on a blank
            // line that added nothing at the joined text's end. The start, on the first line, goes through
            // that line's collapsed white space as a selection on it does. The direction is the selection's.
            var from = new CodePosition(first, Collapsed(_selection.Start.Column, cut));
            var to = new CodePosition(first, end < 0 ? joined.Length : end);
            after = _selection.Anchor == _selection.Start ? new CodeRange(from, to) : new CodeRange(to, from);
        }
        return Edit(WholeLines(first, last), joined, false, after);
    }

    /// <summary>A column of a join's first line once its trailing white space, from <paramref name="cut"/>,
    /// collapsed to one space: one in that white space stands after the space; none other moves.</summary>
    private static int Collapsed(int column, int cut) => cut >= 0 && column > cut ? Math.Min(column, cut + 1) : column;

    /// <summary>
    /// Sorts the lines every caret takes, ordinally and case aside with ties broken ordinally, as one undo
    /// step, the carets kept: the same order on both targets, where a culture's collation is not (VS Code
    /// sorts by the locale's). Each block of lines is sorted on its own. False when no block has two lines out
    /// of order.
    /// </summary>
    public bool SortLines(bool descending)
    {
        if (ReadOnly) return false;
        EndComposition();
        return AtEveryBlock(SelectedLinesOf, touching: false, carets =>
        {
            var (first, last) = BlockLines(carets);
            if (LinesInOrder(first, last, descending)) return null;
            var sorted = LinesOf(first, last);
            sorted.Sort((a, b) => descending ? CompareLines(b, a) : CompareLines(a, b));
            return Edit(WholeLines(first, last), string.Join("\n", sorted), false) ? carets : null;
        });
    }

    /// <summary>
    /// Whether lines <paramref name="first"/> to <paramref name="last"/> are already in order, one line or
    /// none included: each beside the next in the order a sort gives, which is one pass where a sort is
    /// several. The order is total, a tie being the same line twice, so lines in order are the lines a sort
    /// would write.
    /// </summary>
    private bool LinesInOrder(int first, int last, bool descending)
    {
        for (var line = first; line < last; line++)
        {
            var order = CompareLines(_document.Line(line), _document.Line(line + 1));
            if (descending ? order < 0 : order > 0) return false;
        }
        return true;
    }

    private static int CompareLines(string a, string b)
    {
        var aside = string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
        return aside != 0 ? aside : string.CompareOrdinal(a, b);
    }

    /// <summary>
    /// ⌘↩ and ⇧⌘↩: opens a line below every caret's line, or above it (<see cref="CodeDirection.Backward"/>),
    /// wherever the caret stands on its line, as one undo step. The new line is indented as the caret's, and
    /// below a line that opens a block one step more, as Enter indents; the caret goes to its indent.
    /// </summary>
    public bool InsertLine(CodeDirection direction)
    {
        if (ReadOnly) return false;
        EndComposition();
        return AtEveryCaret(() => InsertLineAtCaret(direction));
    }

    /// <summary><see cref="InsertLine"/> at the primary caret alone.</summary>
    private bool InsertLineAtCaret(CodeDirection direction)
    {
        var line = Caret.Line;
        var indent = _document.IndentOf(line);
        if (direction == CodeDirection.Backward)
            return Edit(new CodeRange(new CodePosition(line, 0)), indent + "\n", false,
                new CodeRange(new CodePosition(line, indent.Length)));
        var text = _document.Line(line);
        var language = Highlighter.LanguageOf(_document, line);
        var opened = indent + (language.OpensBlock(text, Highlighter.StateOf(_document, line, language)) ? IndentStep(language.Rules) : string.Empty);
        return Edit(new CodeRange(new CodePosition(line, text.Length)), "\n" + opened, false,
            new CodeRange(new CodePosition(line + 1, opened.Length)));
    }

    // ---- history ------------------------------------------------------------------------------

    public bool Undo()
    {
        if (ReadOnly) return false;
        EndComposition();
        if (History.Undo(_document, out var selections, out var made) is null) return false;
        // A snippet ends with an undo, as VS Code's does: its stops were placed on text the undo may take
        // away, and taken away they collapse where a restored caret still counted as inside one (#1013).
        Snippet.End();
        Replay(made, selections);
        return true;
    }

    public bool Redo()
    {
        if (ReadOnly) return false;
        EndComposition();
        if (History.Redo(_document, out var selections, out var made) is null) return false;
        Snippet.End();
        Replay(made, selections);
        return true;
    }

    /// <summary>
    /// Makes the replacements an undo or a redo made, one after another as the history made them, each
    /// bringing the colours, the widths and the problems up to date (<see cref="Took"/>), where the colours
    /// and the widths were thrown away and measured again over the whole file. Once all are made and the selection the step restores is in
    /// place, they are raised as a step's edits are, one change, so a listener that carries a range through
    /// an edit (a problem's squiggle, a language server) hears every replacement, where it could only start
    /// over after every undo, and one that edits as it hears them edits the text the step left.
    /// </summary>
    private void Replay(IReadOnlyList<CodeEdit> made, IReadOnlyList<CodeRange> selections)
    {
        var before = _selection;
        foreach (var edit in made)
        {
            _document = _document.Replace(edit.Range, edit.InsertedText, out _);
            Took(edit);
        }
        // Every caret the step found, or left, the primary first.
        _selection = OnElementEdges(selections[0]);
        _others.Clear();
        for (var i = 1; i < selections.Count; i++) _others.Add(new CodeCaret(OnElementEdges(selections[i]), -1));
        Merge();
        _revealVersion++;
        _desiredAdvance = -1;
        Raise(new CodeChange(Heard(made, before)));
    }

    /// <summary>
    /// What every replacement brings up to date the moment the document takes it, an edit, a composition's
    /// step, an undo and a redo alike: the colours and the widths of the lines it touched, and the problems,
    /// which so describe the text as it stands at every moment, as the colours do (#1058). Carried only when
    /// the change was heard, a problem a listener reported while one was being heard, against the text every
    /// change so far had made, went through the changes still waiting to be heard a second time.
    /// </summary>
    private void Took(CodeEdit edit)
    {
        var line = edit.Range.Start.Line;
        var linesInserted = edit.InsertedRange.End.Line - line;
        var linesRemoved = edit.Range.End.Line - line;
        Highlighter.LineChanged(_document, line, linesInserted, linesRemoved);
        SemanticTokens.Carry(edit);
        InlayHints.Carry(edit);
        PinnedScopes.Carry(edit);
        WidthsChanged(line, linesInserted, linesRemoved);
        Diagnostics.Carry(edit);
    }

    // ---- finding ------------------------------------------------------------------------------

    /// <summary>
    /// Every match of <paramref name="search"/> in the document, in document order, none over another: plain text or
    /// a regular expression, by its case and by whole words as it says (#1120). A search with an error
    /// (<see cref="CodeSearch.Error"/>) matches nothing.
    /// </summary>
    public IReadOnlyList<CodeRange> FindAll(CodeSearch search) => new CodeSearchPattern(search).In(_document);

    /// <summary>The match AFTER the selection, wrapping to the top, or before it when <paramref name="backward"/>.
    /// <see cref="CodeFind.Next"/> walks the matches it holds, without a search a step.</summary>
    public CodeRange? FindNext(CodeSearch search, bool backward = false) => NextOf(FindAll(search), backward);

    /// <summary>
    /// The one of <paramref name="matches"/> after the selection, wrapping to the first, or before
    /// it, wrapping to the last, when <paramref name="backward"/>. The matches are in document order
    /// and never overlap, as <see cref="FindAll"/> answers them, so they are searched by halving: a
    /// find bar steps through the list it already holds, where each Enter searched the whole file
    /// again. A caret on a match of no width (<c>^</c>) is on that match, and the step leaves it.
    /// </summary>
    public CodeRange? NextOf(IReadOnlyList<CodeRange> matches, bool backward = false)
    {
        if (matches.Count == 0) return null;
        var low = 0;
        var high = matches.Count;
        if (backward)
        {
            // The first match that ends past the selection's start; the one before it is the answer.
            while (low < high)
            {
                var middle = (low + high) / 2;
                if (matches[middle].End <= _selection.Start) low = middle + 1;
                else high = middle;
            }
            if (low > 0 && IsAt(matches[low - 1])) low--;
            return low > 0 ? matches[low - 1] : matches[matches.Count - 1];
        }
        // The first match that starts at or after the selection's end.
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (matches[middle].Start < _selection.End) low = middle + 1;
            else high = middle;
        }
        if (low < matches.Count && IsAt(matches[low])) low++;
        return low < matches.Count ? matches[low] : matches[0];
    }

    /// <summary>Whether the selection is a caret standing on <paramref name="match"/>, a match of no width.</summary>
    private bool IsAt(CodeRange match) => match.IsEmpty && _selection.IsEmpty && match.Start == _selection.Start;

    /// <summary>How many matches are replaced one edit each. Past it they are one edit over the stretch they span:
    /// an edit copies the document's list of lines, and 50,000 of them over 50,000 lines took 19 seconds.</summary>
    private const int EditPerMatch = 1000;

    /// <summary>
    /// Writes every one of <paramref name="rewrites"/>, which are in document order and never overlap, as one undo
    /// step, the primary caret where its text went and the others gone (#1120). Up to a thousand are an edit each,
    /// which carries a mark between two of them exactly; more are one edit over the stretch they span, which writes
    /// the same text and leaves the marks inside it to the next answer, as VS Code's large replacement does. With
    /// <paramref name="everyCaret"/> the other carets go where their text went too, and what is folded stays folded, as
    /// after a formatting (#1122).
    /// </summary>
    internal bool Rewrite(IReadOnlyList<CodeTextEdit> rewrites, bool everyCaret = false)
    {
        if (ReadOnly || rewrites.Count == 0) return false;
        var shifts = new CodeShifts(rewrites);
        var kept = Carried(_selection, shifts);
        var others = new List<CodeRange>();
        if (everyCaret)
            foreach (var other in _others) others.Add(Carried(other.Selection, shifts));
        bool Written() => AsOneStep(() =>
        {
            var any = false;
            if (rewrites.Count > EditPerMatch) any = Edit(Stretch(rewrites), Rewritten(rewrites), false);
            else
                for (var i = rewrites.Count - 1; i >= 0; i--)
                    if (Edit(rewrites[i].Range, rewrites[i].Text, false)) any = true;
            if (!any) return false;
            // Only once something is written: with nothing to write, every caret stays where it is.
            _others.Clear();
            foreach (var other in others) _others.Add(new CodeCaret(OnElementEdges(other), -1));
            Select(kept, keepCell: false);
            Merge();
            return true;
        });

        return everyCaret ? Folding.Keeping(rewrites, Written) : Written();
    }

    /// <summary>Where <paramref name="selection"/> goes through <paramref name="shifts"/>. A caret inside a match stays a
    /// caret, after what was written: carried as a range, it selected it.</summary>
    private static CodeRange Carried(CodeRange selection, CodeShifts shifts)
    {
        var carried = shifts.Carry(selection);
        return selection.IsEmpty ? new CodeRange(carried.End) : carried;
    }

    /// <summary>Has the bar look for <paramref name="search"/>. False with the bar closed, whose toggles no key
    /// turns.</summary>
    private bool LookFor(CodeSearch search)
    {
        if (!Find.IsOpen) return false;
        Find.Search = search;
        return true;
    }

    private static CodeRange Stretch(IReadOnlyList<CodeTextEdit> rewrites) =>
        new(rewrites[0].Range.Start, rewrites[rewrites.Count - 1].Range.End);

    /// <summary>The text of the stretch <paramref name="rewrites"/> span with each of them written.</summary>
    private string Rewritten(IReadOnlyList<CodeTextEdit> rewrites)
    {
        var text = new StringBuilder();
        var from = rewrites[0].Range.Start;
        foreach (var rewrite in rewrites)
        {
            text.Append(_document.TextIn(new CodeRange(from, rewrite.Range.Start)));
            text.Append(rewrite.Text);
            from = rewrite.Range.End;
        }
        return text.ToString();
    }

    /// <summary>
    /// The bracket that PAIRS with the one at a position, or null — what draws the outline around
    /// a matching brace and what ⌘⇧\ jumps to. Counts nesting, so it lands on the right one.
    /// </summary>
    /// <summary>
    /// The bracket pair the CARET is against — the one an editor outlines. A caret sits BETWEEN
    /// characters, so it belongs to the bracket on either side of it, and the one behind wins
    /// (having just typed `)`, that is the one you mean).
    /// </summary>
    public (CodePosition Here, CodePosition There)? BracketAtCaret()
    {
        var caret = Caret;
        if (caret.Column > 0)
        {
            var behind = caret with { Column = caret.Column - 1 };
            if (MatchingBracket(behind) is { } match) return (behind, match);
        }
        return MatchingBracket(caret) is { } ahead ? (caret, ahead) : null;
    }

    public CodePosition? MatchingBracket(CodePosition at)
    {
        var here = _document.Clamp(at);
        var line = _document.Line(here.Line);
        if (here.Column >= line.Length) return null;
        var c = line[here.Column];

        foreach (var (open, close) in Highlighter.LanguageAt(_document, here).Rules.Brackets)
        {
            if (c == open) return ScanForBracket(here, open, close, forward: true);
            if (c == close) return ScanForBracket(here, close, open, forward: false);
        }
        return null;
    }

    /// <summary>
    /// The bracket that closes (or opens) the one at <paramref name="from"/>, by depth. A SCAN, not
    /// a caret: a bracket is one code unit and never part of a surrogate pair, so the text is read
    /// unit by unit. Stepping it the way the caret steps built every line's text elements on the
    /// way, and this runs on every frame the caret is on a bracket, across the whole file.
    /// </summary>
    private CodePosition? ScanForBracket(CodePosition from, char same, char other, bool forward)
    {
        var depth = 0;
        var line = from.Line;
        var column = from.Column;
        while (true)
        {
            var text = _document.Line(line);
            while (forward ? column < text.Length : column >= 0)
            {
                if (column < text.Length)
                {
                    var c = text[column];
                    if (c == same) depth++;
                    else if (c == other)
                    {
                        depth--;
                        if (depth == 0) return new CodePosition(line, column);
                    }
                }
                column += forward ? 1 : -1;
            }

            line += forward ? 1 : -1;
            if (line < 0 || line >= _document.LineCount) return null;
            column = forward ? 0 : _document.Line(line).Length - 1;
        }
    }
}
