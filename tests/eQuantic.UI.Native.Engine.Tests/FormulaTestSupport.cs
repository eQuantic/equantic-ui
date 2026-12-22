using System.Globalization;
using System.Text;
using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What the formula tests share: a formula read and evaluated in a culture over a sheet's values, the engine's own
/// catalogue, and a tree written out in full parentheses, which shows how a formula was read.
/// </summary>
internal sealed class FormulaTestSupport
{
    public SheetDocument Document { get; } = new(rows: 200, cols: 26);

    /// <summary>The catalogue an app gets, and <c>DATE</c>, which is the dates' tier (7f) and not written yet: the value
    /// scenarios need a date to add to, and this one is the .NET constructor, as the serial 45322 shows.</summary>
    public FormulaCatalog Catalog { get; } = FormulaCatalog.Standard
        .With(new FormulaFunction("DATE", [new FormulaParameter("year"), new FormulaParameter("month"), new FormulaParameter("day")],
            args => SheetValue.FromDate(new DateTime((int)args.Number(0), (int)args.Number(1), (int)args.Number(2)))));

    /// <summary>One recalculation as a test gives it: the clock and the dice it names, or a fixed moment and zeros.</summary>
    public static FormulaStep Step(DateTime? now = null, params double[] dice)
    {
        var next = 0;
        return new FormulaStep(() => now ?? new DateTime(2024, 1, 31, 12, 0, 0), () => next < dice.Length ? dice[next++] : 0);
    }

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
            return new FormulaEvaluator(Document, Catalog).Evaluate(Parse(text), CellRef.ParseA1(at)!.Value, Step());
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
