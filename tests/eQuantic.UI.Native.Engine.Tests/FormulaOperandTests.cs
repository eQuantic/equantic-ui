using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What a function may answer and read (#2212): a reference as well as a value, its cells followed where something
/// recalculates them, each argument evaluated only when it is read, the step's clock and dice, and every cell read
/// asked of the step first.
/// </summary>
public class FormulaOperandTests
{
    private int _counted;

    private static CellRef At(string a1) => CellRef.ParseA1(a1)!.Value;

    private static SheetValue Number(double number) => SheetValue.FromNumber(number);

    private static SheetValue Text(string text) => SheetValue.FromText(text);

    private static SheetValue Error(SheetError error) => SheetValue.FromError(error);

    private static FormulaOperand Z9 => FormulaOperand.FromReference(new SheetRange(At("Z9")));

    /// <summary>A method, which answers an operand by its own return type.</summary>
    private static FormulaOperand LastOf(FormulaArguments args)
    {
        if (args.Reference(0) is not { } cells) return Error(SheetError.Value);
        return FormulaOperand.FromReference(new SheetRange(new CellRef(cells.BottomRow, cells.RightCol)));
    }

    private FormulaCatalog Catalog() => FormulaCatalog.Standard
        .With(new FormulaFunction("LASTOF", [new FormulaParameter("reference")], LastOf))
        .With(new FormulaFunction("Z9OF", [], _ => Z9))
        .With(new FormulaFunction("ANYWHERE", [], _ => Z9, Volatile: true))
        .With(new FormulaFunction("SAME", [new FormulaParameter("reference", Reading: FormulaReading.Reference)], args => args.Argument(0)))
        .With(new FormulaFunction("COUNTED", [], _ => Number(++_counted)))
        .With(new FormulaFunction("MISSING", [new FormulaParameter("x"), new FormulaParameter("y", Optional: true)],
            args => Text((args.IsMissing(0) ? "left out" : "there") + "," + (args.IsMissing(1) ? "left out" : "there"))))
        .With(new FormulaFunction("CLOCK", [], args => SheetValue.FromDate(args.Now), Volatile: true))
        .With(new FormulaFunction("DICE", [], args => Number(args.NextRandom()), Volatile: true));

    private SheetValue Evaluate(FormulaTestSupport sheet, string formula, string at = "Z100", FormulaStep? step = null) =>
        new FormulaEvaluator(sheet.Document, Catalog()).Evaluate(FormulaTestSupport.Parse(formula), At(at), step ?? FormulaTestSupport.Step());

    [Fact]
    public void AnAppsFunction_AnswersAReference_AndItsCellFollowsIt()
    {
        var document = new SheetDocument(50, 26) { Calculator = new FormulaCalculator(Catalog()) };
        document.SetCell(At("C1"), "1");
        document.SetCell(At("D1"), "2");
        document.SetCell(At("E1"), "3");

        document.SetCell(At("B1"), "=SUM(LASTOF(C1:E1),10)");
        document.GetValue(At("B1")).Should().Be(Number(13));

        document.SetCell(At("E1"), "5");
        document.GetValue(At("B1")).Should().Be(Number(15));
    }

    [Fact]
    public void AReferenceNoArgumentNames_IsRef_UnlessTheFunctionIsVolatile()
    {
        var sheet = new FormulaTestSupport().Has(("Z9", "4"));

        Evaluate(sheet, "=Z9OF()").Should().Be(Error(SheetError.Reference), "nothing would recalculate Z9's reader");
        Evaluate(sheet, "=ANYWHERE()+1").Should().Be(Number(5), "a volatile function's cell is computed in every step");
        Evaluate(sheet, "=SAME(Z9)").Should().Be(Error(SheetError.Reference), "a Reference argument's cells are not followed");
        Evaluate(sheet, "=SUM(LASTOF(Y9:Z9))").Should().Be(Number(4), "the cells lie inside what an argument names");
    }

    [Theory]
    [InlineData("=IF(TRUE,1,COUNTED())", 1)]
    [InlineData("=IF(FALSE,COUNTED(),3)", 3)]
    [InlineData("=IFERROR(2,COUNTED())", 2)]
    [InlineData("=IFNA(2,COUNTED())", 2)]
    [InlineData("=SUM(IF(TRUE,1,COUNTED()))", 1)]
    public void ABranchNotTaken_IsNeverEvaluated(string formula, double expected)
    {
        Evaluate(new FormulaTestSupport(), formula).Should().Be(Number(expected));

        _counted.Should().Be(0);
    }

    [Fact]
    public void IfAnswersWhatItsBranchIs_AReferenceStayingOne()
    {
        var sheet = new FormulaTestSupport().Has(("A1", "1"), ("A2", "2"), ("A3", "3"));

        Evaluate(sheet, "=SUM(IF(TRUE,A1:A3))", "C1").Should().Be(Number(6));
        Evaluate(sheet, "=SUM(IF(FALSE,0,A1:A3))", "C1").Should().Be(Number(6));
        Evaluate(sheet, "=IF(TRUE,A1:A3)", "C2").Should().Be(Number(2), "at the top, a column meets the formula's own row");
        Evaluate(sheet, "=ISBLANK(IF(TRUE,B1))", "C1").Should().Be(SheetValue.FromBoolean(true));
        Evaluate(sheet, "=IF(TRUE,B1)", "C1").Should().Be(Number(0), "a formula that answers an empty cell shows 0");
    }

    [Theory]
    [InlineData("=MISSING(,)", "left out,left out")]
    [InlineData("=MISSING(A9)", "there,left out")]
    [InlineData("=MISSING(1,)", "there,left out")]
    [InlineData("=MISSING(,1)", "left out,there")]
    public void AnArgumentLeftOut_IsMissing_WhichAnEmptyCellIsNot(string formula, string expected) =>
        Evaluate(new FormulaTestSupport(), formula).Should().Be(Text(expected));

    [Fact]
    public void AFunction_ReadsTheStepsClockAndDice()
    {
        var sheet = new FormulaTestSupport();
        var step = FormulaTestSupport.Step(new DateTime(2024, 1, 31, 12, 0, 0), 0.25, 0.75);

        Evaluate(sheet, "=CLOCK()", step: step).Should().Be(SheetValue.FromSerial(45322.5));
        Evaluate(sheet, "=DICE()+DICE()*10", step: step).Should().Be(Number(7.75));
    }

    [Fact]
    public void ParametersThatRepeatTogether_AreReadInTurn()
    {
        var sumifs = new FormulaFunction("PAIRS",
        [
            new FormulaParameter("sum_range", Reading: FormulaReading.Values),
            new FormulaParameter("range1", Reading: FormulaReading.Values),
            new FormulaParameter("criteria1"),
            new FormulaParameter("range2", Optional: true, Repeating: true, Reading: FormulaReading.Values),
            new FormulaParameter("criteria2", Optional: true, Repeating: true),
        ], _ => SheetValue.Empty);

        Enumerable.Range(0, 9).Select(sumifs.ReadingOf).Should().Equal(
            FormulaReading.Values, FormulaReading.Values, FormulaReading.Value,
            FormulaReading.Values, FormulaReading.Value,
            FormulaReading.Values, FormulaReading.Value,
            FormulaReading.Values, FormulaReading.Value);
        FormulaCatalog.Standard.Find("SUM")!.ReadingOf(7).Should().Be(FormulaReading.Values);
    }

    [Theory]
    [InlineData("=C1+1", "A1")]
    [InlineData("=SUM(B1:D1)", "A1")]
    [InlineData("=SUM(B1:D1*2)", "A1")]
    [InlineData("=C1:C3", "A1")]
    [InlineData("=SUM(LASTOF(B1:C1))", "A1")]
    public void EveryReadOfACell_IsAskedOfTheStepFirst(string formula, string at)
    {
        var sheet = new FormulaTestSupport().Has(("C1", "7"));
        var owed = At("C1");
        var step = FormulaTestSupport.Step();
        step.Owed = cells => cells.Contains(owed) ? new List<CellRef> { owed } : new List<CellRef>();

        Evaluate(sheet, formula, at, step);

        step.Awaited.Should().Contain(owed, formula + " reads C1");
    }

    [Fact]
    public void AnEvaluationBeginsAwaitingNothing()
    {
        var sheet = new FormulaTestSupport().Has(("C1", "7"));
        var step = FormulaTestSupport.Step();
        step.Owed = cells => cells.Contains(At("C1")) ? new List<CellRef> { At("C1") } : new List<CellRef>();
        var evaluator = new FormulaEvaluator(sheet.Document, Catalog());

        evaluator.Evaluate(FormulaTestSupport.Parse("=C1"), At("A1"), step);
        evaluator.Evaluate(FormulaTestSupport.Parse("=D1"), At("A2"), step);

        step.Awaited.Should().BeEmpty("the second formula reads nothing owed");
    }
}
