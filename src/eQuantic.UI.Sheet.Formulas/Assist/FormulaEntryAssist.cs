using eQuantic.UI.Code;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// What the calculator offers the entry while a formula is typed (#989, 7d): the references it holds, where a reference
/// pointed on the grid goes, F4's cycle of a reference's anchors, the completion of the catalogue's names and the hint
/// of the call being typed. It reads the entry in the form the person types it, the culture's
/// (<see cref="FormulaCalculator.Typed"/>), and works on its TOKENS, never on a parse: an unfinished formula,
/// <c>=SUM(A1,</c>, has no tree, and Excel colours and points while it is unfinished.
/// </summary>
internal sealed class FormulaEntryAssist : ISheetEntryAssist
{
    private readonly FormulaCalculator _calculator;
    private readonly FormulaCatalog _catalog;

    public FormulaEntryAssist(FormulaCalculator calculator, FormulaCatalog catalog)
    {
        _calculator = calculator;
        _catalog = catalog;
        Completion = new FormulaCompletion(this);
        Signatures = new FormulaSignatures(this);
    }

    /// <inheritdoc />
    public ICodeCompletionProvider Completion { get; }

    /// <inheritdoc />
    public ICodeSignatureProvider Signatures { get; }

    /// <summary>The form the person types in, read now.</summary>
    internal FormulaDialect Dialect => _calculator.Typed();

    /// <inheritdoc />
    public IReadOnlyList<SheetReferenceMark> References(string text)
    {
        var marks = new List<SheetReferenceMark>();
        if (!_calculator.Claims(text) || _calculator.Holder is not { } sheet) return marks;
        var document = CodeDocument.FromText(text);
        var tokens = new FormulaTokenizer(text, Dialect).Read();
        var tinted = new List<SheetRange>();
        var at = 0;
        while (at < tokens.Count)
        {
            var next = ReferenceEnd(tokens, at, out var named);
            if (next < 0)
            {
                at++;
                continue;
            }
            var start = tokens[at].Start;
            var end = tokens[next - 1].Start + tokens[next - 1].Length;
            at = next;
            // A reference past the sheet's last row or column names no cell of it, and is not marked.
            if (named.TopRow >= sheet.Rows || named.LeftCol >= sheet.Cols) continue;
            var range = new SheetRange(named.TopLeft,
                new CellRef(Math.Min(named.BottomRow, sheet.Rows - 1), Math.Min(named.RightCol, sheet.Cols - 1)));
            var tint = tinted.IndexOf(range);
            if (tint < 0)
            {
                tint = tinted.Count;
                tinted.Add(range);
            }
            marks.Add(new SheetReferenceMark(
                new CodeRange(document.PositionOf(start), document.PositionOf(end)), range, tint));
        }
        return marks;
    }

    /// <summary>
    /// Whether a reference begins at <paramref name="at"/>: a cell, two cells around <c>:</c>, or whole columns or rows
    /// (<c>A:C</c>, <c>1:3</c>), read as the parser reads them. Answers the index of the token after it, with the range it
    /// names in <paramref name="range"/>, its corners ordered; -1 when none begins there.
    /// </summary>
    private static int ReferenceEnd(List<FormulaToken> tokens, int at, out SheetRange range)
    {
        range = new SheetRange(new CellRef(0, 0));
        var first = tokens[at];
        var colon = at + 2 < tokens.Count && tokens[at + 1].Kind == FormulaTokenKind.Colon;
        if (first.Kind == FormulaTokenKind.Cell)
        {
            var corner = new CellRef(first.Cell!.Row, first.Cell.Col);
            if (colon && tokens[at + 2].Kind == FormulaTokenKind.Cell)
            {
                var other = tokens[at + 2].Cell!;
                range = Ordered(corner, new CellRef(other.Row, other.Col));
                return at + 3;
            }
            range = new SheetRange(corner);
            return at + 1;
        }
        if (!colon) return -1;
        var last = tokens[at + 2];
        if (FormulaParser.ColumnOf(first, out var left, out _) && FormulaParser.ColumnOf(last, out var right, out _))
        {
            range = Ordered(new CellRef(0, left), new CellRef(FormulaCell.MaxRows - 1, right));
            return at + 3;
        }
        if (FormulaParser.RowOf(first, out var top, out _) && FormulaParser.RowOf(last, out var bottom, out _))
        {
            range = Ordered(new CellRef(top, 0), new CellRef(bottom, CellRef.MaxCols - 1));
            return at + 3;
        }
        return -1;
    }

    /// <summary>The range between two corners, ordered on each axis, so <c>B2:A1</c> and <c>A1:B2</c> are one range.</summary>
    private static SheetRange Ordered(CellRef a, CellRef b) =>
        new(new CellRef(Math.Min(a.Row, b.Row), Math.Min(a.Col, b.Col)),
            new CellRef(Math.Max(a.Row, b.Row), Math.Max(a.Col, b.Col)));

    /// <inheritdoc />
    public CodeRange? ReferenceSlot(string text, CodePosition caret)
    {
        if (!_calculator.Claims(text)) return null;
        var offset = CodeDocument.FromText(text).OffsetOf(caret);
        if (offset < 1) return null;
        var tokenizer = new FormulaTokenizer(text, Dialect);
        var tokens = tokenizer.Read();
        // A reading stopped before the caret (an open text, a character no formula holds) leaves the caret nowhere an
        // operand starts.
        if (tokenizer.Problem != SheetEntryProblem.None && tokenizer.At < offset) return null;
        return OperandMayStart(tokens, offset, rangeEnd: true) ? new CodeRange(caret) : null;
    }

    /// <summary>Whether an operand may start at <paramref name="offset"/>: it stands inside no token, and the token
    /// before it, if any, is an operator, an opening parenthesis or the separator; with none before it, right after
    /// the <c>=</c>. With <paramref name="rangeEnd"/> a <c>:</c> before it is one too: a reference pointed there is the
    /// end of the range the colon begins, as Excel writes <c>A1:B5</c> from <c>A1:</c> and a press on B5. The names'
    /// completion does not ask for it: after a colon a name is most often a column of a range being written, and the
    /// list opens where the design measured it.</summary>
    private static bool OperandMayStart(List<FormulaToken> tokens, int offset, bool rangeEnd = false)
    {
        FormulaToken? before = null;
        foreach (var token in tokens)
        {
            if (token.Kind == FormulaTokenKind.End || token.Start >= offset) break;
            if (token.Start + token.Length > offset) return false;
            before = token;
        }
        return before is null
            || before.Kind == FormulaTokenKind.Operator
            || before.Kind == FormulaTokenKind.Open
            || before.Kind == FormulaTokenKind.Separator
            || (rangeEnd && before.Kind == FormulaTokenKind.Colon);
    }

    /// <inheritdoc />
    public (string Text, CodeRange Selection) CycleAnchor(string text, CodeRange selection)
    {
        if (!_calculator.Claims(text)) return (text, selection);
        var document = CodeDocument.FromText(text);
        var from = document.OffsetOf(selection.Start);
        var to = document.OffsetOf(selection.End);
        var cells = new List<FormulaToken>();
        foreach (var token in new FormulaTokenizer(text, Dialect).Read())
        {
            if (token.Kind != FormulaTokenKind.Cell) continue;
            var end = token.Start + token.Length;
            if (from == to)
            {
                // With nothing selected, the one the caret stands right after, or else the one it is inside.
                if (end == from)
                {
                    cells.Clear();
                    cells.Add(token);
                    break;
                }
                if (token.Start < from && from < end && cells.Count == 0) cells.Add(token);
            }
            else if (token.Start < to && end > from) cells.Add(token);
        }
        if (cells.Count == 0) return (text, selection);

        // Every reference takes the state that follows the first one's: relative, both anchored, the row, the column.
        var first = cells[0].Cell!;
        var toAbsolute = !first.ColAnchored && !first.RowAnchored;
        var toRow = first.ColAnchored && first.RowAnchored;
        var toColumn = !first.ColAnchored && first.RowAnchored;
        var colAnchored = toAbsolute || toColumn;
        var rowAnchored = toAbsolute || toRow;

        var written = "";
        var last = 0;
        var selectedFrom = -1;
        var selectedTo = -1;
        foreach (var token in cells)
        {
            written += text.Substring(last, token.Start - last);
            if (selectedFrom < 0) selectedFrom = written.Length;
            var cell = token.Cell!;
            written += new FormulaCell(cell.Row, cell.Col, rowAnchored, colAnchored).ToA1();
            selectedTo = written.Length;
            last = token.Start + token.Length;
        }
        written += text.Substring(last);
        var changed = CodeDocument.FromText(written);
        return (written, new CodeRange(changed.PositionOf(selectedFrom), changed.PositionOf(selectedTo)));
    }

    /// <summary>
    /// The catalogue's names, in the interface's language, that start with the name the caret ends, where an operand may
    /// start, case aside, each written with its opening parenthesis over the whole name: none outside a claimed text, or
    /// where the caret ends no name. Asked again as the name changes.
    /// </summary>
    internal CodeCompletionList Names(string text, CodePosition caret)
    {
        if (!_calculator.Claims(text)) return CodeCompletionList.Empty;
        var document = CodeDocument.FromText(text);
        var offset = document.OffsetOf(caret);
        var dialect = Dialect;
        var tokens = new FormulaTokenizer(text, dialect).Read();
        for (var i = 0; i < tokens.Count; i++)
        {
            var token = tokens[i];
            if (token.Kind == FormulaTokenKind.End || token.Start + token.Length > offset) break;
            if (token.Start + token.Length < offset) continue;
            var named = token.Kind == FormulaTokenKind.Name || token.Kind == FormulaTokenKind.Cell;
            if (!named || token.Text.Contains('$') || !OperandMayStart(tokens, token.Start)) break;
            var typed = token.Text.ToUpperInvariant();
            var replacing = new CodeRange(document.PositionOf(token.Start), caret);
            var items = new List<CodeCompletionItem>();
            foreach (var function in _catalog.Functions)
            {
                var name = dialect.NameOf(function);
                if (!name.StartsWith(typed, StringComparison.Ordinal)) continue;
                items.Add(new CodeCompletionItem(name, CodeCompletionKind.Function)
                {
                    InsertText = name + "(",
                    SortText = name,
                    Replacing = replacing,
                });
            }
            return new CodeCompletionList(items, IsIncomplete: true);
        }
        return new CodeCompletionList([], IsIncomplete: true);
    }

    /// <summary>
    /// The hint of the innermost call around <paramref name="caret"/>, its parameters separated by the culture's list
    /// separator, an optional one in brackets, and the one the caret's argument is on active; null outside a call or
    /// for a function the catalogue does not hold. A repeating parameter is numbered by the argument (design decision 7):
    /// while the caret's argument is a declared parameter the label is the declared list and a trailing <c>...</c>, and
    /// past them a leading <c>...</c>, the current parameter, the next one and a trailing <c>...</c>.
    /// </summary>
    internal CodeSignatureHelp? Hint(string text, CodePosition caret)
    {
        if (!_calculator.Claims(text)) return null;
        var dialect = Dialect;
        var call = InnermostCall(text, CodeDocument.FromText(text).OffsetOf(caret), dialect);
        if (call is null) return null;
        return _catalog.Find(dialect.Stored(call.Name)) is { } function ? Signature(function, call.Argument, dialect) : null;
    }

    /// <inheritdoc />
    public CodePosition? CallStart(string text, CodePosition caret)
    {
        if (!_calculator.Claims(text)) return null;
        var document = CodeDocument.FromText(text);
        return InnermostCall(text, document.OffsetOf(caret), Dialect) is { } call ? document.PositionOf(call.Start) : null;
    }

    /// <summary>
    /// The innermost call open around <paramref name="offset"/>: its name, where the name starts and the argument the
    /// offset is on inside it; null outside a call. A parenthesis that is no call's (a group) is passed over for the call
    /// around it.
    /// </summary>
    private static FormulaCallAt? InnermostCall(string text, int offset, FormulaDialect dialect)
    {
        var tokens = new FormulaTokenizer(text, dialect).Read();
        // The parentheses open before the offset, the innermost last: each its callee's name token, null for one that is
        // no call, and the argument the offset would be on inside it.
        var callees = new List<FormulaToken?>();
        var arguments = new List<int>();
        for (var i = 0; i < tokens.Count; i++)
        {
            var token = tokens[i];
            if (token.Kind == FormulaTokenKind.End || token.Start + token.Length > offset) break;
            if (token.Kind == FormulaTokenKind.Open)
            {
                var called = i > 0 && tokens[i - 1].Kind == FormulaTokenKind.Name && token.Gap.Length == 0;
                callees.Add(called ? tokens[i - 1] : null);
                arguments.Add(0);
            }
            else if (token.Kind == FormulaTokenKind.Close && callees.Count > 0)
            {
                callees.RemoveAt(callees.Count - 1);
                arguments.RemoveAt(arguments.Count - 1);
            }
            else if (token.Kind == FormulaTokenKind.Separator && arguments.Count > 0)
            {
                arguments[arguments.Count - 1] = arguments[arguments.Count - 1] + 1;
            }
        }
        for (var level = callees.Count - 1; level >= 0; level--)
        {
            if (callees[level] is { } callee) return new FormulaCallAt(callee.Text, callee.Start, arguments[level]);
        }
        return null;
    }

    private static CodeSignatureHelp Signature(FormulaFunction function, int argument, FormulaDialect dialect)
    {
        var separator = dialect.ListSeparator + " ";
        var name = dialect.NameOf(function);
        var parameters = function.Parameters;
        var count = parameters.Count;
        var repeats = count > 0 && parameters[count - 1].Repeating;
        var shown = new List<string>();
        string label;
        int active;
        if (argument < count || !repeats)
        {
            foreach (var parameter in parameters) shown.Add(Shown(parameter.Name, parameter.Optional));
            label = name + "(" + string.Join(separator, shown) + (repeats ? separator + "..." : "") + ")";
            active = argument < count ? argument : -1;
        }
        else if (function.RepeatingFrom == count - 1)
        {
            var repeating = parameters[count - 1];
            var step = argument - (count - 1);
            shown.Add(Shown(Numbered(repeating.Name, step), repeating.Optional));
            shown.Add(Shown(Numbered(repeating.Name, step + 1), repeating.Optional));
            label = name + "(..." + separator + shown[0] + separator + shown[1] + separator + "...)";
            active = 0;
        }
        else
        {
            // Parameters that repeat together are shown together, the turn the argument is in.
            var first = function.RepeatingFrom;
            var turn = (argument - first) / (count - first);
            for (var i = first; i < count; i++)
                shown.Add(Shown(Numbered(parameters[i].Name, turn), parameters[i].Optional));
            label = name + "(..." + separator + string.Join(separator, shown) + separator + "...)";
            active = (argument - first) % (count - first);
        }
        var labelled = new List<CodeSignatureParameter>();
        foreach (var parameter in shown) labelled.Add(new CodeSignatureParameter(parameter));
        return new CodeSignatureHelp([new CodeSignature(label) { Parameters = labelled }]) { ActiveParameter = active };
    }

    /// <summary>A parameter as the hint writes it: an optional one in brackets.</summary>
    private static string Shown(string name, bool optional) => optional ? "[" + name + "]" : name;

    /// <summary><paramref name="name"/>, a repeating parameter's, numbered <paramref name="step"/> arguments past its
    /// own: <c>number2</c> two past is <c>number4</c>, and a name with no number counts from 1.</summary>
    private static string Numbered(string name, int step)
    {
        var digits = name.Length;
        while (digits > 0 && name[digits - 1] >= '0' && name[digits - 1] <= '9') digits--;
        var first = digits < name.Length ? int.Parse(name.Substring(digits)) : 1;
        return name.Substring(0, digits) + (first + step);
    }
}
