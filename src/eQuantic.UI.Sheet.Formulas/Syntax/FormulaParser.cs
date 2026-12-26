namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// Reads a formula's text by Excel's grammar (#989): a recursive descent over the tokens, one method a level of
/// precedence, building the tree. Highest first the levels are the range <c>:</c>, the intersection (white space), the
/// sign, <c>%</c>, <c>^</c>, <c>*</c> and <c>/</c>, <c>+</c> and <c>-</c>, <c>&amp;</c> and the comparisons, each
/// left-associative, so <c>=-2^2</c> is <c>(-2)^2</c> and <c>=2^3^2</c> is <c>(2^3)^2</c>, as Excel computes them. A
/// parser reads one text, in one dialect.
/// </summary>
/// <remarks>
/// A formula longer than Excel's 8 192 characters, or nested deeper than its 64 levels, is refused: the recursion is the
/// nesting, and the browser's stack holds about ten thousand frames. A chain of operators of one precedence is a loop,
/// not a recursion, however long.
/// </remarks>
internal sealed class FormulaParser
{
    /// <summary>The most characters a formula may hold.</summary>
    public const int MaxLength = 8192;

    /// <summary>The most levels of parentheses, calls and signs one inside another.</summary>
    public const int MaxDepth = 64;

    private const int LastLevel = 5;

    private readonly string _text;
    private readonly FormulaDialect _dialect;
    private List<FormulaToken> _tokens = new();
    private int _at;
    private int _depth;
    private SheetEntryProblem _problem;
    private int _problemAt;

    public FormulaParser(string text, FormulaDialect dialect)
    {
        _text = text;
        _dialect = dialect;
    }

    /// <summary>Reads the text, which begins with <c>=</c>.</summary>
    public FormulaParseResult Parse()
    {
        if (_text.Length > MaxLength) return new FormulaParseResult(null, SheetEntryProblem.Size, MaxLength);
        if (_text.Length == 0 || _text[0] != '=') return new FormulaParseResult(null, SheetEntryProblem.Misplaced, 0);
        var tokenizer = new FormulaTokenizer(_text, _dialect);
        _tokens = tokenizer.Read();
        if (tokenizer.Problem != SheetEntryProblem.None)
            return new FormulaParseResult(null, tokenizer.Problem, tokenizer.At);
        var root = Binary(1);
        if (root is not null && Current.Kind != FormulaTokenKind.End)
            root = Fail(Current.Kind == FormulaTokenKind.Close ? SheetEntryProblem.Parentheses : SheetEntryProblem.Misplaced);
        return root is null
            ? new FormulaParseResult(null, _problem, _problemAt)
            : new FormulaParseResult(root, SheetEntryProblem.None, 0);
    }

    private FormulaToken Current => _tokens[_at];

    /// <summary>The token <paramref name="ahead"/> places on, the end's when the text ends first.</summary>
    private FormulaToken Peek(int ahead) => _tokens[Math.Min(_at + ahead, _tokens.Count - 1)];

    private void Advance()
    {
        if (_at < _tokens.Count - 1) _at++;
    }

    private FormulaNode? Fail(SheetEntryProblem problem)
    {
        if (_problem == SheetEntryProblem.None)
        {
            _problem = problem;
            _problemAt = Current.Start;
        }
        return null;
    }

    /// <summary>One level deeper, or refused: false, the problem kept, past <see cref="MaxDepth"/>.</summary>
    private bool Enter()
    {
        _depth++;
        if (_depth <= MaxDepth) return true;
        Fail(SheetEntryProblem.Size);
        return false;
    }

    private static int LevelOf(FormulaOperator op)
    {
        switch (op)
        {
            case FormulaOperator.Equal:
            case FormulaOperator.NotEqual:
            case FormulaOperator.Less:
            case FormulaOperator.Greater:
            case FormulaOperator.LessOrEqual:
            case FormulaOperator.GreaterOrEqual:
                return 1;
            case FormulaOperator.Concat:
                return 2;
            case FormulaOperator.Add:
            case FormulaOperator.Subtract:
                return 3;
            case FormulaOperator.Multiply:
            case FormulaOperator.Divide:
                return 4;
            case FormulaOperator.Power:
                return 5;
            default:
                return 0;
        }
    }

    /// <summary>The operators of one level, from <paramref name="level"/> up to <c>^</c>: each level reads the one above it
    /// for its operands, and its own operators in a loop, which is what makes them left-associative.</summary>
    private FormulaNode? Binary(int level)
    {
        if (level > LastLevel) return Percent();
        var left = Binary(level + 1);
        while (left is not null && Current.Kind == FormulaTokenKind.Operator && LevelOf(Current.Operator) == level)
        {
            var op = Current.Operator;
            var gap = Current.Gap;
            Advance();
            var right = Binary(level + 1);
            if (right is null) return null;
            left = new FormulaBinary(op, left, right, gap);
        }
        return left;
    }

    /// <summary>An operand and the percent signs after it, each one a level: <c>=1%%</c> is a percent of a percent.</summary>
    private FormulaNode? Percent()
    {
        var operand = Sign();
        var levels = 0;
        while (operand is not null && Current.Kind == FormulaTokenKind.Percent)
        {
            if (!Enter()) return null;
            levels++;
            var gap = Current.Gap;
            Advance();
            operand = new FormulaPercent(operand, gap);
        }
        _depth -= levels;
        return operand;
    }

    private FormulaNode? Sign()
    {
        if (Current.Kind != FormulaTokenKind.Operator
            || (Current.Operator != FormulaOperator.Add && Current.Operator != FormulaOperator.Subtract))
            return Intersection();
        if (!Enter()) return null;
        var sign = Current.Operator;
        var gap = Current.Gap;
        Advance();
        var operand = Sign();
        _depth--;
        if (operand is null) return null;
        return new FormulaUnary(sign, operand) { Lead = gap };
    }

    /// <summary>Two references with white space between them are the cells both hold.</summary>
    private FormulaNode? Intersection()
    {
        var left = Reference();
        while (left is not null && Current.Gap.Length > 0 && StartsReference(Current))
        {
            var right = Reference();
            if (right is null) return null;
            left = new FormulaBinary(FormulaOperator.Intersect, left, right, "");
        }
        return left;
    }

    /// <summary>Two references with a <c>:</c> between them span a range, <c>C1:INDEX(C1:F1,3)</c>. Two written cells, two
    /// columns or two rows are one range, read with their first operand; this is every other pair.</summary>
    private FormulaNode? Reference()
    {
        var left = Operand();
        while (left is not null && Current.Kind == FormulaTokenKind.Colon)
        {
            if (!MayRefer(left)) return Fail(SheetEntryProblem.Misplaced);
            var gap = Current.Gap;
            Advance();
            var right = Operand();
            if (right is null) return null;
            if (!MayRefer(right)) return Fail(SheetEntryProblem.Misplaced);
            left = new FormulaBinary(FormulaOperator.Range, left, right, gap);
        }
        return left;
    }

    /// <summary>Whether a node may answer a reference: what a value written in the formula never does.</summary>
    private static bool MayRefer(FormulaNode node)
    {
        while (node is FormulaGroup group) node = group.Inner;
        return node is FormulaCell || node is FormulaRange || node is FormulaCall || node is FormulaName
            || node is FormulaError
            || node is FormulaBinary { Operator: FormulaOperator.Range or FormulaOperator.Intersect };
    }

    private static bool StartsReference(FormulaToken token) =>
        token.Kind == FormulaTokenKind.Cell || token.Kind == FormulaTokenKind.Name || token.Kind == FormulaTokenKind.Open;

    private FormulaNode? Operand()
    {
        var token = Current;
        var gap = token.Gap;
        FormulaNode? node;
        switch (token.Kind)
        {
            case FormulaTokenKind.Number:
                node = RowRange();
                if (node is null)
                {
                    node = new FormulaNumber(token.Number);
                    Advance();
                }
                break;
            case FormulaTokenKind.Text:
                Advance();
                node = new FormulaText(token.Text);
                break;
            case FormulaTokenKind.Error:
                Advance();
                node = new FormulaError(token.Error);
                break;
            case FormulaTokenKind.Cell:
                node = CellOrRange();
                break;
            case FormulaTokenKind.Name:
                node = NameOrCall();
                break;
            case FormulaTokenKind.Open:
                node = Group();
                break;
            case FormulaTokenKind.Close:
                return Fail(SheetEntryProblem.Parentheses);
            default:
                return Fail(SheetEntryProblem.Misplaced);
        }
        if (node is not null) node.Lead = gap;
        return node;
    }

    /// <summary>A cell, or the range it begins when a <c>:</c> and another cell follow.</summary>
    private FormulaNode? CellOrRange()
    {
        var first = Current.Cell!;
        Advance();
        if (Current.Kind != FormulaTokenKind.Colon || Peek(1).Kind != FormulaTokenKind.Cell)
            return new FormulaCell(first.Row, first.Col, first.RowAnchored, first.ColAnchored);
        Advance();
        var last = Current.Cell!;
        Advance();
        return FormulaRange.Between(FormulaSpan.Cells, first, last);
    }

    /// <summary>Whole rows, <c>1:3</c>, when the number at the cursor is a row and a <c>:</c> and another row follow;
    /// null, the cursor where it was, otherwise.</summary>
    private FormulaNode? RowRange()
    {
        if (Peek(1).Kind != FormulaTokenKind.Colon || !RowOf(Current, out var first, out var firstAnchored)) return null;
        if (!RowOf(Peek(2), out var last, out var lastAnchored)) return null;
        Advance();
        Advance();
        Advance();
        return FormulaRange.Between(FormulaSpan.Rows, new FormulaCell(first, 0, firstAnchored, false),
            new FormulaCell(last, 0, lastAnchored, false));
    }

    /// <summary>A row a token names: whole digits, or a dollar and whole digits, from 1 to the last row.</summary>
    internal static bool RowOf(FormulaToken token, out int row, out bool anchored)
    {
        row = 0;
        anchored = false;
        if (token.Kind != FormulaTokenKind.Number && token.Kind != FormulaTokenKind.Name) return false;
        var text = token.Text;
        var at = 0;
        if (token.Kind == FormulaTokenKind.Name)
        {
            if (text.Length < 2 || text[0] != '$') return false;
            anchored = true;
            at = 1;
        }
        if (text.Length - at < 1 || text.Length - at > 7) return false;
        var value = 0;
        for (var i = at; i < text.Length; i++)
        {
            if (text[i] < '0' || text[i] > '9') return false;
            value = value * 10 + (text[i] - '0');
        }
        if (value < 1 || value > FormulaCell.MaxRows) return false;
        row = value - 1;
        return true;
    }

    /// <summary>A column a name token names: one to three letters, with or without a dollar before them, up to XFD.</summary>
    internal static bool ColumnOf(FormulaToken token, out int col, out bool anchored)
    {
        col = 0;
        anchored = false;
        if (token.Kind != FormulaTokenKind.Name) return false;
        var text = token.Text;
        var at = 0;
        if (text.Length > 0 && text[0] == '$')
        {
            anchored = true;
            at = 1;
        }
        var letters = text.Length - at;
        if (letters < 1 || letters > 3) return false;
        var value = 0;
        for (var i = at; i < text.Length; i++)
        {
            var c = text[i];
            if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z'))) return false;
            value = value * 26 + (char.ToUpperInvariant(c) - 'A' + 1);
        }
        if (value > CellRef.MaxCols) return false;
        col = value - 1;
        return true;
    }

    private FormulaNode? NameOrCall()
    {
        var token = Current;
        var next = Peek(1);
        if (Called(0)) return Call();

        if (_dialect.Truth(token.Text) is { } truth)
        {
            Advance();
            return new FormulaBoolean(truth);
        }
        if (next.Kind == FormulaTokenKind.Colon && ColumnOf(token, out var first, out var firstAnchored)
            && ColumnOf(Peek(2), out var last, out var lastAnchored) && !Called(2))
        {
            Advance();
            Advance();
            Advance();
            return FormulaRange.Between(FormulaSpan.Columns, new FormulaCell(0, first, false, firstAnchored),
                new FormulaCell(0, last, false, lastAnchored));
        }
        if (next.Kind == FormulaTokenKind.Colon && RowOf(token, out var topRow, out var topAnchored)
            && RowOf(Peek(2), out var bottomRow, out var bottomAnchored))
        {
            Advance();
            Advance();
            Advance();
            return FormulaRange.Between(FormulaSpan.Rows, new FormulaCell(topRow, 0, topAnchored, false),
                new FormulaCell(bottomRow, 0, bottomAnchored, false));
        }
        Advance();
        return new FormulaName(token.Text.ToUpperInvariant());
    }

    /// <summary>Whether the name <paramref name="ahead"/> places on is a function's: a parenthesis follows it with nothing
    /// between.</summary>
    private bool Called(int ahead)
    {
        var next = Peek(ahead + 1);
        return next.Kind == FormulaTokenKind.Open && next.Gap.Length == 0;
    }

    /// <summary>A name directly followed by its argument list. An argument left out is a missing one, and a call with
    /// nothing between its parentheses has none.</summary>
    private FormulaNode? Call()
    {
        var name = _dialect.Stored(Current.Text);
        Advance();
        Advance();
        if (!Enter()) return null;
        var arguments = new List<FormulaNode>();
        var gaps = new List<string>();
        var closeLead = "";
        if (Current.Kind == FormulaTokenKind.Close)
        {
            closeLead = Current.Gap;
            Advance();
        }
        else
        {
            while (true)
            {
                FormulaNode? argument;
                if (Current.Kind == FormulaTokenKind.Separator || Current.Kind == FormulaTokenKind.Close)
                    argument = new FormulaMissing();
                else argument = Binary(1);
                if (argument is null) return null;
                arguments.Add(argument);
                gaps.Add(Current.Gap);
                if (Current.Kind == FormulaTokenKind.Separator)
                {
                    Advance();
                    continue;
                }
                if (Current.Kind == FormulaTokenKind.Close)
                {
                    Advance();
                    break;
                }
                return Fail(Current.Kind == FormulaTokenKind.End ? SheetEntryProblem.Parentheses : SheetEntryProblem.Misplaced);
            }
        }
        _depth--;
        return new FormulaCall(name, arguments, gaps, closeLead);
    }

    private FormulaNode? Group()
    {
        Advance();
        if (!Enter()) return null;
        var inner = Binary(1);
        if (inner is null) return null;
        if (Current.Kind != FormulaTokenKind.Close)
            return Fail(Current.Kind == FormulaTokenKind.End ? SheetEntryProblem.Parentheses : SheetEntryProblem.Misplaced);
        var closeLead = Current.Gap;
        Advance();
        _depth--;
        return new FormulaGroup(inner, closeLead);
    }
}
