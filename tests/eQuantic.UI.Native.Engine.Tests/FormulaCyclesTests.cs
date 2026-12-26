using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Only what a formula reads makes a cycle, as in Excel (#2212): a cell that names itself in a branch it does not take, or
/// in a function that reads no value there, is computed like any other. Excel's own answers to the cells that name
/// themselves are in the fixture (<c>if.names.itself</c> and its neighbours). What a sheet holds, and which of its cells are
/// circular, never depend on the order its cells were written in.
/// </summary>
public class FormulaCyclesTests
{
    private static CellRef At(string a1) => CellRef.ParseA1(a1)!.Value;

    private static SheetDocument Holding(IEnumerable<(string Cell, string Input)> cells, bool loaded)
    {
        var document = new SheetDocument(20, 10) { Calculator = new FormulaCalculator() };
        using (loaded ? document.BeginStep() : null)
            foreach (var (cell, input) in cells) document.SetCell(At(cell), input);
        return document;
    }

    private static (string, string)[] Cells(string written) =>
        written.Split("; ").Select(cell => (cell[..cell.IndexOf(':')], cell[(cell.IndexOf(':') + 1)..])).ToArray();

    [Theory]
    [InlineData("B1:=IF(TRUE,1,B1)", "B1", 1)]
    [InlineData("B1:=CHOOSE(1,5,B1)", "B1", 5)]
    [InlineData("B1:=IFERROR(1,B1)", "B1", 1)]
    [InlineData("B1:=SWITCH(1,1,7,B1)", "B1", 7)]
    [InlineData("C1:6; B1:=INDEX(B1:E1,1,2)", "B1", 6)]
    [InlineData("C1:5; B1:=OFFSET(B1,0,1)", "B1", 5)]
    [InlineData("B1:=ROWS(B1:B4)+COLUMN(B1)", "B1", 6)]
    // Two cells that name each other, one of them in the branch it does not take.
    [InlineData("A1:=IF(TRUE,1,B1); B1:=A1+1", "B1", 2)]
    [InlineData("C1:TRUE; A1:=IF(C1,7,B1); B1:=IF(C1,A1+1,8)", "B1", 8)]
    // What follows a cell let go is computed after it.
    [InlineData("B1:=IF(TRUE,1,B1); C1:=B1*10; D1:=SUM(B1:C1)", "D1", 11)]
    public void ACellNamedWhereItIsNotRead_IsOnNoCycle(string written, string cell, double expected)
    {
        foreach (var loaded in new[] { false, true })
        {
            foreach (var backwards in new[] { false, true })
            {
                var cells = Cells(written);
                var document = Holding(backwards ? cells.Reverse() : cells, loaded);

                document.GetValue(At(cell)).Should().Be(SheetValue.FromNumber(expected), written);
                document.Calculator!.Circular.Should().BeEmpty(written);
            }
        }
    }

    [Theory]
    [InlineData("A1:=A1", "A1")]
    [InlineData("A1:=IF(TRUE,A1,1)", "A1")]
    [InlineData("A1:=B1+1; B1:=C1+1; C1:=A1+1", "A1 B1 C1")]
    [InlineData("A1:=SUM(A1:C1); B1:2; C1:3", "A1")]
    // A1 stops at itself and never comes to read B1, which reads it: both are on the cycle, whichever A1 writes first.
    [InlineData("A1:=A1+B1; B1:=A1", "A1 B1")]
    [InlineData("A1:=B1+A1; B1:=A1", "A1 B1")]
    // One pair is a cycle and the other is not, and the cell they share a sheet with is on none.
    [InlineData("A1:=B1; B1:=A1; C1:=IF(TRUE,3,D1); D1:=C1", "A1 B1")]
    // B1 names A1 alone and reads A2 with it, so the cycle is of the three and not of the two that name each other.
    [InlineData("A1:=B1; B1:=SUM(OFFSET(A1,0,0,3,1)); A2:=A1+1", "A1 A2 B1")]
    public void ACellReadThroughItself_HoldsZero(string written, string circular)
    {
        foreach (var loaded in new[] { false, true })
        {
            var document = Holding(Cells(written), loaded);

            document.Calculator!.Circular.Should().BeEquivalentTo(circular.Split(' ').Select(At), written);
            foreach (var cell in circular.Split(' ')) document.GetValue(At(cell)).Should().Be(SheetValue.FromNumber(0), written);
        }
    }

    /// <summary>Sheets whose cells wait for cells of another ring, or are in a ring through a cell that then settles, each
    /// written and loaded in every order there is.</summary>
    [Theory]
    // C1 reads A1 only once A2 is known, which no name tells: it follows the cycle and is on none.
    [InlineData("A2:=IFERROR(A2,A2); A1:=OFFSET(A2,A2,0)+A1; B1:=IFERROR(A1,A1); C1:=IF(A2=0,INDIRECT(\"A1\"),C1)", "A1 A2", "C1", 0)]
    // B1 reads itself in the range and never comes to read C1, which reads it: both are on the cycle.
    [InlineData("C1:=INDIRECT(\"B1\")+1; B1:=SUM(OFFSET(A1,0,0,2,2))+C1; A1:=INDIRECT(\"A1\")+A1", "A1 B1 C1", "C1", 0)]
    // F1 is in the ring of D1 and E1 through C1 alone, which settles when it learns that B1 is on a cycle.
    [InlineData("A1:=IF(TRUE,1,A1+RAND()); B1:=INDIRECT(\"A1\")+B1; C1:=IF(INDIRECT(\"B1\")=0,1,F1); D1:=IF(TRUE,E1,C1); E1:=D1; F1:=D1+1",
        "B1 D1 E1", "F1", 1)]
    public void ARingThatIsLookedAtAgain_IsTheSame_InEveryOrder(string written, string circular, string cell, double expected)
    {
        foreach (var cells in Orders(Cells(written)))
        {
            foreach (var loaded in new[] { false, true })
            {
                var document = Holding(cells, loaded);
                var order = string.Join("; ", cells);

                document.Calculator!.Circular.Should().BeEquivalentTo(circular.Split(' ').Select(At), order);
                document.GetValue(At(cell)).Should().Be(SheetValue.FromNumber(expected), order);
            }
        }
    }

    private static IEnumerable<T[]> Orders<T>(T[] all) => all.Length < 2
        ? [all]
        : all.SelectMany((one, at) => Orders(all.Where((_, other) => other != at).ToArray()).Select(rest => rest.Prepend(one).ToArray()));

    /// <summary>The branch a formula takes puts it on a cycle and takes it off again, and the cells that follow with it.</summary>
    [Fact]
    public void TheBranchAFormulaTakes_PutsItOnTheCycle_AndTakesItOff()
    {
        var document = Holding(Cells("C1:TRUE; A1:=IF(C1,1,B1); B1:=A1+1; D1:=B1*10"), loaded: false);
        document.GetValue(At("D1")).Should().Be(SheetValue.FromNumber(20));

        document.SetCell(At("C1"), "FALSE");

        document.Calculator!.Circular.Should().BeEquivalentTo([At("A1"), At("B1")]);
        document.GetValue(At("D1")).Should().Be(SheetValue.FromNumber(0));

        document.SetCell(At("C1"), "TRUE");

        document.Calculator.Circular.Should().BeEmpty();
        document.GetValue(At("D1")).Should().Be(SheetValue.FromNumber(20));
    }

    /// <summary>Two thousand small sheets whose formulas name each other every way, each written in four orders and loaded
    /// whole: all five hold the same.</summary>
    [Fact]
    public void WhatASheetHolds_DoesNotDependOnTheOrderItWasWrittenIn()
    {
        string[] names = ["A1", "B1", "C1", "D1", "E1", "F1"];
        var random = new Random(2212);
        string Name() => names[random.Next(names.Length)];
        string Formula() => random.Next(10) switch
        {
            0 => "=" + Name(),
            1 => $"={Name()}+{Name()}+1",
            2 => $"=IF({Name()}>1,{Name()},{Name()}+2)",
            3 => $"=SUM({Name()}:{Name()})",
            4 => $"=IFERROR({Name()},{Name()})",
            5 => $"=INDIRECT(\"{Name()}\")+1",
            6 => $"=CHOOSE({random.Next(1, 3)},{Name()},{Name()}+3)",
            7 => $"=IF({Name()}=0,INDIRECT(\"{Name()}\"),{Name()})",
            8 => $"=SUM(INDIRECT(\"{Name()}:{Name()}\"))",
            _ => random.Next(4).ToString(),
        };

        for (var sheet = 0; sheet < 2_000; sheet++)
        {
            var cells = names.Select(name => (name, Formula())).ToArray();
            var expected = Held(Holding(cells, loaded: true), names);
            for (var order = 0; order < 4; order++)
            {
                random.Shuffle(cells);
                Held(Holding(cells, loaded: false), names).Should()
                    .Be(expected, "sheet {0}, written as {1}", sheet, string.Join("; ", cells));
            }
        }
    }

    private static string Held(SheetDocument document, string[] names) =>
        string.Join(" ", names.Select(name => name + "=" + document.GetValue(At(name)).Number
            + (document.Calculator!.Circular.Contains(At(name)) ? " (circular)" : "")));
}
