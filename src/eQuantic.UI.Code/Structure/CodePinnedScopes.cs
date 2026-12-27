namespace eQuantic.UI.Code;

/// <summary>
/// The scopes the top of ONE editor's view is inside (#1126), a class and the method in it, whose first lines stay over the
/// code as it scrolls: which there are, from what the document declares (<see cref="CodeEditorController.Symbols"/>), and
/// which of them a view pins, and where.
/// <para>
/// The symbols are asked for when a document opens and again once nobody has typed for <see cref="Delay"/>. Between two
/// answers the scopes move with the text through every edit, so a line pinned while a person types is the line it was.
/// </para>
/// <para>
/// A scope is pinned by the line its name is on, never by an attribute or a comment above it, and only while some of what it
/// holds shows under it: one folded, or with no line between its first and its last, is not.
/// </para>
/// </summary>
public sealed class CodePinnedScopes
{
    /// <summary>How much of the view's height the pinned lines may take, so an editor a few lines tall still shows its
    /// code.</summary>
    private const float Share = 0.25f;

    private readonly CodeEditorController _editor;
    private readonly ProviderQuestion _question;
    // Each scope from its name to its end, in the order of the lines they start on and the widest first.
    private List<CodeRange> _scopes = [];

    internal CodePinnedScopes(CodeEditorController editor)
    {
        _editor = editor;
        _question = ProviderQuestion.AboutText(editor, Edited, Check, editor.Symbols.Fail);
    }

    /// <summary>
    /// Whether the host draws them: false to begin with, and then nothing is asked for them. The ready-made <c>CodeEditor</c>
    /// turns it on, and an app that draws an editor of its own does so too.
    /// </summary>
    public bool Enabled
    {
        get => _question.Enabled;
        set => _question.Enabled = value;
    }

    /// <summary>The most lines pinned at once: five, as VS Code has it. With more scopes around the view the outer ones
    /// stay.</summary>
    public int Most { get; set; } = 5;

    /// <summary>How long after the last edit the symbols are asked for again.</summary>
    public TimeSpan Delay { get; set; } = TimeSpan.FromMilliseconds(300);

    /// <summary>Raised when an answer changes the scopes. An edit moves them too, and a scroll pins others, and each says so
    /// itself.</summary>
    public event Action? Changed;

    /// <summary>Asks for the symbols again, and drops the question that is out: when their providers change, or one of them
    /// learned more about the text there is. What shows stays until the answer.</summary>
    public void Check()
    {
        _question.Drop();
        if (Enabled && _editor.Symbols.Providers.Count > 0) _question.Start(TimeSpan.Zero, Ask);
        else Show([]);
    }

    /// <summary>
    /// The lines pinned over the view as it stands (<see cref="CodeEditorController.View"/>), the outermost first. A scope's
    /// line is pinned from when it would go up past its place, under the lines of the scopes around it, until the scope's
    /// own end comes there, which pushes it away. None before the view's height is known.
    /// </summary>
    public IReadOnlyList<CodePinnedLine> Lines
    {
        get
        {
            var lines = new List<CodePinnedLine>();
            var most = Room();
            if (most == 0 || _scopes.Count == 0) return lines;
            var grid = _editor.Grid;
            var height = grid.Cell.Height;
            // Where the view starts, in rows, and part of one.
            var top = (_editor.View.Y - grid.Origin.Y) / height;
            foreach (var (line, _, last) in Nested(grid.LineAt(_editor.View.Y + most * height), most,
                         (first, last, depth) => first < top + depth && last + 1 > top + depth))
                lines.Add(new CodePinnedLine(line, MathF.Min(lines.Count, last - top) * height));
            return lines;
        }
    }

    /// <summary>
    /// How much of the view is covered over <paramref name="line"/> when it stands right under what is pinned for it: the
    /// room to leave over a line brought into view, or it would be brought under the lines pinned there.
    /// </summary>
    public float HeightOver(int line)
    {
        if (_scopes.Count == 0) return 0;
        var row = _editor.Grid.RowOf(line);
        return Nested(line - 1, Room(), (first, last, _) => first < row && last >= row).Count * _editor.Grid.Cell.Height;
    }

    /// <summary>
    /// Goes to the scope pinned by <paramref name="line"/>: the caret before its name, recorded as a jump, and the line in the
    /// view where it was pinned, with what it holds under it. Answers whether a scope starts there.
    /// </summary>
    public bool GoTo(int line)
    {
        foreach (var scope in _scopes)
        {
            if (scope.Start.Line != line) continue;
            _editor.JumpList.Jump(() => _editor.Selection = new CodeRange(scope.Start));
            _editor.RevealUnder(scope.Start, HeightOver(line));
            _editor.FocusNode.RequestFocus();
            return true;
        }
        return false;
    }

    /// <summary>Another document is there: nothing that was said is about it.</summary>
    internal void Forget() => _scopes = [];

    /// <summary>Takes an edit the document just took, before anybody is told of it, so the scopes always stand in the text
    /// there is. One whose name was inside what was replaced is gone with it: carried, every scope of a stretch written
    /// anew would start where the stretch does, on a line that opens none.</summary>
    internal void Carry(CodeEdit edit)
    {
        if (_scopes.Count == 0) return;
        var shift = new CodeShift(edit);
        var moved = new List<CodeRange>(_scopes.Count);
        foreach (var scope in _scopes)
            if (scope.Start <= edit.Range.Start || scope.Start >= edit.Range.End) moved.Add(shift.Carry(scope));
        _scopes = moved;
    }

    /// <summary>How many lines may be pinned over the view: none while its height is not known.</summary>
    private int Room()
    {
        var rows = _editor.View.Height / _editor.Grid.Cell.Height;
        return Math.Clamp((int)(rows * Share + 0.5f), 0, Math.Max(Most, 0));
    }

    /// <summary>
    /// The scopes one inside the other, from the outermost and <paramref name="most"/> at most, among the ones that start by
    /// line <paramref name="through"/>. Of the ones side by side in the same scope, the one <paramref name="holds"/> takes, by
    /// the rows of its first and its last line and how many are around it. Each is the line it starts on and those rows.
    /// </summary>
    private List<(int Line, int First, int Last)> Nested(int through, int most, Func<int, int, int, bool> holds)
    {
        var nested = new List<(int Line, int First, int Last)>();
        var grid = _editor.Grid;
        var around = -1;
        var end = _editor.Document.LineCount - 1;
        foreach (var scope in _scopes)
        {
            var line = scope.Start.Line;
            if (nested.Count == most || line > through) break;
            // One on the line of the scope around it, which says both.
            if (line <= around) continue;
            // An end before a line's first character is the end of the line before it, and what starts after the end of the
            // scope around it has no lines there.
            var last = Math.Min(scope.End.Column == 0 ? scope.End.Line - 1 : scope.End.Line, end);
            var first = grid.RowOf(line);
            var bottom = grid.RowOf(last);
            // A fold hides its first line or all it holds, or there is nothing between its first line and its last.
            if (grid.Rows?.IsVisible(line) == false || bottom < first + 2 || !holds(first, bottom, nested.Count)) continue;
            nested.Add((line, first, bottom));
            around = line;
            end = last;
        }
        return nested;
    }

    private void Edited(CodeChange change)
    {
        if (change.Replaced) Check();
        else _question.Typed(Enabled && _editor.Symbols.Providers.Count > 0, Delay, Ask);
    }

    private void Ask(int number)
    {
        var document = _editor.Document;
        _question.Every<ICodeSymbolProvider, IReadOnlyList<CodeSymbol>>(number, [.. _editor.Symbols.Providers],
            (provider, cancellation) => provider.SymbolsAsync(document, cancellation)!, answers => Answered(answers));
    }

    /// <summary>Takes what the providers answered, which is about the text there is: an edit drops the question.</summary>
    private void Answered(IReadOnlyList<IReadOnlyList<CodeSymbol>?> answers)
    {
        _question.Over();
        if (_question.Threw && answers.All(answer => answer is null)) return;
        var scopes = new List<CodeRange>();
        foreach (var answer in answers) Gather(answer ?? [], scopes);
        // By their lines and not by who holds whom: a service may answer a flat list, and two may answer parts of one tree.
        Show([.. scopes.OrderBy(scope => scope.Start.Line).ThenByDescending(scope => scope.End.Line)]);
    }

    /// <summary>Adds what each symbol spans from its name on, and what the ones it holds do.</summary>
    private void Gather(IReadOnlyList<CodeSymbol> symbols, List<CodeRange> into)
    {
        foreach (var symbol in symbols)
        {
            var name = _editor.Document.Clamp(symbol.SelectionRange.Start);
            var end = _editor.Document.Clamp(symbol.Range.End);
            if (end.Line > name.Line) into.Add(new CodeRange(name, end));
            Gather(symbol.Children, into);
        }
    }

    private void Show(List<CodeRange> scopes)
    {
        if (scopes.SequenceEqual(_scopes)) return;
        _scopes = scopes;
        Changed?.Invoke();
    }
}
