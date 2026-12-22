using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The first tier of the catalogue computes as Excel does (#989, 7b): each function over values written in the call,
/// over a range, with the errors it propagates and the arity it refuses. The numbers are Excel's, which the
/// fixture (<c>formulas.fixture.tsv</c>) holds beside the formulas Excel saved; where .NET decides an answer
/// (<c>MOD</c>, <c>ROUND</c>) the Excel value is the one stated, and the test says how .NET's own answer differs.
/// </summary>
public class FormulaFunctionsTests
{
    private static SheetValue Number(double number) => SheetValue.FromNumber(number);

    private static SheetValue Error(SheetError error) => SheetValue.FromError(error);

    /// <summary>The value an expectation written in an attribute stands for: a double, a boolean, an error's code or a text.</summary>
    private static SheetValue Is(object expected) => expected switch
    {
        double number => Number(number),
        bool truth => SheetValue.FromBoolean(truth),
        string code when SheetValue.ErrorOf(code) != SheetError.None => Error(SheetValue.ErrorOf(code)),
        string text => SheetValue.FromText(text),
        _ => throw new ArgumentException("An expectation is a number, a boolean, an error or a text."),
    };

    [Theory]
    [InlineData("=ROUND(2.5,0)", 3d)]
    [InlineData("=ROUND(-2.5,0)", -3d)]
    [InlineData("=ROUND(2.675,2)", 2.68d)]
    [InlineData("=ROUND(1.005,2)", 1.01d)]
    [InlineData("=ROUND(-1.005,2)", -1.01d)]
    [InlineData("=ROUND(0.285,2)", 0.29d)]
    [InlineData("=ROUND(1234.5678,1)", 1234.6d)]
    [InlineData("=ROUND(1234.5678,-2)", 1200d)]
    [InlineData("=ROUND(5,-1)", 10d)]
    [InlineData("=ROUND(-5,-1)", -10d)]
    [InlineData("=ROUND(1.55,1.9)", 1.6d)]
    [InlineData("=ROUND(3.14159,3)", 3.142d)]
    [InlineData("=ROUND(0.1+0.2,20)", 0.3d)]
    [InlineData("=ROUND(1E+30,0)", 1E+30d)]
    [InlineData("=ROUND(123456789012345678,-3)", 123456789012345000d)]
    [InlineData("=ROUND(0,2)", 0d)]
    [InlineData("=ROUND(\"x\",2)", "#VALUE!")]
    [InlineData("=ROUND(1,\"x\")", "#VALUE!")]
    [InlineData("=ROUND(2.5)", "#VALUE!")]
    public void Round_RoundsTheFifteenDigitsItShows_AwayFromZero(string formula, object expected) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(Is(expected));

    [Theory]
    [InlineData("=ROUNDUP(3.2,0)", 4d)]
    [InlineData("=ROUNDUP(-3.2,0)", -4d)]
    [InlineData("=ROUNDUP(3.14159,2)", 3.15d)]
    [InlineData("=ROUNDUP(76.9,0)", 77d)]
    [InlineData("=ROUNDUP(31415.92654,-2)", 31500d)]
    [InlineData("=ROUNDUP(3,2)", 3d)]
    [InlineData("=ROUNDUP(1.0000000000000002,1)", 1d)]
    [InlineData("=ROUNDDOWN(3.7,0)", 3d)]
    [InlineData("=ROUNDDOWN(-3.7,0)", -3d)]
    [InlineData("=ROUNDDOWN(3.14159,3)", 3.141d)]
    [InlineData("=ROUNDDOWN(-3.14159,1)", -3.1d)]
    [InlineData("=ROUNDDOWN(31415.92654,-2)", 31400d)]
    [InlineData("=ROUNDDOWN(2.9999999999999996,0)", 2d)]
    public void RoundUp_AndRoundDown_GoAwayFromAndTowardZero(string formula, object expected) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(Is(expected));

    [Theory]
    [InlineData("=MOD(-3,2)", 1d)]
    [InlineData("=MOD(3,-2)", -1d)]
    [InlineData("=MOD(3,2)", 1d)]
    [InlineData("=MOD(-1,3)", 2d)]
    [InlineData("=MOD(2.5,1)", 0.5d)]
    [InlineData("=MOD(5,0)", "#DIV/0!")]
    [InlineData("=INT(-2.5)", -3d)]
    [InlineData("=INT(2.5)", 2d)]
    [InlineData("=INT(-0.5)", -1d)]
    [InlineData("=INT(0.29*100)", 29d)]
    [InlineData("=INT((0.1+0.7)*10)", 8d)]
    [InlineData("=INT(-0.29*100)", -29d)]
    [InlineData("=INT(-0.0000000000001)", -1d)]
    [InlineData("=TRUNC(0.29*100)", 29d)]
    [InlineData("=TRUNC(-0.29*100)", -29d)]
    [InlineData("=TRUNC(1E+20)", 1E+20d)]
    [InlineData("=TRUNC(-2.5)", -2d)]
    [InlineData("=TRUNC(8.9)", 8d)]
    [InlineData("=TRUNC(-8.9)", -8d)]
    [InlineData("=TRUNC(3.14159,2)", 3.14d)]
    [InlineData("=TRUNC(-3.14159,3)", -3.141d)]
    [InlineData("=TRUNC(1234,-2)", 1200d)]
    [InlineData("=TRUNC(2.5,)", 2d)]
    [InlineData("=ABS(-2.5)", 2.5d)]
    [InlineData("=ABS(\"x\")", "#VALUE!")]
    [InlineData("=SIGN(-3)", -1d)]
    [InlineData("=SIGN(0)", 0d)]
    [InlineData("=SIGN(7)", 1d)]
    [InlineData("=SQRT(16)", 4d)]
    [InlineData("=SQRT(-1)", "#NUM!")]
    [InlineData("=POWER(2,10)", 1024d)]
    [InlineData("=POWER(4,0.5)", 2d)]
    [InlineData("=POWER(0,0)", "#NUM!")]
    [InlineData("=POWER(0,-1)", "#DIV/0!")]
    [InlineData("=POWER(-8,1/3)", -1.9999999999999998d)]
    [InlineData("=POWER(-8,2/3)", "#NUM!")]
    [InlineData("=POWER(10,400)", "#NUM!")]
    [InlineData("=PI()", Math.PI)]
    [InlineData("=PI(1)", "#VALUE!")]
    public void TheMathFunctions_AnswerAsExcelDoes(string formula, object expected) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(Is(expected));

    [Fact]
    public void CSharpsRemainder_IsNotMod()
    {
        // .NET's % takes the dividend's sign: -3 % 2 is -1, where Excel's MOD(-3,2) is 1.
        (-3 % 2).Should().Be(-1);
        new FormulaTestSupport().Evaluate("=MOD(-3,2)").Should().Be(Number(1));
    }

    [Fact]
    public void ThePowerOperator_AndPower_AreOneRule()
    {
        var sheet = new FormulaTestSupport();

        foreach (var (x, y) in new[] { ("0", "0"), ("0", "-1"), ("-8", "1/3"), ("2", "10"), ("10", "400"), ("-2", "3") })
            sheet.Evaluate($"=({x})^({y})").Should().Be(sheet.Evaluate($"=POWER({x},{y})"), $"{x} to {y}");
    }

    [Fact]
    public void ANumberAFunctionAnswersThatIsNoFiniteNumber_IsNum()
    {
        var sheet = new FormulaTestSupport();
        var catalog = sheet.Catalog
            .With(new FormulaFunction("BROKEN", [], _ => SheetValue.FromNumber(double.NaN)))
            .With(new FormulaFunction("HUGE", [], _ => SheetValue.FromNumber(double.PositiveInfinity)))
            .With(new FormulaFunction("NEGATIVEZERO", [], _ => SheetValue.FromNumber(-0.0)));
        var evaluator = new FormulaEvaluator(sheet.Document, catalog);

        evaluator.Evaluate(FormulaTestSupport.Parse("=BROKEN()"), new CellRef(0, 0), FormulaTestSupport.Step()).Should().Be(Error(SheetError.Number));
        evaluator.Evaluate(FormulaTestSupport.Parse("=HUGE()"), new CellRef(0, 0), FormulaTestSupport.Step()).Should().Be(Error(SheetError.Number));
        double.IsNegative(evaluator.Evaluate(FormulaTestSupport.Parse("=NEGATIVEZERO()"), new CellRef(0, 0), FormulaTestSupport.Step()).Number)
            .Should().BeFalse("zero has no sign");
    }

    [Fact]
    public void Aggregates_OverARange_AsExcelAnswers()
    {
        var sheet = new FormulaTestSupport().Has(("A1", "1"), ("A2", "x"), ("A3", "TRUE"));

        sheet.Evaluate("=SUM(A1:A3)", at: "B1").Should().Be(Number(1));
        sheet.Evaluate("=COUNT(A1:A3)", at: "B1").Should().Be(Number(1));
        sheet.Evaluate("=COUNTA(A1:A3)", at: "B1").Should().Be(Number(3));
        sheet.Evaluate("=SUM(1,\"2\",TRUE)", at: "B1").Should().Be(Number(4));
        sheet.Evaluate("=AVERAGE(A2:A3)", at: "B1").Should().Be(Error(SheetError.DivideByZero));
        sheet.Evaluate("=AVERAGE(A1:A3)", at: "B1").Should().Be(Number(1));
        sheet.Evaluate("=PRODUCT(A1:A3,5)", at: "B1").Should().Be(Number(5));
        sheet.Evaluate("=MAX(A1:A3)", at: "B1").Should().Be(Number(1));
        sheet.Evaluate("=MIN(A1:A3,-4)", at: "B1").Should().Be(Number(-4));
    }

    [Theory]
    [InlineData("=SUM(1,2,3)", 6d)]
    [InlineData("=SUM(1,,2)", 3d)]
    [InlineData("=SUM(\"x\")", "#VALUE!")]
    [InlineData("=SUM(1,NA(),1/0)", "#N/A")]
    [InlineData("=SUM()", "#VALUE!")]
    [InlineData("=PRODUCT(2,3,4)", 24d)]
    [InlineData("=PRODUCT(A1:A3)", 0d)]
    [InlineData("=AVERAGE(1,2,6)", 3d)]
    [InlineData("=AVERAGE()", "#VALUE!")]
    [InlineData("=MIN(3,1,2)", 1d)]
    [InlineData("=MAX(3,1,2)", 3d)]
    [InlineData("=MIN(A1:A3)", 0d)]
    [InlineData("=MAX(A1:A3)", 0d)]
    [InlineData("=MAX(-5,\"-2\",TRUE)", 1d)]
    [InlineData("=COUNT(1,\"2\",\"x\",TRUE)", 3d)]
    [InlineData("=COUNT(NA(),1/0)", 0d)]
    [InlineData("=COUNT(A1:A3)", 0d)]
    [InlineData("=COUNTA(1,\"\",NA())", 3d)]
    [InlineData("=COUNTA(A1:A3)", 0d)]
    [InlineData("=COUNTBLANK(A1:A3)", 3d)]
    [InlineData("=COUNTBLANK(5)", "#VALUE!")]
    public void TheStatisticsFunctions_OverValuesAndEmptyCells(string formula, object expected) =>
        new FormulaTestSupport().Evaluate(formula, at: "C1").Should().Be(Is(expected));

    [Fact]
    public void CountBlank_CountsTheCellsOfARangeThatHoldNothing()
    {
        var sheet = new FormulaTestSupport().Has(("A1", "1"), ("A3", "x"), ("A5", "TRUE"));

        sheet.Evaluate("=COUNTBLANK(A1:A5)", at: "B1").Should().Be(Number(2));
        sheet.Evaluate("=COUNTBLANK(A1:B5)", at: "C1").Should().Be(Number(7));
        sheet.Evaluate("=COUNTBLANK(A:A)", at: "C1").Should().Be(Number(1_048_573));
        sheet.Evaluate("=COUNTA(A:A)", at: "C1").Should().Be(Number(3));
    }

    [Theory]
    [InlineData("=IF(FALSE,1)", false)]
    [InlineData("=IF(TRUE,1,2)", 1d)]
    [InlineData("=IF(FALSE,1,2)", 2d)]
    [InlineData("=IF(1,\"yes\",\"no\")", "yes")]
    [InlineData("=IF(0,\"yes\",\"no\")", "no")]
    [InlineData("=IF(\"TRUE\",1,2)", 1d)]
    [InlineData("=IF(\"x\",1,2)", "#VALUE!")]
    [InlineData("=IF(TRUE,1,1/0)", 1d)]
    [InlineData("=IF(FALSE,1/0,2)", 2d)]
    [InlineData("=IF(TRUE,1/0,2)", "#DIV/0!")]
    [InlineData("=IF(1/0,1,2)", "#DIV/0!")]
    [InlineData("=IF(FALSE,1,)", 0d)]
    [InlineData("=IF(TRUE)", "#VALUE!")]
    [InlineData("=AND(TRUE,1)", true)]
    [InlineData("=AND(TRUE,0)", false)]
    [InlineData("=AND(TRUE,\"TRUE\")", true)]
    [InlineData("=AND(\"x\")", "#VALUE!")]
    [InlineData("=AND(A1:A3)", "#VALUE!")]
    [InlineData("=OR(FALSE,0)", false)]
    [InlineData("=OR(FALSE,2)", true)]
    [InlineData("=OR(FALSE,1/0)", "#DIV/0!")]
    [InlineData("=NOT(TRUE)", false)]
    [InlineData("=NOT(0)", true)]
    [InlineData("=NOT(\"x\")", "#VALUE!")]
    [InlineData("=IFERROR(1/0,\"none\")", "none")]
    [InlineData("=IFERROR(5,1)", 5d)]
    [InlineData("=IFERROR(NA(),)", 0d)]
    [InlineData("=IFNA(NA(),\"x\")", "x")]
    [InlineData("=IFNA(1/0,\"x\")", "#DIV/0!")]
    [InlineData("=IFNA(7,\"x\")", 7d)]
    [InlineData("=TRUE()", true)]
    [InlineData("=FALSE()", false)]
    [InlineData("=TRUE", true)]
    public void TheLogicFunctions_AnswerAsExcelDoes(string formula, object expected) =>
        new FormulaTestSupport().Evaluate(formula, at: "C1").Should().Be(Is(expected));

    [Fact]
    public void AndAndOr_ReadARangesLogicals_AndSkipItsTexts()
    {
        var sheet = new FormulaTestSupport().Has(("A1", "TRUE"), ("A2", "x"), ("A3", "5"), ("B1", "TRUE"), ("B2", "0"), ("B3", "x"));

        sheet.Evaluate("=AND(A1:A3)", at: "C1").Should().Be(SheetValue.FromBoolean(true));
        sheet.Evaluate("=AND(B1:B3)", at: "C1").Should().Be(SheetValue.FromBoolean(false));
        sheet.Evaluate("=OR(B1:B3)", at: "C1").Should().Be(SheetValue.FromBoolean(true));
        sheet.Evaluate("=OR(A2,B3)", at: "C1").Should().Be(Error(SheetError.Value), "a text and no logical at all");
        sheet.Evaluate("=AND(A1:A3,\"x\")", at: "C1").Should().Be(Error(SheetError.Value), "written in the call, a text is no truth");
    }

    [Theory]
    [InlineData("=LEN(\"héllo\")", 5d)]
    [InlineData("=LEN(\"\")", 0d)]
    [InlineData("=LEN(12.5)", 4d)]
    [InlineData("=LEN(TRUE)", 4d)]
    [InlineData("=LEN(\"😀\")", 2d)]
    [InlineData("=LEN(NA())", "#N/A")]
    [InlineData("=LEFT(\"Excel\",2)", "Ex")]
    [InlineData("=LEFT(\"abc\")", "a")]
    [InlineData("=LEFT(\"abc\",10)", "abc")]
    [InlineData("=LEFT(\"abc\",0)", "")]
    [InlineData("=LEFT(\"abc\",)", "")]
    [InlineData("=LEFT(\"abc\",1.9)", "a")]
    [InlineData("=LEFT(\"abc\",-1)", "#VALUE!")]
    [InlineData("=LEFT(\"abc\",1E+300)", "#VALUE!")]
    [InlineData("=LEFT(\"abc\",2147483647)", "abc")]
    [InlineData("=LEFT(\"abc\",2147483648)", "#VALUE!")]
    [InlineData("=RIGHT(\"Excel\",3)", "cel")]
    [InlineData("=RIGHT(\"abc\")", "c")]
    [InlineData("=RIGHT(\"abc\",10)", "abc")]
    [InlineData("=RIGHT(\"abc\",0)", "")]
    [InlineData("=RIGHT(\"abc\",-1)", "#VALUE!")]
    [InlineData("=RIGHT(\"abc\",1E+300)", "#VALUE!")]
    [InlineData("=RIGHT(\"abc\",2147483647)", "abc")]
    [InlineData("=MID(\"Excel\",2,3)", "xce")]
    [InlineData("=MID(\"abc\",2,100)", "bc")]
    [InlineData("=MID(\"abc\",3.5,1)", "c")]
    [InlineData("=MID(\"abc\",4,1)", "")]
    [InlineData("=MID(\"abc\",1E+300,1)", "#VALUE!")]
    [InlineData("=MID(\"abc\",1,1E+300)", "#VALUE!")]
    [InlineData("=MID(\"abc\",-1E+300,1)", "#VALUE!")]
    [InlineData("=MID(\"abc\",2147483647,1)", "")]
    [InlineData("=MID(\"abc\",2147483648,1)", "#VALUE!")]
    [InlineData("=MID(\"abc\",0,1)", "#VALUE!")]
    [InlineData("=MID(\"abc\",1,-1)", "#VALUE!")]
    [InlineData("=UPPER(\"héllo\")", "HÉLLO")]
    [InlineData("=LOWER(\"ÀB\")", "àb")]
    [InlineData("=LOWER(\"İ\")", "i")]
    [InlineData("=LOWER(\"İSTANBUL\")", "istanbul")]
    [InlineData("=UPPER(1.5)", "1.5")]
    [InlineData("=TRIM(\"  a   b \")", "a b")]
    [InlineData("=TRIM(\"a b\")", "a b")]
    [InlineData("=TRIM(\"   \")", "")]
    [InlineData("=CONCAT(\"a\",1,TRUE)", "a1TRUE")]
    [InlineData("=CONCAT(\"a\",,\"b\")", "ab")]
    [InlineData("=CONCATENATE(\"a\",1,TRUE)", "a1TRUE")]
    [InlineData("=CONCATENATE(\"a\",NA())", "#N/A")]
    public void TheTextFunctions_AnswerAsExcelDoes(string formula, object expected) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(Is(expected));

    [Fact]
    public void Concat_JoinsARangesCells_AndConcatenateReadsOnlyOne()
    {
        var sheet = new FormulaTestSupport().Has(("A1", "1"), ("A2", "x"), ("A3", "TRUE"), ("B2", "b"));

        sheet.Evaluate("=CONCAT(A1:A3)", at: "C1").Should().Be(SheetValue.FromText("1xTRUE"));
        sheet.Evaluate("=CONCAT(A1:B3)", at: "C1").Should().Be(SheetValue.FromText("1xbTRUE"), "row by row, the empty cells nothing");
        sheet.Evaluate("=CONCATENATE(A1:A3)", at: "C2").Should().Be(SheetValue.FromText("x"), "the cell of the formula's own row");
        sheet.Evaluate("=CONCATENATE(A1:A3)", at: "C7").Should().Be(Error(SheetError.Value));
    }

    [Fact]
    public void Text_ReadsANumberAsTheCultureWritesIt()
    {
        var sheet = new FormulaTestSupport();

        sheet.Evaluate("=CONCAT(1.5,\"x\")", "pt-BR").Should().Be(SheetValue.FromText("1,5x"));
        sheet.Evaluate("=CONCAT(1.5,\"x\")", "en-US").Should().Be(SheetValue.FromText("1.5x"));
        sheet.Evaluate("=LEN(1.5)", "de-DE").Should().Be(Number(3));
        sheet.Evaluate("=ROUND(\"2,675\",2)", "pt-BR").Should().Be(Number(2.68), "the text is read in the culture");
        sheet.Evaluate("=SUM(\"1,5\",1)", "pt-BR").Should().Be(Number(2.5));
    }

    [Theory]
    [InlineData("=ISBLANK(A1)", true)]
    [InlineData("=ISBLANK(A2)", false)]
    [InlineData("=ISBLANK(\"\")", false)]
    [InlineData("=ISNUMBER(A2)", true)]
    [InlineData("=ISNUMBER(\"1\")", false)]
    [InlineData("=ISNUMBER(A3)", false)]
    [InlineData("=ISNUMBER(TRUE)", false)]
    [InlineData("=ISTEXT(A3)", true)]
    [InlineData("=ISTEXT(A2)", false)]
    [InlineData("=ISTEXT(\"\")", true)]
    [InlineData("=ISERROR(A4)", true)]
    [InlineData("=ISERROR(A2)", false)]
    [InlineData("=ISERROR(1/0)", true)]
    [InlineData("=ISERROR(NA())", true)]
    [InlineData("=ISNA(NA())", true)]
    [InlineData("=ISNA(1/0)", false)]
    [InlineData("=ISNA(A4)", true)]
    [InlineData("=NA()", "#N/A")]
    public void TheInformationFunctions_ReadTheErrorAsAValue(string formula, object expected) =>
        new FormulaTestSupport().Has(("A2", "5"), ("A3", "x"), ("A4", "#N/A")).Evaluate(formula, at: "C1").Should().Be(Is(expected));

    [Fact]
    public void AnArgumentThatIsAnError_IsTheFunctionsResult_WhateverItAnswers()
    {
        var sheet = new FormulaTestSupport().Has(("A1", "#DIV/0!"));

        sheet.Evaluate("=LEN(A1)", at: "B1").Should().Be(Error(SheetError.DivideByZero));
        sheet.Evaluate("=ROUND(A1,2)", at: "B1").Should().Be(Error(SheetError.DivideByZero));
        sheet.Evaluate("=UPPER(NA())", at: "B1").Should().Be(Error(SheetError.NotAvailable));
        sheet.Evaluate("=ROUND(NA(),A1)", at: "B1").Should().Be(Error(SheetError.NotAvailable), "the first, left to right");
        sheet.Evaluate("=MID(\"abc\",A1,NA())", at: "B1").Should().Be(Error(SheetError.DivideByZero));
    }
}
