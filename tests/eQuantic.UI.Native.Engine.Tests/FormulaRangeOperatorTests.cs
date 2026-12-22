using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The range operator between two references (#2212), <c>C1:INDEX(C1:F1,3)</c>, and what a formula reads and depends on:
/// a <see cref="FormulaReading.Reference"/> argument makes no edge, a range whose end is computed makes the formula
/// volatile, and <c>ROW()</c> or a range outside any call makes it stand where it is. The references inside it are still
/// coloured while it is typed and moved with the grid.
/// </summary>
public class FormulaRangeOperatorTests
{
    private static CellRef At(string a1) => CellRef.ParseA1(a1)!.Value;

    private static SheetRange Range(string from, string to) => new(At(from), At(to));

    private static FormulaCatalog Catalog() => FormulaCatalog.Standard
        .With(new FormulaFunction("LASTOF", [new FormulaParameter("reference")], args =>
        {
            if (args.Reference(0) is not { } cells) return SheetValue.FromError(SheetError.Value);
            return FormulaOperand.FromReference(new SheetRange(new CellRef(cells.BottomRow, cells.RightCol)));
        }))
        .With(new FormulaFunction("ROWSOF", [new FormulaParameter("reference", Reading: FormulaReading.Reference)],
            args => SheetValue.FromNumber(args.Reference(0)?.RowCount ?? 0)))
        .With(new FormulaFunction("WHERE", [], _ => SheetValue.FromNumber(1)) { Placed = true });

    private static FormulaReferences References(string formula) => new(FormulaTestSupport.Parse(formula), Catalog());

    private static SheetValue Evaluate(string formula) => new FormulaEvaluator(
            new FormulaTestSupport().Has(("A1", "1"), ("B1", "2"), ("C1", "3"), ("D1", "4"), ("E1", "5"), ("B2", "10"), ("C3", "100")).Document,
            Catalog())
        .Evaluate(FormulaTestSupport.Parse(formula), At("Z100"), FormulaTestSupport.Step());

    [Theory]
    [InlineData("=SUM(C1:LASTOF(C1:E1))", 12)]
    [InlineData("=SUM(LASTOF(A1:C1):E1)", 12)]
    [InlineData("=SUM(LASTOF(A1:B1):LASTOF(C1:D1))", 9)]
    [InlineData("=SUM(A1:B2:C3)", 116)]
    [InlineData("=SUM(A1:(B2))", 13)]
    [InlineData("=SUM((A1):C1)", 6)]
    [InlineData("=SUM(A1:B1:C1 B1:D1)", 5)]
    public void TheRange_SpansBothReferences(string formula, double expected) =>
        Evaluate(formula).Should().Be(SheetValue.FromNumber(expected));

    [Theory]
    [InlineData("=SUM(A1:#REF!)", SheetError.Reference)]
    [InlineData("=SUM(#REF!:A1)", SheetError.Reference)]
    [InlineData("=SUM(A1:NA())", SheetError.NotAvailable)]
    [InlineData("=SUM(A1:PI())", SheetError.Value)]
    [InlineData("=SUM(A1:NOWHERE)", SheetError.Name)]
    public void AnEndThatIsNoReference_IsTheAnswer(string formula, SheetError error) =>
        Evaluate(formula).Should().Be(SheetValue.FromError(error));

    [Theory]
    [InlineData("=sum(c1:lastof(c1:e1))", "=SUM(C1:LASTOF(C1:E1))")]
    [InlineData("=a1:b2:c3", "=A1:B2:C3")]
    [InlineData("=SUM(lastof(a1) : b2 )", "=SUM(LASTOF(A1) : B2 )")]
    [InlineData("=SUM(#REF!:lastof(D1:E1))", "=SUM(#REF!:LASTOF(D1:E1))")]
    public void ItIsWrittenBack_AsExcelStoresIt(string typed, string stored) =>
        FormulaTestSupport.Normalised(typed).Should().Be(stored);

    [Fact]
    public void TwoWrittenCells_StayARange_AndAnyOtherPairIsTheOperator()
    {
        FormulaTestSupport.Parse("=A1:B2").Should().BeOfType<FormulaRange>();
        var chained = FormulaTestSupport.Parse("=A1:B2:C3").Should().BeOfType<FormulaBinary>().Subject;
        chained.Operator.Should().Be(FormulaOperator.Range);
        chained.Left.Should().BeOfType<FormulaRange>();
        // Highest precedence: the sign is of the range, and the range is one operand of the sum.
        var sum = FormulaTestSupport.Parse("=-A1:LASTOF(B1)+1").Should().BeOfType<FormulaBinary>().Subject;
        sum.Left.Should().BeOfType<FormulaUnary>().Which.Operand.Should().BeOfType<FormulaBinary>()
            .Which.Operator.Should().Be(FormulaOperator.Range);
    }

    [Theory]
    [InlineData("=SUM(A:SUM(B1))")]
    [InlineData("=SUM(A1:LOG10(100))")]
    public void AFunctionAfterTheColon_IsCalled_NotReadAsAColumnOrACell(string formula) =>
        FormulaTestSupport.Problem(formula).Should().Be(SheetEntryProblem.None);

    [Fact]
    public void ARangeWithAComputedEnd_MakesItsFormulaVolatile_AndReadsWhatItNames()
    {
        var reads = References("=SUM(C1:LASTOF(C1:E1))");

        reads.Volatile.Should().BeTrue("the range covers cells neither end names");
        reads.Cells.Should().Contain(At("C1"));
        reads.Ranges.Should().Contain(Range("C1", "E1"));
        reads.Placed.Should().BeFalse();
        References("=SUM(C1:E1)").Volatile.Should().BeFalse();
    }

    [Theory]
    [InlineData("=ROWSOF(A1)")]
    [InlineData("=ROWSOF((A1:A3))")]
    [InlineData("=1+ROWSOF(A1:A3)")]
    public void AReferenceArgument_MakesNoEdgeForWhatItNames(string formula)
    {
        var reads = References(formula);

        reads.Cells.Should().BeEmpty();
        reads.Ranges.Should().BeEmpty();
        reads.Placed.Should().BeFalse();
    }

    [Fact]
    public void ACallNestedInAReferenceArgument_IsWalkedAsUsual()
    {
        var reads = References("=ROWSOF(LASTOF(A1:B1))");

        reads.Ranges.Should().Equal(Range("A1", "B1"));
    }

    [Theory]
    [InlineData("=A1:A3", true)]
    [InlineData("=A1:A3*2", true)]
    [InlineData("=-(A:A)", true)]
    [InlineData("=C1:LASTOF(C1:E1)", true)]
    [InlineData("=WHERE()+1", true)]
    [InlineData("=SUM(A1:A3)", false)]
    [InlineData("=A1+1", false)]
    [InlineData("=A1:A1", false)]
    public void AFormulaStandsWhereItIs_ForAPlacedFunctionOrARangeOutsideAnyCall(string formula, bool placed) =>
        References(formula).Placed.Should().Be(placed);

    [Fact]
    public void TheReferencesInsideIt_AreColoured_AndMoveWithTheGrid()
    {
        var calculator = new FormulaCalculator(Catalog());
        var document = new SheetDocument(50, 26) { Calculator = calculator };

        calculator.Assist!.References("=SUM(C1:LASTOF(C1:E1))").Select(mark => mark.Range)
            .Should().Equal(new SheetRange(At("C1")), Range("C1", "E1"));
        calculator.Relocate("=SUM(C1:LASTOF(C1:E1))", At("B1"), At("B2")).Should().Be("=SUM(C2:LASTOF(C2:E2))");

        var deleted = new FormulaWriter(FormulaDialect.Excel, new FormulaShifter(new SheetShift(SheetAxis.Cols, 2, -1)))
            .Write(FormulaTestSupport.Parse("=SUM(C1:LASTOF(C1:E1))"));
        deleted.Should().Be("=SUM(#REF!:LASTOF(C1:D1))");
        FormulaTestSupport.Problem(deleted).Should().Be(SheetEntryProblem.None);
    }
}
