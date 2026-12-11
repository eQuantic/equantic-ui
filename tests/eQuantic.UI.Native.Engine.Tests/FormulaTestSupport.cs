using System.Globalization;
using System.Text;
using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What the formula tests share: a formula read and evaluated in a culture over a sheet's values, a catalog of the few
/// functions the grammar's scenarios call (the engine's own tiers arrive with its catalogue), and a tree written out in
/// full parentheses, which shows how a formula was read.
/// </summary>
internal sealed class FormulaTestSupport
{
    public SheetDocument Document { get; } = new(rows: 200, cols: 26);

    /// <summary>The few functions the scenarios call, written in C# as an app writes its own.</summary>
    public FormulaCatalog Catalog { get; } = FormulaCatalog.Empty
        .With(new FormulaFunction("SUM", [new FormulaParameter("number1"), new FormulaParameter("number2", Optional: true, Repeating: true)],
            args =>
            {
                var total = 0.0;
                for (var i = 0; i < args.Count; i++)
                    foreach (var number in args.Numbers(i)) total += number;
                return SheetValue.FromNumber(total);
            }))
        .With(new FormulaFunction("SQRT", [new FormulaParameter("number")],
            args => args.Number(0) < 0 ? SheetValue.FromError(SheetError.Number) : SheetValue.FromNumber(Math.Sqrt(args.Number(0)))))
        .With(new FormulaFunction("NA", [], _ => SheetValue.FromError(SheetError.NotAvailable)))
        .With(new FormulaFunction("DATE", [new FormulaParameter("year"), new FormulaParameter("month"), new FormulaParameter("day")],
            args => SheetValue.FromDate(new DateTime((int)args.Number(0), (int)args.Number(1), (int)args.Number(2)))))
        .With(new FormulaFunction("IFERROR", [new FormulaParameter("value"), new FormulaParameter("value_if_error")],
            args => args.Value(0).Kind == SheetValueKind.Error ? args.Value(1) : args.Value(0)))
        .With(new FormulaFunction("COUNT", [new FormulaParameter("value1"), new FormulaParameter("value2", Optional: true, Repeating: true)],
            args =>
            {
                var count = 0;
                for (var i = 0; i < args.Count; i++)
                    foreach (var value in args.Values(i))
                        if (value.Kind == SheetValueKind.Number || value.Kind == SheetValueKind.Date) count++;
                return SheetValue.FromNumber(count);
            }));

    public static FormulaNode Parse(string text, FormulaDialect? dialect = null)
    {
        var read = new FormulaParser(text, dialect ?? FormulaDialect.Excel).Parse();
        if (read.Root is null) throw new InvalidOperationException(text + " did not read: " + read.Problem);
        return read.Root;
    }

    public static SheetEntryProblem Problem(string text, FormulaDialect? dialect = null) =>
        new FormulaParser(text, dialect ?? FormulaDialect.Excel).Parse().Problem;

    /// <summary>The formula as the engine writes it back, in Excel's own form.</summary>
    public static string Normalised(string text) => new FormulaWriter(FormulaDialect.Excel).Write(Parse(text));

    /// <summary>The value of <paramref name="text"/> written at <paramref name="at"/> of this sheet, in the culture.</summary>
    public SheetValue Evaluate(string text, string culture = "en-US", string at = "Z100")
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            return new FormulaEvaluator(Document, Catalog).Evaluate(Parse(text), CellRef.ParseA1(at)!.Value);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    /// <summary>Puts inputs into cells, read in the culture, as an app loads a sheet.</summary>
    public FormulaTestSupport Has(string culture, params (string Cell, string Input)[] cells)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            foreach (var (cell, input) in cells) Document.SetCell(CellRef.ParseA1(cell)!.Value, input);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
        return this;
    }

    public FormulaTestSupport Has(params (string Cell, string Input)[] cells) => Has("en-US", cells);

    /// <summary>A tree written with every operation in parentheses: <c>=1+2*3</c> is <c>(1+(2*3))</c>.</summary>
    public static string Shape(FormulaNode node)
    {
        switch (node)
        {
            case FormulaNumber number: return number.Value.ToString(CultureInfo.InvariantCulture);
            case FormulaBinary binary:
                return "(" + Shape(binary.Left) + Symbol(binary.Operator) + Shape(binary.Right) + ")";
            case FormulaUnary unary: return "(" + Symbol(unary.Sign) + "u " + Shape(unary.Operand) + ")";
            case FormulaPercent percent: return "(" + Shape(percent.Operand) + "%)";
            case FormulaGroup group: return "[" + Shape(group.Inner) + "]";
            case FormulaCell cell: return cell.ToA1();
            default: return node.GetType().Name;
        }
    }

    public static string Symbol(FormulaOperator op) => op switch
    {
        FormulaOperator.Add => "+",
        FormulaOperator.Subtract => "-",
        FormulaOperator.Multiply => "*",
        FormulaOperator.Divide => "/",
        FormulaOperator.Power => "^",
        FormulaOperator.Concat => "&",
        FormulaOperator.Equal => "=",
        FormulaOperator.NotEqual => "<>",
        FormulaOperator.Less => "<",
        FormulaOperator.Greater => ">",
        FormulaOperator.LessOrEqual => "<=",
        FormulaOperator.GreaterOrEqual => ">=",
        _ => "_",
    };
}
