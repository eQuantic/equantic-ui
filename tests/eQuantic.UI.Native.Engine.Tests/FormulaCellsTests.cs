using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>The held cells of a range as the conditional functions and the lookups walk them (#989).</summary>
public class FormulaCellsTests
{
    private static SheetRange Range(string from, string to) =>
        new(CellRef.ParseA1(from)!.Value, CellRef.ParseA1(to)!.Value);

    private static FormulaGrid Grid(out FormulaStep step)
    {
        var support = new FormulaTestSupport().Has(("C3", "3"), ("B2", "1"), ("C2", "2"), ("E9", "9"));
        step = FormulaTestSupport.Step();
        return new FormulaGrid(support.Document, step);
    }

    [Fact]
    public void TheHeldCells_ComeRowByRow_EachWithItsPlaceInTheRange()
    {
        var cells = Grid(out _).Cells(Range("B2", "C4"));

        cells.Held.Select(held => (held.Row, held.Col, held.Value.Number)).Should().Equal((0, 0, 1), (0, 1, 2), (1, 1, 3));
        cells.Size.Should().Be(6);
    }

    [Fact]
    public void ARangeAStepHasRead_IsReadOnce()
    {
        var grid = Grid(out var step);

        var first = grid.Cells(Range("B2", "C4"));

        grid.Cells(Range("B2", "C4")).Should().BeSameAs(first);
        step.Ranges.Find(Range("B2", "B2")).Should().BeNull();
    }

    /// <summary>A criteria that is a number asks each text of the column whether it reads as one, in every formula of a
    /// column of them. What the step holds is planted here, so an answer that read the text again would not follow it.</summary>
    [Fact]
    public void AText_IsReadAsANumberOnceAStep()
    {
        var support = new FormulaTestSupport().Has(("A1", "Item 1"), ("A2", "Item 2"), ("A3", "5"));
        var evaluator = new FormulaEvaluator(support.Document, support.Catalog);
        var step = FormulaTestSupport.Step();
        SheetValue Count() => evaluator.Evaluate(FormulaTestSupport.Parse("=COUNTIF(A1:A3,5)"), new CellRef(8, 8), step);

        Count().Number.Should().Be(1);
        step.Numbers["Item 1"].Should().Be(double.NaN);
        step.Numbers["Item 2"] = 5;
        Count().Number.Should().Be(2, "the second formula asks the step, never the text");
    }

    [Fact]
    public void AColumnALookupSearches_IsLaidOutOnceAStep()
    {
        var grid = Grid(out _);

        var first = grid.Cells(Range("C2", "C4")).Vector();

        first.Count.Should().Be(2);
        first.Place(1).At.Should().Be(1);
        first.Place(1).Value.Number.Should().Be(3);
        grid.Cells(Range("C2", "C4")).Vector().Should().BeSameAs(first);
    }

    [Fact]
    public void ACursor_IsAskedForPlacesInReadingOrder()
    {
        var cursor = new FormulaCursor(Grid(out _).Cells(Range("B2", "C4")));

        cursor.At(0, 1).Number.Should().Be(2);
        cursor.At(1, 0).Should().Be(SheetValue.Empty);
        cursor.At(1, 1).Number.Should().Be(3);
        cursor.From(2, 0).Should().BeNull();
    }

    [Fact]
    public void ARangeInTheShapeOfAnother_IsCutAtTheGridsEnd()
    {
        FormulaCells.InShapeOf(Range("A1", "B3"), Range("D5", "D5")).Should().Be(Range("D5", "E7"));
        FormulaCells.InShapeOf(Range("A1", "C1"), Range("XFC1", "XFC1")).Should().Be(Range("XFC1", "XFD1"));
    }

    [Fact]
    public void ASumRangeShorterThanItsRange_IsFollowedToItsWholeShape()
    {
        var document = new SheetDocument(100, 26) { Calculator = new FormulaCalculator() };
        foreach (var (cell, input) in new[] { ("A1", "a"), ("B1", "a"), ("A2", "1"), ("C1", "=SUMIF(A1:B1,\"a\",A2)") })
            document.SetCell(CellRef.ParseA1(cell)!.Value, input);
        document.GetValue(CellRef.ParseA1("C1")!.Value).Number.Should().Be(1);

        document.SetCell(CellRef.ParseA1("B2")!.Value, "4");

        document.GetValue(CellRef.ParseA1("C1")!.Value).Number.Should().Be(5);
    }
}
