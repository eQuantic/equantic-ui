using System.Text;
using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A formula is read by Excel's grammar (#989): references with their anchors, ranges, whole columns and rows, literals,
/// calls with missing arguments, and the operators in Excel's precedence, each left-associative, so that
/// <c>=-2^2</c> is 4 and <c>=2^3^2</c> is 64. What is typed is written back normalised and refused when it does not read.
/// </summary>
public class FormulaGrammarTests
{
    /// <summary>The levels of Excel's operators, lowest first, as its documentation orders them. The oracle of the table
    /// of pairs below: the parser keeps its own.</summary>
    private static readonly string[][] Levels =
    [
        ["=", "<>", "<", ">", "<=", ">="],
        ["&"],
        ["+", "-"],
        ["*", "/"],
        ["^"],
    ];

    private static int LevelOf(string op) => Array.FindIndex(Levels, level => level.Contains(op));

    public static IEnumerable<object[]> EveryPairOfOperators()
    {
        foreach (var first in Levels.SelectMany(level => level))
            foreach (var second in Levels.SelectMany(level => level))
                yield return [first, second];
    }

    [Theory]
    [MemberData(nameof(EveryPairOfOperators))]
    public void TwoOperators_GroupByPrecedence_AndTheSamePrecedenceToTheLeft(string first, string second)
    {
        // A left operator that binds at least as tight as the right one is read first (left-associative), else the right.
        var expected = LevelOf(first) >= LevelOf(second)
            ? $"(({1}{first}{2}){second}{3})"
            : $"({1}{first}({2}{second}{3}))";

        FormulaTestSupport.Shape(FormulaTestSupport.Parse($"=1{first}2{second}3")).Should().Be(expected);
    }

    [Theory]
    [InlineData("=-2^2", "((-u 2)^2)")]
    [InlineData("=2^-2", "(2^(-u 2))")]
    [InlineData("=2^3^2", "((2^3)^2)")]
    [InlineData("=-2%", "((-u 2)%)")]
    [InlineData("=2*50%", "(2*(50%))")]
    [InlineData("=2^50%", "(2^(50%))")]
    [InlineData("=--1", "(-u (-u 1))")]
    [InlineData("=+1-+1", "((+u 1)-(+u 1))")]
    [InlineData("=1-(2-3)", "(1-[(2-3)])")]
    [InlineData("=1+2*3-4/5", "((1+(2*3))-(4/5))")]
    [InlineData("=1&2+3", "(1&(2+3))")]
    [InlineData("=1=2&3", "(1=(2&3))")]
    [InlineData("=1+A1 B2", "(1+(A1_B2))")]
    public void TheSignAndThePercent_BindTighterThanThePower(string formula, string shape) =>
        FormulaTestSupport.Shape(FormulaTestSupport.Parse(formula)).Should().Be(shape);

    [Theory]
    [InlineData("=1+2*3", 7d)]
    [InlineData("=(1+2)*3", 9d)]
    [InlineData("=-2^2", 4d)]
    [InlineData("=2^3^2", 64d)]
    [InlineData("=0-2^2", -4d)]
    [InlineData("=2*50%", 1d)]
    [InlineData("=10-4-3", 3d)]
    [InlineData("=100/10/5", 2d)]
    public void Precedence_IsExcels(string formula, double number) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(SheetValue.FromNumber(number));

    [Fact]
    public void AnAmpersandBindsLooserThanAPlus() =>
        new FormulaTestSupport().Evaluate("=1+2&3").Should().Be(SheetValue.FromText("33"));

    [Fact]
    public void Literals_AreRead()
    {
        var sheet = new FormulaTestSupport().Has(("A1", "2"), ("A2", "3"));

        sheet.Evaluate("=\"say \"\"hi\"\"\"").Should().Be(SheetValue.FromText("say \"hi\""));
        sheet.Evaluate("=TRUE").Should().Be(SheetValue.FromBoolean(true));
        sheet.Evaluate("=false").Should().Be(SheetValue.FromBoolean(false));
        sheet.Evaluate("=#N/A").Should().Be(SheetValue.FromError(SheetError.NotAvailable));
        sheet.Evaluate("=#div/0!").Should().Be(SheetValue.FromError(SheetError.DivideByZero));
        sheet.Evaluate("=#N/A/2").Should().Be(SheetValue.FromError(SheetError.NotAvailable), "the code ends before the slash that divides");
        sheet.Evaluate("=IFERROR(#DIV/0!/2,7)").Should().Be(SheetValue.FromNumber(7));
        sheet.Evaluate("=$A$1+A$1+$A1", at: "B1").Should().Be(SheetValue.FromNumber(6));
        sheet.Evaluate("=SUM(A:A)", at: "B1").Should().Be(SheetValue.FromNumber(5));
        sheet.Evaluate("=SUM(1:2)", at: "B5").Should().Be(SheetValue.FromNumber(5));
        sheet.Evaluate("=.5+1E3+2.").Should().Be(SheetValue.FromNumber(1002.5));
        sheet.Evaluate("=1.5E-1*100").Should().Be(SheetValue.FromNumber(15));
    }

    [Theory]
    [InlineData("=123456789012345678", 123456789012345000d)]
    [InlineData("=2.9999999999999996", 2.99999999999999d)]
    [InlineData("=0.1234567890123456789", 0.123456789012345d)]
    [InlineData("=0.000123456789012345678", 0.000123456789012345d)]
    [InlineData("=1234567890123456E-3", 1234567890123.45d)]
    [InlineData("=1.999999999999999999E+3", 1999.99999999999d)]
    [InlineData("=123456789012345", 123456789012345d)]
    [InlineData("=0.1", 0.1d)]
    [InlineData("=100000000000000000", 100000000000000000d)]
    public void ANumberALiteralWrites_KeepsFifteenSignificantDigits_TheRestCutToZeros(string formula, double expected) =>
        FormulaTestSupport.Parse(formula).Should().BeOfType<FormulaNumber>().Which.Value.Should().Be(expected);

    [Fact]
    public void ACutLiteral_IsWrittenBack_AsTheFifteenDigitsItKept()
    {
        FormulaTestSupport.Normalised("=123456789012345678").Should().Be("=123456789012345000", "Excel writes it so");
        FormulaTestSupport.Normalised("=1E+20").Should().Be("=100000000000000000000", "Excel writes it so");
        FormulaTestSupport.Normalised("=1E+30").Should().Be("=1E+30", "Excel keeps the exponent past 1E+20");
        FormulaTestSupport.Normalised("=-0.0000000000001").Should().Be("=-0.0000000000001", "Excel writes it out");
        FormulaTestSupport.Normalised("=+5").Should().Be("=5", "Excel drops a plus before a number");
        FormulaTestSupport.Normalised("=+A1").Should().Be("=+A1", "and keeps one before a reference");
        FormulaTestSupport.Normalised("=2.9999999999999996").Should().Be("=2.99999999999999");
        FormulaTestSupport.Normalised("=2.99999999999999").Should().Be("=2.99999999999999");

        var portuguese = new FormulaDialect(",", ";", "VERDADEIRO", "FALSO");
        var stored = new FormulaEntry(portuguese).Store("=2,9999999999999996");
        stored.Should().Be(new SheetEntryReading("=2.99999999999999", SheetEntryProblem.None));
        FormulaTestSupport.Normalised(stored.Input).Should().Be(stored.Input, "what is stored reads back as itself");
    }

    [Theory]
    [InlineData("=sum(b2:a1)", "=SUM(A1:B2)")]
    [InlineData("=SUM(B2:A1)", "=SUM(A1:B2)")]
    [InlineData("=sum($b$2:a1)", "=SUM(A1:$B$2)")]
    [InlineData("=sum(B$2:$A1)", "=SUM($A1:B$2)")]
    [InlineData("=sum(c:a)", "=SUM(A:C)")]
    [InlineData("=sum($c:a)", "=SUM(A:$C)")]
    [InlineData("=sum(3:1)", "=SUM(1:3)")]
    [InlineData("=a1+b1", "=A1+B1")]
    [InlineData("=if(true,\"a\",false)", "=IF(TRUE,\"a\",FALSE)")]
    [InlineData("=foo", "=FOO")]
    [InlineData("=#n/a", "=#N/A")]
    [InlineData("=.5+1E3", "=0.5+1000")]
    [InlineData("=1.50", "=1.5")]
    public void ACommit_NormalisesWhatIsTyped(string typed, string stored) =>
        FormulaTestSupport.Normalised(typed).Should().Be(stored);

    [Theory]
    [InlineData("=1 + 2")]
    [InlineData("= SUM( A1 , B1 )")]
    [InlineData("=SUM(A1:B2 B1:C3)")]
    [InlineData("=IF(A1 > 1, \"a\", \"b\")")]
    [InlineData("=( 1+2 )*3")]
    [InlineData("=50 %")]
    [InlineData("=- 1")]
    [InlineData("=IF(A1,,2)")]
    [InlineData("=NA()")]
    [InlineData("=NOW( )")]
    public void WhatIsAlreadyNormal_IsWrittenBackAsTyped_WhiteSpaceIncluded(string formula) =>
        FormulaTestSupport.Normalised(formula).Should().Be(formula);

    [Theory]
    [InlineData("=XFE1")]
    [InlineData("=A1048577")]
    [InlineData("=A0")]
    [InlineData("=ABCD1")]
    [InlineData("=SUM")]
    [InlineData("=R1C1")]
    public void NotAReference_IsAName(string formula)
    {
        FormulaTestSupport.Parse(formula).Should().BeOfType<FormulaName>();
        new FormulaTestSupport().Evaluate(formula).Should().Be(SheetValue.FromError(SheetError.Name));
    }

    [Theory]
    [InlineData("=XFD1")]
    [InlineData("=A1048576")]
    [InlineData("=$XFD$1048576")]
    public void TheGridsLastCells_AreReferences(string formula) =>
        FormulaTestSupport.Parse(formula).Should().BeOfType<FormulaCell>();

    [Theory]
    [InlineData("=1+(2", SheetEntryProblem.Parentheses)]
    [InlineData("=SUM(1,2", SheetEntryProblem.Parentheses)]
    [InlineData("=1+2)", SheetEntryProblem.Parentheses)]
    [InlineData("=)", SheetEntryProblem.Parentheses)]
    [InlineData("=\"open", SheetEntryProblem.Text)]
    [InlineData("=\"a\"\"", SheetEntryProblem.Text)]
    [InlineData("=1+", SheetEntryProblem.Misplaced)]
    [InlineData("=", SheetEntryProblem.Misplaced)]
    [InlineData("=*2", SheetEntryProblem.Misplaced)]
    [InlineData("=1 2", SheetEntryProblem.Misplaced)]
    [InlineData("=1,2", SheetEntryProblem.Misplaced)]
    [InlineData("=SUM(1,,)+", SheetEntryProblem.Misplaced)]
    [InlineData("=A1:", SheetEntryProblem.Misplaced)]
    [InlineData("=1:A1", SheetEntryProblem.Misplaced)]
    [InlineData("=A1:TRUE", SheetEntryProblem.Misplaced)]
    [InlineData("=A1:5", SheetEntryProblem.Misplaced)]
    [InlineData("={1,2}", SheetEntryProblem.Misplaced)]
    [InlineData("=#NOPE", SheetEntryProblem.Misplaced)]
    [InlineData("=Sheet2!A1", SheetEntryProblem.Misplaced)]
    [InlineData("=1E999", SheetEntryProblem.Misplaced)]
    public void AFormulaThatDoesNotRead_IsRefusedWithItsProblem(string formula, SheetEntryProblem problem) =>
        FormulaTestSupport.Problem(formula).Should().Be(problem);

    [Fact]
    public void ACallsArguments_MayBeMissing()
    {
        var call = FormulaTestSupport.Parse("=IF(A1,,2)").Should().BeOfType<FormulaCall>().Subject;

        call.Name.Should().Be("IF");
        call.Arguments.Should().HaveCount(3);
        call.Arguments[1].Should().BeOfType<FormulaMissing>();
        FormulaTestSupport.Parse("=NA()").Should().BeOfType<FormulaCall>().Which.Arguments.Should().BeEmpty();
        FormulaTestSupport.Parse("=F(,)").Should().BeOfType<FormulaCall>().Which.Arguments.Should().HaveCount(2);
    }

    [Fact]
    public void ARangesEnds_KeepTheirOwnAnchors_WhenTheyAreOrdered()
    {
        var range = FormulaTestSupport.Parse("=$B$2:A1").Should().BeOfType<FormulaRange>().Subject;

        range.First.Should().Match<FormulaCell>(c => c.Row == 0 && c.Col == 0 && !c.RowAnchored && !c.ColAnchored);
        range.Last.Should().Match<FormulaCell>(c => c.Row == 1 && c.Col == 1 && c.RowAnchored && c.ColAnchored);
        range.Area.Should().Be(new SheetRange(new CellRef(0, 0), new CellRef(1, 1)));
    }

    [Fact]
    public void WholeColumnsAndRows_CoverTheirOtherAxis()
    {
        FormulaTestSupport.Parse("=A:C").Should().BeOfType<FormulaRange>().Which.Area
            .Should().Be(new SheetRange(new CellRef(0, 0), new CellRef(1_048_575, 2)));
        FormulaTestSupport.Parse("=2:3").Should().BeOfType<FormulaRange>().Which.Area
            .Should().Be(new SheetRange(new CellRef(1, 0), new CellRef(2, CellRef.MaxCols - 1)));
    }

    [Fact]
    public void AFormulaOfThousandsOfTerms_ReadsWritesAndEvaluatesWithoutRecursion()
    {
        // Excel's longest formula is 8 192 characters: 4 095 terms. The tree is as deep as the chain is long.
        var formula = "=1" + string.Concat(Enumerable.Repeat("+1", 4095));
        formula.Length.Should().BeLessThanOrEqualTo(FormulaParser.MaxLength);

        FormulaTestSupport.Normalised(formula).Should().Be(formula);
        new FormulaTestSupport().Evaluate(formula).Should().Be(SheetValue.FromNumber(4096));
    }

    [Fact]
    public void ALongerFormulaThanExcelsAndANestingDeeperThanItsIsRefused()
    {
        var tooLong = "=1" + string.Concat(Enumerable.Repeat("+1", 4200));
        FormulaTestSupport.Problem(tooLong).Should().Be(SheetEntryProblem.Size);

        FormulaTestSupport.Problem("=1" + new string('%', FormulaParser.MaxDepth)).Should().Be(SheetEntryProblem.None);
        FormulaTestSupport.Problem("=1" + new string('%', FormulaParser.MaxDepth + 1)).Should().Be(SheetEntryProblem.Size,
            "a percent of a percent is a level, which the evaluation recurses into");
        FormulaTestSupport.Problem("=" + string.Join("+", Enumerable.Repeat("1%", 500))).Should().Be(SheetEntryProblem.None,
            "a level is left with its operand");
        var deep = (int depth) => "=" + new string('(', depth) + "1" + new string(')', depth);
        FormulaTestSupport.Problem(deep(FormulaParser.MaxDepth)).Should().Be(SheetEntryProblem.None);
        FormulaTestSupport.Problem(deep(FormulaParser.MaxDepth + 1)).Should().Be(SheetEntryProblem.Size);
        FormulaTestSupport.Problem("=" + string.Concat(Enumerable.Repeat("-", FormulaParser.MaxDepth + 1)) + "1")
            .Should().Be(SheetEntryProblem.Size);
        FormulaTestSupport.Problem("=" + string.Concat(Enumerable.Repeat("F(", FormulaParser.MaxDepth + 1)) + "1"
            + new string(')', FormulaParser.MaxDepth + 1)).Should().Be(SheetEntryProblem.Size);
    }

    [Fact]
    public void WhereAProblemStands_IsReported()
    {
        new FormulaParser("=1+(2", FormulaDialect.Excel).Parse().At.Should().Be(5, "the end, where the parenthesis was due");
        new FormulaParser("=1+*2", FormulaDialect.Excel).Parse().At.Should().Be(3);
        new FormulaParser("=\"open", FormulaDialect.Excel).Parse().At.Should().Be(1, "where the text opened");
    }

    [Fact]
    public void TheTypedForm_IsReadInTheDialectAndStoredInExcels()
    {
        var portuguese = new FormulaDialect(",", ";", "VERDADEIRO", "FALSO");
        var german = new FormulaDialect(",", ";", "WAHR", "FALSCH");

        new FormulaEntry(portuguese).Store("=sum(1,5;2)").Should().Be(new SheetEntryReading("=SUM(1.5,2)", SheetEntryProblem.None));
        new FormulaEntry(portuguese).Store("=se(verdadeiro;1,5;falso)").Should().Be(new SheetEntryReading("=SE(TRUE,1.5,FALSE)", SheetEntryProblem.None));
        new FormulaEntry(portuguese).Store("=SUM(1,5,2)").Problem.Should().Be(SheetEntryProblem.Misplaced, "a comma is no separator in Portuguese");
        new FormulaWriter(german).Write(FormulaTestSupport.Parse("=IF(TRUE,1.5,0)")).Should().Be("=IF(WAHR;1,5;0)");
        new FormulaWriter(FormulaDialect.Excel).Write(FormulaTestSupport.Parse("=IF(WAHR;1,5;0)", german)).Should().Be("=IF(TRUE,1.5,0)");
    }
}
