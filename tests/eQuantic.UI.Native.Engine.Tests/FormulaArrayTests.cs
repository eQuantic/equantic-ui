using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// An argument that reads many values is computed cell by cell (#2212): operators and functions of one value over a
/// range, a single row, column or value repeating along the other's, <c>#N/A</c> past the shorter, and a whole column
/// costing what the sheet holds. Elsewhere a range is still the cell of the formula's own row or column.
/// </summary>
public class FormulaArrayTests
{
    private static SheetValue Number(double number) => SheetValue.FromNumber(number);

    private static SheetValue Error(SheetError error) => SheetValue.FromError(error);

    private static FormulaTestSupport Sheet() => new FormulaTestSupport().Has(
        ("A1", "a"), ("A2", "b"), ("A3", "a"), ("B1", "1"), ("B2", "2"), ("B3", "3"), ("C1", "1"), ("D1", "1"), ("E1", "1"));

    [Theory]
    [InlineData("=SUM((A1:A3=\"a\")*B1:B3)", 4)]
    [InlineData("=SUM(--(A1:A3=\"a\"))", 2)]
    [InlineData("=SUM(IF(A1:A3=\"a\",B1:B3))", 4)]
    [InlineData("=SUM(IF(A1:A3=\"a\",B1:B3,10))", 14)]
    [InlineData("=SUM(LEN(A1:A3))", 3)]
    [InlineData("=SUM(ABS(-B1:B3))", 6)]
    [InlineData("=SUM(ROUND(B1:B3/2,0))", 4)]
    [InlineData("=MAX(B1:B3*-1)", -1)]
    [InlineData("=SUM(IFERROR(A1:A3*1,10))", 30)]
    [InlineData("=COUNT(B1:B3*1)", 3)]
    [InlineData("=COUNT(A1:A3*1)", 0)]
    [InlineData("=COUNTA(A1:A3*1)", 3)]
    [InlineData("=SUM(B1:B3*C1:E1)", 18)]
    [InlineData("=SUM(B1:B3*10+B1:B3)", 66)]
    [InlineData("=SUM(+B1:B3)", 6)]
    [InlineData("=SUM(B1:B3%)", 0.06)]
    [InlineData("=PRODUCT(B1:B3*2)", 48)]
    [InlineData("=SUM((B1:B3))", 6)]
    [InlineData("=SUM(SUM(B1:B3*2),1)", 13)]
    public void AnOperatorOrAFunctionOfOneValue_IsComputedPlaceByPlace(string formula, double expected) =>
        Sheet().Evaluate(formula, at: "G9").Number.Should().BeApproximately(expected, 1e-12);

    [Fact]
    public void WhatItHolds_IsReadAsARangeIs()
    {
        var sheet = Sheet();

        sheet.Evaluate("=CONCAT(A1:A3&\"-\")", at: "G9").Should().Be(SheetValue.FromText("a-b-a-"));
        sheet.Evaluate("=AND(B1:B3>0)", at: "G9").Should().Be(SheetValue.FromBoolean(true));
        sheet.Evaluate("=OR(B1:B3>2)", at: "G9").Should().Be(SheetValue.FromBoolean(true));
        sheet.Evaluate("=AND(B1:B3>1)", at: "G9").Should().Be(SheetValue.FromBoolean(false));
        sheet.Evaluate("=SUM(B1:B3>0)", at: "G9").Should().Be(Number(0), "a boolean of a list is skipped, as a range's is");
        sheet.Evaluate("=SUM(A1:A3*1)", at: "G9").Should().Be(Error(SheetError.Value));
    }

    [Theory]
    [InlineData("=SUM(B1:B3*B1:B2)")]
    [InlineData("=SUM(C1:E1*C1:D1)")]
    public void APlacePastTheShorter_IsNotAvailable(string formula) =>
        Sheet().Evaluate(formula, at: "G9").Should().Be(Error(SheetError.NotAvailable));

    [Theory]
    [InlineData("=SUM(--(A:A=\"\"))", 1_048_573)]
    [InlineData("=SUM(--(B:B>0))", 3)]
    [InlineData("=COUNT(B:B*1)", 1_048_576)]
    [InlineData("=COUNTA(A:A&\"x\")", 1_048_576)]
    [InlineData("=SUM((A:A=\"a\")*B:B)", 4)]
    [InlineData("=SUM(IF(A:A=\"a\",B:B))", 4)]
    [InlineData("=MIN(B:B+5)", 5)]
    public void AWholeColumn_CostsWhatTheSheetHolds(string formula, double expected)
    {
        var sheet = Sheet();
        var clock = System.Diagnostics.Stopwatch.StartNew();

        var value = sheet.Evaluate(formula, at: "G9");

        clock.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(2));
        value.Should().Be(Number(expected));
    }

    /// <summary>A function that orders the values writes each place of the array out, the empty rows past the last held one
    /// too, so it holds no more of them than an array may.</summary>
    [Theory]
    [InlineData("=MEDIAN(B:Z*1)")]
    [InlineData("=LARGE(B:Z*1,1)")]
    [InlineData("=STDEV.S(B:Z*1)")]
    public void ValuesReadOneByOne_PastAnArraysLimit_AreNum(string formula)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();

        Sheet().Evaluate(formula, at: "AG9").Should().Be(Error(SheetError.Number));

        clock.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void AWholeColumnBesideAShorterRange_IsNotAvailablePastIt()
    {
        Sheet().Evaluate("=SUM(--(A:A=B1:B3))", at: "G9").Should().Be(Error(SheetError.NotAvailable));
    }

    [Fact]
    public void OutsideSuchAnArgument_ARangeIsTheCellOfTheFormulasRow()
    {
        var sheet = Sheet().Has(("A2", "bb"));

        sheet.Evaluate("=LEN(A1:A3)", at: "D2").Should().Be(Number(2));
        sheet.Evaluate("=LEN(A1:A3)", at: "D5").Should().Be(Error(SheetError.Value));
        sheet.Evaluate("=B1:B3*2", at: "D2").Should().Be(Number(4));
        sheet.Evaluate("=CONCATENATE(B1:B3*2)", at: "D2").Should().Be(SheetValue.FromText("4"));
    }

    [Fact]
    public void AnArrayPastItsLimit_IsNum()
    {
        var sheet = new FormulaTestSupport();
        var document = new SheetDocument(1_048_576, 26);
        document.SetValue(new CellRef(1_048_575, 0), "1", Number(1));
        document.SetValue(new CellRef(1_048_575, 4), "1", Number(1));
        var evaluator = new FormulaEvaluator(document, sheet.Catalog);
        SheetValue Evaluate(string formula) =>
            evaluator.Evaluate(FormulaTestSupport.Parse(formula), CellRef.ParseA1("G9")!.Value, FormulaTestSupport.Step());

        Evaluate("=SUM(A1:E1048576*1)").Should().Be(Error(SheetError.Number), "five million values are more than an array holds");
        Evaluate("=SUM(A1:D1048576*1)").Should().Be(Number(1));
    }

    /// <summary>One argument holds a value far down and the other one far across, so each is small and what they make
    /// together is twenty-seven million places (#2212).</summary>
    [Fact]
    public void TheShapeSumProductsArgumentsMakeTogether_IsHeldToTheLimitToo()
    {
        var document = new SheetDocument(1_048_576, 104);
        document.SetValue(new CellRef(1_048_575, 0), "1", Number(1));
        document.SetValue(new CellRef(0, 103), "2", Number(2));
        document.SetValue(new CellRef(2, 0), "3", Number(3));
        document.SetValue(new CellRef(2, 78), "5", Number(5));
        var evaluator = new FormulaEvaluator(document, FormulaCatalog.Standard);
        SheetValue Evaluate(string formula) =>
            evaluator.Evaluate(FormulaTestSupport.Parse(formula), CellRef.ParseA1("AZ9")!.Value, FormulaTestSupport.Step());

        Evaluate("=SUMPRODUCT(A1:Z1048576,CA1:CZ1048576)").Should().Be(Error(SheetError.Number));
        Evaluate("=SUM(A1:Z1048576*CA1:CZ1048576)").Should().Be(Error(SheetError.Number), "the operator's answer is the same");
        Evaluate("=SUMPRODUCT(A1:A1048576,CA1:CA1048576)").Should().Be(Number(15), "a column by a column is under the limit");
    }

    /// <summary>
    /// A function computed for each place reads an argument of many values once for all of them (#2212). What is counted is
    /// what the evaluation allocates, which no other test or load changes: reading the array again for each of the places
    /// takes more than a hundred times as much.
    /// </summary>
    [Theory]
    [InlineData("=SUM(MATCH(ROW(1:400),ROW(1:4000)*1,0))", 80_200)]
    [InlineData("=SUM(XMATCH(ROW(1:400),ROW(1:4000)*1))", 80_200)]
    [InlineData("=SUM(XLOOKUP(ROW(1:400),ROW(1:4000)*1,ROW(1:4000)*2))", 160_400)]
    [InlineData("=SUM(VLOOKUP(ROW(1:400),ROW(1:4000)*1,1,FALSE))", 80_200)]
    [InlineData("=SUM(LARGE(ROW(1:4000)*1,ROW(1:400)))", 1_520_200)]
    [InlineData("=SUM(SMALL(ROW(1:4000)*1,ROW(1:400)))", 80_200)]
    [InlineData("=SUM(LARGE(A1:A4000,ROW(1:400)))", 1_520_200)]
    [InlineData("=SUM(RANK.EQ(ROW(1:400),A1:A4000))", 1_520_200)]
    [InlineData("=SUM(RANK.EQ(ROW(1:400),A1:A4000,1))", 80_200)]
    public void AnArrayReadForEachPlace_IsReadOnce(string formula, double expected)
    {
        var document = new SheetDocument(5000, 26);
        for (var row = 0; row < 4000; row++) document.SetValue(new CellRef(row, 0), "1", Number(row + 1));
        var evaluator = new FormulaEvaluator(document, FormulaCatalog.Standard);
        var node = FormulaTestSupport.Parse(formula);
        var step = FormulaTestSupport.Step();
        evaluator.Evaluate(FormulaTestSupport.Parse("=SUM(MATCH(1,ROW(1:2)*1,0),LARGE(ROW(1:2)*1,1))"), new CellRef(0, 5), step);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var value = evaluator.Evaluate(node, new CellRef(0, 5), step);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        value.Should().Be(Number(expected));
        allocated.Should().BeLessThan(8_000_000, "4 000 values written out once are a megabyte, and 400 times are hundreds");
    }

    [Fact]
    public void AnAppsFunction_Lifts_AndAnArrayReadAsOneValue_IsItsFirst()
    {
        var sheet = Sheet();
        var catalog = sheet.Catalog
            .With(new FormulaFunction("TRIPLE", [new FormulaParameter("number")], args => Number(args.Number(0) * 3)))
            .With(new FormulaFunction("FIRST", [new FormulaParameter("array", Reading: FormulaReading.Values)], args => args.Value(0)))
            .With(new FormulaFunction("SIZE", [new FormulaParameter("array", Reading: FormulaReading.Values)], args => Number(args.Size(0))));
        SheetValue Evaluate(string formula) => new FormulaEvaluator(sheet.Document, catalog)
            .Evaluate(FormulaTestSupport.Parse(formula), CellRef.ParseA1("G9")!.Value, FormulaTestSupport.Step());

        Evaluate("=SUM(TRIPLE(B1:B3))").Should().Be(Number(18));
        Evaluate("=FIRST(B1:B3*7)").Should().Be(Number(7));
        Evaluate("=SIZE(B1:B3*7)").Should().Be(Number(3));
        Evaluate("=SIZE(B:B*7)").Should().Be(Number(1_048_576));
    }
}
