using System.Globalization;
using System.Text;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// Cuts a formula's text into tokens (#989), in a dialect: numbers with the dialect's decimal separator, calls
/// separated by its list separator. White space is kept with the token that follows it. A character that begins no
/// token, a text left open and an error code that is none of the seven stop the reading and name the problem.
/// </summary>
internal sealed class FormulaTokenizer
{
    /// <summary>How many significant digits of a number Excel keeps when a formula writes it.</summary>
    private const int SignificantDigits = 15;

    private readonly string _text;
    private readonly FormulaDialect _dialect;
    private int _at;

    public FormulaTokenizer(string text, FormulaDialect dialect)
    {
        _text = text;
        _dialect = dialect;
    }

    /// <summary>What stopped the reading, <see cref="SheetEntryProblem.None"/> when nothing did.</summary>
    public SheetEntryProblem Problem { get; private set; }

    /// <summary>Where it stopped.</summary>
    public int At { get; private set; }

    /// <summary>The tokens after the leading <c>=</c>, the last of them <see cref="FormulaTokenKind.End"/>; the ones read
    /// before a problem when there is one.</summary>
    public List<FormulaToken> Read()
    {
        var tokens = new List<FormulaToken>();
        _at = 1;
        while (true)
        {
            var gap = Gap();
            if (_at >= _text.Length)
            {
                tokens.Add(new FormulaToken(FormulaTokenKind.End, _text.Length, 0, gap));
                return tokens;
            }
            var token = Next(gap);
            if (token is null) return tokens;
            tokens.Add(token);
        }
    }

    private string Gap()
    {
        var start = _at;
        while (_at < _text.Length && char.IsWhiteSpace(_text[_at])) _at++;
        return _text.Substring(start, _at - start);
    }

    private FormulaToken? Fail(SheetEntryProblem problem, int at)
    {
        Problem = problem;
        At = at;
        return null;
    }

    private bool Matches(string text) => string.CompareOrdinal(_text, _at, text, 0, text.Length) == 0;

    private bool DigitAt(int index) => index < _text.Length && _text[index] >= '0' && _text[index] <= '9';

    private FormulaToken? Next(string gap)
    {
        var c = _text[_at];
        if (c == '"') return ReadText(gap);
        if (DigitAt(_at) || (Matches(_dialect.DecimalSeparator) && DigitAt(_at + _dialect.DecimalSeparator.Length)))
            return ReadNumber(gap);
        if (char.IsLetter(c) || c == '_' || c == '$') return ReadWord(gap);
        if (c == '#') return ReadError(gap);
        if (Matches(_dialect.ListSeparator)) return Simple(FormulaTokenKind.Separator, _dialect.ListSeparator.Length, gap);
        switch (c)
        {
            case '+': return Operator(FormulaOperator.Add, 1, gap);
            case '-': return Operator(FormulaOperator.Subtract, 1, gap);
            case '*': return Operator(FormulaOperator.Multiply, 1, gap);
            case '/': return Operator(FormulaOperator.Divide, 1, gap);
            case '^': return Operator(FormulaOperator.Power, 1, gap);
            case '&': return Operator(FormulaOperator.Concat, 1, gap);
            case '=': return Operator(FormulaOperator.Equal, 1, gap);
            case '<':
                if (_at + 1 < _text.Length && _text[_at + 1] == '=') return Operator(FormulaOperator.LessOrEqual, 2, gap);
                if (_at + 1 < _text.Length && _text[_at + 1] == '>') return Operator(FormulaOperator.NotEqual, 2, gap);
                return Operator(FormulaOperator.Less, 1, gap);
            case '>':
                if (_at + 1 < _text.Length && _text[_at + 1] == '=') return Operator(FormulaOperator.GreaterOrEqual, 2, gap);
                return Operator(FormulaOperator.Greater, 1, gap);
            case '%': return Simple(FormulaTokenKind.Percent, 1, gap);
            case ':': return Simple(FormulaTokenKind.Colon, 1, gap);
            case '(': return Simple(FormulaTokenKind.Open, 1, gap);
            case ')': return Simple(FormulaTokenKind.Close, 1, gap);
            default: return Fail(SheetEntryProblem.Misplaced, _at);
        }
    }

    private FormulaToken Simple(FormulaTokenKind kind, int length, string gap)
    {
        var token = new FormulaToken(kind, _at, length, gap);
        _at += length;
        return token;
    }

    private FormulaToken Operator(FormulaOperator op, int length, string gap)
    {
        var token = new FormulaToken(FormulaTokenKind.Operator, _at, length, gap) { Operator = op };
        _at += length;
        return token;
    }

    private FormulaToken? ReadText(string gap)
    {
        var start = _at;
        var characters = new StringBuilder();
        _at++;
        while (_at < _text.Length)
        {
            if (_text[_at] == '"')
            {
                if (_at + 1 < _text.Length && _text[_at + 1] == '"')
                {
                    characters.Append('"');
                    _at += 2;
                    continue;
                }
                _at++;
                return new FormulaToken(FormulaTokenKind.Text, start, _at - start, gap) { Text = characters.ToString() };
            }
            characters.Append(_text[_at]);
            _at++;
        }
        return Fail(SheetEntryProblem.Text, start);
    }

    /// <summary>A number: digits, the dialect's decimal separator and more digits, and an exponent. Read into
    /// Excel's own form, a point, so one parse reads it whatever the dialect. Excel keeps fifteen significant digits of
    /// a number a formula writes and turns the rest into zeros, cutting them and not rounding: <c>2.9999999999999996</c>
    /// is <c>2.99999999999999</c>, and <c>123456789012345678</c> is <c>123456789012345000</c>.</summary>
    private FormulaToken? ReadNumber(string gap)
    {
        var start = _at;
        var number = new StringBuilder();
        var significant = 0;
        while (DigitAt(_at))
        {
            significant = Keep(number, _text[_at], significant);
            _at++;
        }
        if (Matches(_dialect.DecimalSeparator))
        {
            _at += _dialect.DecimalSeparator.Length;
            number.Append('.');
            while (DigitAt(_at))
            {
                significant = Keep(number, _text[_at], significant);
                _at++;
            }
        }
        if (_at < _text.Length && (_text[_at] == 'E' || _text[_at] == 'e'))
        {
            var sign = _at + 1 < _text.Length && (_text[_at + 1] == '+' || _text[_at + 1] == '-') ? 1 : 0;
            if (DigitAt(_at + 1 + sign))
            {
                number.Append('E');
                if (sign == 1) number.Append(_text[_at + 1]);
                _at += 1 + sign;
                while (DigitAt(_at))
                {
                    number.Append(_text[_at]);
                    _at++;
                }
            }
        }
        var value = double.Parse(number.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture);
        if (double.IsInfinity(value)) return Fail(SheetEntryProblem.Misplaced, start);
        return new FormulaToken(FormulaTokenKind.Number, start, _at - start, gap)
        {
            Text = _text.Substring(start, _at - start),
            Number = value,
        };
    }

    /// <summary>Appends a digit of a number's mantissa, a zero where fifteen significant digits are already kept, and
    /// answers how many significant digits there are now: the zeros a number starts with are not significant.</summary>
    private static int Keep(StringBuilder number, char digit, int significant)
    {
        if (significant == 0 && digit == '0')
        {
            number.Append(digit);
            return 0;
        }
        number.Append(significant < SignificantDigits ? digit : '0');
        return significant + 1;
    }

    /// <summary>A word of letters, digits, underscores, points and dollars: a cell when it is one, a name otherwise, and a
    /// name always directly before a parenthesis, as Excel reads <c>LOG10(</c>, which is a cell of its grid too.</summary>
    private FormulaToken ReadWord(string gap)
    {
        var start = _at;
        while (_at < _text.Length)
        {
            var c = _text[_at];
            if (char.IsLetterOrDigit(c) || c == '_' || c == '.' || c == '$') _at++;
            else break;
        }
        var word = _text.Substring(start, _at - start);
        var called = _at < _text.Length && _text[_at] == '(';
        var cell = called ? null : CellOf(word);
        if (cell is not null) return new FormulaToken(FormulaTokenKind.Cell, start, _at - start, gap) { Text = word, Cell = cell };
        return new FormulaToken(FormulaTokenKind.Name, start, _at - start, gap) { Text = word };
    }

    /// <summary>The cell <paramref name="word"/> names, when it names one of Excel's grid: one to three letters, a row of
    /// 1 to 1 048 576, each axis with its own dollar. A column past XFD or a row past the last is a name.</summary>
    private static FormulaCell? CellOf(string word)
    {
        var at = 0;
        var colAnchored = word.Length > 0 && word[0] == '$';
        if (colAnchored) at++;
        var col = 0;
        var letters = 0;
        while (at < word.Length && ((word[at] >= 'A' && word[at] <= 'Z') || (word[at] >= 'a' && word[at] <= 'z')))
        {
            col = col * 26 + (char.ToUpperInvariant(word[at]) - 'A' + 1);
            letters++;
            at++;
        }
        if (letters < 1 || letters > 3 || col > CellRef.MaxCols) return null;
        var rowAnchored = at < word.Length && word[at] == '$';
        if (rowAnchored) at++;
        var row = 0;
        var digits = 0;
        while (at < word.Length && word[at] >= '0' && word[at] <= '9')
        {
            if (digits < 8) row = row * 10 + (word[at] - '0');
            digits++;
            at++;
        }
        if (digits < 1 || digits > 7 || at != word.Length || row < 1 || row > FormulaCell.MaxRows) return null;
        return new FormulaCell(row - 1, col - 1, rowAnchored, colAnchored);
    }

    /// <summary>An error's code. No code begins another, so it ends where one is whole: the <c>/</c> of <c>#N/A/2</c>
    /// divides.</summary>
    private FormulaToken? ReadError(string gap)
    {
        var start = _at;
        _at++;
        while (_at < _text.Length)
        {
            var c = _text[_at];
            if (!char.IsLetterOrDigit(c) && c != '/' && c != '!' && c != '?') break;
            _at++;
            var error = SheetValue.ErrorOf(_text.Substring(start, _at - start));
            if (error != SheetError.None)
                return new FormulaToken(FormulaTokenKind.Error, start, _at - start, gap) { Error = error };
        }
        return Fail(SheetEntryProblem.Misplaced, start);
    }
}
