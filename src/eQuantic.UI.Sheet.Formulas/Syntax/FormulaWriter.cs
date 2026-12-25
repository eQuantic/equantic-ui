using System.Globalization;
using System.Text;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// Writes a formula's tree as text in a dialect (#989), the white space typed kept. In Excel's own form it is the
/// normalisation of a commit: names and references upper-cased, a range's ends ordered, numbers as Excel writes them,
/// and the dialect's punctuation and function names written as Excel's. A chain of operators of one precedence is written down its spine
/// in a loop, so a formula of thousands of terms costs no stack. A <see cref="FormulaRewriter"/> writes each cell and range
/// it names as it answers (#989, 7c: the grid moved under the formula), and the writer says whether any changed.
/// </summary>
internal sealed class FormulaWriter
{
    private readonly FormulaDialect _dialect;
    private readonly FormulaRewriter? _rewriter;

    public FormulaWriter(FormulaDialect dialect, FormulaRewriter? rewriter = null)
    {
        _dialect = dialect;
        _rewriter = rewriter;
    }

    /// <summary>Whether the rewriter answered a reference with another, in what was written so far.</summary>
    public bool Rewrote { get; private set; }

    /// <summary>The formula, with its leading <c>=</c>.</summary>
    public string Write(FormulaNode root)
    {
        var into = new StringBuilder("=");
        Emit(root, into);
        return into.ToString();
    }

    private void Emit(FormulaNode node, StringBuilder into)
    {
        into.Append(node.Lead);
        var written = node;
        if (_rewriter is not null && (node is FormulaCell || node is FormulaRange))
        {
            written = _rewriter.Rewrite(node);
            if (!ReferenceEquals(written, node)) Rewrote = true;
        }
        switch (written)
        {
            case FormulaNumber number:
                into.Append(Number(number.Value));
                break;
            case FormulaText text:
                into.Append('"').Append(text.Value.Replace("\"", "\"\"")).Append('"');
                break;
            case FormulaBoolean boolean:
                into.Append(boolean.Value ? _dialect.TrueWord : _dialect.FalseWord);
                break;
            case FormulaError error:
                into.Append(SheetValue.CodeOf(error.Error));
                break;
            case FormulaName name:
                into.Append(name.Name);
                break;
            case FormulaCell cell:
                into.Append(cell.ToA1());
                break;
            case FormulaRange range:
                Range(range, into);
                break;
            case FormulaUnary unary:
                // A plus before a number is dropped, as Excel writes =+5 back as =5; before anything else it is kept.
                if (!(unary.Sign == FormulaOperator.Add && unary.Operand is FormulaNumber)) into.Append(Symbol(unary.Sign));
                Emit(unary.Operand, into);
                break;
            case FormulaPercent percent:
                Emit(percent.Operand, into);
                into.Append(percent.OperatorLead).Append('%');
                break;
            case FormulaGroup group:
                into.Append('(');
                Emit(group.Inner, into);
                into.Append(group.CloseLead).Append(')');
                break;
            case FormulaCall call:
                Call(call, into);
                break;
            case FormulaBinary binary:
                Binary(binary, into);
                break;
        }
    }

    private void Binary(FormulaBinary binary, StringBuilder into)
    {
        var spine = new List<FormulaBinary>();
        FormulaNode current = binary;
        while (current is FormulaBinary link)
        {
            spine.Add(link);
            current = link.Left;
        }
        Emit(current, into);
        for (var i = spine.Count - 1; i >= 0; i--)
        {
            var link = spine[i];
            into.Append(link.OperatorLead).Append(Symbol(link.Operator));
            Emit(link.Right, into);
        }
    }

    private void Call(FormulaCall call, StringBuilder into)
    {
        into.Append(_dialect.Shown(call.Name)).Append('(');
        if (call.Arguments.Count == 0) into.Append(call.CloseLead);
        for (var i = 0; i < call.Arguments.Count; i++)
        {
            Emit(call.Arguments[i], into);
            into.Append(call.Gaps[i]);
            if (i < call.Arguments.Count - 1) into.Append(_dialect.ListSeparator);
        }
        into.Append(')');
    }

    private static void Range(FormulaRange range, StringBuilder into)
    {
        var first = range.First;
        var last = range.Last;
        switch (range.Span)
        {
            case FormulaSpan.Columns:
                into.Append(first.ColAnchored ? "$" : "").Append(CellRef.ColumnName(first.Col)).Append(':')
                    .Append(last.ColAnchored ? "$" : "").Append(CellRef.ColumnName(last.Col));
                break;
            case FormulaSpan.Rows:
                into.Append(first.RowAnchored ? "$" : "").Append(first.Row + 1).Append(':')
                    .Append(last.RowAnchored ? "$" : "").Append(last.Row + 1);
                break;
            default:
                into.Append(first.ToA1()).Append(':').Append(last.ToA1());
                break;
        }
    }

    /// <summary>A number as Excel writes it in a formula, fifteen significant digits, with the dialect's decimal separator:
    /// written out from 1E-20 to below 1E+21, and with an exponent past them. The workbook Excel saved for the fixture
    /// writes <c>1E+20</c> as <c>100000000000000000000</c>, <c>123456789012345678</c> as <c>123456789012345000</c> and
    /// <c>0.0000000000001</c> written out, and keeps <c>1E+30</c> and <c>1E+300</c>; the small bound mirrors the large.</summary>
    private string Number(double value)
    {
        var written = value.ToString("G15", CultureInfo.InvariantCulture);
        var e = written.IndexOf('E');
        if (e >= 0)
        {
            var exponent = int.Parse(written.Substring(e + 1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
            if (exponent >= -20 && exponent <= 20) written = WrittenOut(written.Substring(0, e), exponent);
        }
        return _dialect.DecimalSeparator == "." ? written : written.Replace(".", _dialect.DecimalSeparator);
    }

    /// <summary>The mantissa G15 writes (<c>-1.5</c>, <c>1</c>) times ten to <paramref name="exponent"/>, with no exponent.</summary>
    private static string WrittenOut(string mantissa, int exponent)
    {
        var negative = mantissa.StartsWith('-');
        var digits = (negative ? mantissa.Substring(1) : mantissa).Replace(".", "");
        var point = 1 + exponent;
        var text = new StringBuilder();
        if (negative) text.Append('-');
        if (point <= 0)
        {
            text.Append("0.");
            for (var i = 0; i < -point; i++) text.Append('0');
            text.Append(digits);
        }
        else if (point >= digits.Length)
        {
            text.Append(digits);
            for (var i = digits.Length; i < point; i++) text.Append('0');
        }
        else
        {
            text.Append(digits.Substring(0, point)).Append('.').Append(digits.Substring(point));
        }
        return text.ToString();
    }

    private static string Symbol(FormulaOperator op)
    {
        switch (op)
        {
            case FormulaOperator.Add: return "+";
            case FormulaOperator.Subtract: return "-";
            case FormulaOperator.Multiply: return "*";
            case FormulaOperator.Divide: return "/";
            case FormulaOperator.Power: return "^";
            case FormulaOperator.Concat: return "&";
            case FormulaOperator.Equal: return "=";
            case FormulaOperator.NotEqual: return "<>";
            case FormulaOperator.Less: return "<";
            case FormulaOperator.Greater: return ">";
            case FormulaOperator.LessOrEqual: return "<=";
            case FormulaOperator.GreaterOrEqual: return ">=";
            case FormulaOperator.Range: return ":";
            default: return "";
        }
    }
}
