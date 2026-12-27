using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The lookups and references (#989): each over the inputs of its rows of <c>formulas.fixture.tsv</c>, which stands from
/// C1 on (<see cref="FormulaTestSheet"/>). Excel's save of the fixture is the authority on every answer.
/// </summary>
public class FormulaLookupFunctionsTests
{
    private const string Table = "a|1;b|2;c|3";
    private const string Keys = "a|b|c|d|1|2|3|4";
    private const string Odd = "1|3|5|7|a|b|c|d";

    private static void Holds(string formula, string inputs, object expected) =>
        FormulaTestSheet.Of(inputs).Evaluate(formula).Should().Be(FormulaTestSheet.Value(expected), formula + " over " + inputs);

    [Theory]
    [InlineData("=VLOOKUP(\"b\",C1:D3,2,FALSE)", Table, 2)]
    [InlineData("=VLOOKUP(\"B\",C1:D3,2,FALSE)", Table, 2)]
    [InlineData("=VLOOKUP(\"z\",C1:D3,2,FALSE)", Table, "#N/A")]
    [InlineData("=VLOOKUP(\"a\",C1:D3,2,FALSE)", "a|1;a|2;c|3", 1)]
    [InlineData("=HLOOKUP(\"b\",C1:E2,2,FALSE)", "a|b|c;1|2|3", 2)]
    [InlineData("=VLOOKUP(2,C1:D3,2,FALSE)", "1|a;2|b;3|c", "b")]
    [InlineData("=VLOOKUP(\"2\",C1:D3,2,FALSE)", "1|a;2|b;3|c", "#N/A")]
    [InlineData("=VLOOKUP(2,C1:D2,2,FALSE)", "t:1|a;t:2|b", "#N/A")]
    [InlineData("=VLOOKUP(0.3,C1:D2,2,FALSE)", "=0.1+0.2|a;0.3|b", "b")]
    [InlineData("=VLOOKUP(2,C1:D5,2)", "1|a;2|b;2|c;2|d;3|e", "d")]
    [InlineData("=VLOOKUP(\"b*\",C1:D3,2,FALSE)", "abc|1;bcd|2;bxx|3", 2)]
    [InlineData("=VLOOKUP(\"a~*\",C1:D2,2,FALSE)", "ab|1;a*|2", 2)]
    [InlineData("=VLOOKUP(\"1*\",C1:D2,2,FALSE)", "12|a;t:1x|b", "b")]
    [InlineData("=VLOOKUP(TRUE,C1:D2,2,FALSE)", "1|a;TRUE|b", "b")]
    [InlineData("=VLOOKUP(\"b\",C1:D2,2,FALSE)", "#N/A|x;b|2", 2)]
    [InlineData("=VLOOKUP(1/0,C1:D3,2,FALSE)", Table, "#DIV/0!")]
    [InlineData("=VLOOKUP(\"e\",C1:D2,2,FALSE)", "é|a;e|b", "b")]
    [InlineData("=VLOOKUP(\"b\",C1:D3,0,FALSE)", Table, "#VALUE!")]
    [InlineData("=VLOOKUP(\"b\",C1:D3,3,FALSE)", Table, "#REF!")]
    [InlineData("=VLOOKUP(\"b\",C1:E3,2.9,FALSE)", "a|1|x;b|2|y;c|3|z", 2)]
    [InlineData("=VLOOKUP(\"b\",C1:D3,TRUE,FALSE)", Table, "b")]
    [InlineData("=VLOOKUP(\"b\",C1:D3,NA(),FALSE)", Table, "#N/A")]
    [InlineData("=VLOOKUP(\"b\",C1:D3,2,\"x\")", Table, "#VALUE!")]
    [InlineData("=VLOOKUP(\"b\",C1:D3,2,K1)", Table, 2)]
    [InlineData("=VLOOKUP(2.5,C1:D3,2,TRUE)", "1|a;2|b;3|c", "b")]
    [InlineData("=VLOOKUP(2.5,C1:D3,2)", "1|a;2|b;3|c", "b")]
    [InlineData("=VLOOKUP(2.5,C1:D3,2,)", "1|a;2|b;3|c", "#N/A")]
    [InlineData("=VLOOKUP(0,C1:D3,2,TRUE)", "1|a;2|b;3|c", "#N/A")]
    [InlineData("=VLOOKUP(99,C1:D3,2,TRUE)", "1|a;2|b;3|c", "c")]
    [InlineData("=VLOOKUP(2,C1:D4,2,TRUE)", "1|a;2|b;2|c;3|d", "c")]
    [InlineData("=VLOOKUP(\"b\",C1:D3,2,TRUE)", "a|1;c|2;e|3", 1)]
    [InlineData("=VLOOKUP(\"A\",C1:D2,2,TRUE)", "b|1;c|2", "#N/A")]
    [InlineData("=VLOOKUP(5,C1:D3,2,TRUE)", "1|a;x|b;9|c", "a")]
    [InlineData("=VLOOKUP(TRUE,C1:D2,2,TRUE)", "FALSE|a;TRUE|b", "b")]
    [InlineData("=HLOOKUP(2,C1:F2,2,TRUE)", "1|2|2|3;a|b|c|d", "c")]
    [InlineData("=HLOOKUP(\"a\",C1:D1,2,FALSE)", "a|5", "#REF!")]
    public void VLookup_AndHLookup_SearchTheFirstLine(string formula, string inputs, object expected) =>
        Holds(formula, inputs, expected);

    [Theory]
    [InlineData("=MATCH(\"c\",C1:F1,0)", "a|b|c|d", 3)]
    [InlineData("=MATCH(\"C\",C1:F1,0)", "a|b|c|d", 3)]
    [InlineData("=MATCH(\"a\",C1:F1,0)", "a|b|a|d", 1)]
    [InlineData("=MATCH(\"3\",C1:F1,0)", "1|2|3|4", "#N/A")]
    [InlineData("=MATCH(3,C1:F1,0)", "t:1|t:2|t:3|3", 4)]
    [InlineData("=MATCH(\"\",C1:F1,0)", "a||c|d", "#N/A")]
    [InlineData("=MATCH(\"\",C1:F1,0)", "a|=\"\"|c|d", 2)]
    [InlineData("=MATCH(C1,D1:G1,0)", "|a|0|c|d", 2)]
    [InlineData("=MATCH(NA(),C1:F1,0)", "a|b|c|d", "#N/A")]
    [InlineData("=MATCH(1/0,C1:F1,0)", "a|b|c|d", "#DIV/0!")]
    [InlineData("=MATCH(#N/A,C1:F1,0)", "a|#N/A|c|d", "#N/A")]
    [InlineData("=MATCH(1/0,C1:F1,0)", "a|#DIV/0!|c|d", "#DIV/0!")]
    [InlineData("=MATCH(0.1+0.2,C1:D1,0)", "0.3|1", "#N/A")]
    [InlineData("=MATCH(0.1+0.2,C1:D1,1)", "0.3|1", 1)]
    // -1 walks from the start and stops at the first value below, sorted or not.
    [InlineData("=MATCH(5,C1:G1,-1)", "9|7|5|5|1", 3)]
    [InlineData("=MATCH(5,C1:G1,-1)", "9|7|1|6|5", 2)]
    [InlineData("=MATCH(5,C1:G1,-1)", "1|9|7|6|5", "#N/A")]
    [InlineData("=MATCH(\"b?\",C1:F1,0)", "abc|bcd|bc|d", 3)]
    [InlineData("=MATCH(\"a~*\",C1:F1,0)", "ab|a*|c|d", 2)]
    [InlineData("=MATCH(\"c\",C1:F1,FALSE)", "a|b|c|d", 3)]
    [InlineData("=MATCH(4,C1:F1,1)", "1|3|5|7", 2)]
    [InlineData("=MATCH(4,C1:F1)", "1|3|5|7", 2)]
    [InlineData("=MATCH(4,C1:F1,)", "1|3|5|7", "#N/A")]
    [InlineData("=MATCH(0,C1:F1,1)", "1|3|5|7", "#N/A")]
    [InlineData("=MATCH(3,C1:F1,1)", "1|3|3|5", 3)]
    [InlineData("=MATCH(5,C1:F1,1)", "a|b|c|d", "#N/A")]
    [InlineData("=MATCH(5,C1:F1,1)", "1|x|9|y", 1)]
    [InlineData("=MATCH(2,C1:F1,2)", "1|2|3|4", 2)]
    [InlineData("=MATCH(4,C1:F1,-1)", "7|5|3|1", 2)]
    [InlineData("=MATCH(0,C1:F1,-1)", "7|5|3|1", 4)]
    [InlineData("=MATCH(9,C1:F1,-1)", "7|5|3|1", "#N/A")]
    [InlineData("=MATCH(5,C1:F1,-1)", "7|5|5|1", 2)]
    [InlineData("=MATCH(4,C1:F1,-5)", "7|5|3|1", 2)]
    [InlineData("=MATCH(2,C1:D2,0)", "1|2;3|4", "#N/A")]
    [InlineData("=MATCH(\"c\",C1:C4,0)", "a;b;c;d", 3)]
    [InlineData("=MATCH(4,C1:C4,-1)", "7;5;3;1", 2)]
    [InlineData("=MATCH(1,(C1:E1=\"a\")*(F1:H1=2),0)", "a|a|b|1|2|2", 2)]
    public void Match_AnswersThePlace(string formula, string inputs, object expected) =>
        Holds(formula, inputs, expected);

    [Theory]
    [InlineData("=XMATCH(\"C\",C1:F1)", "a|b|c|d", 3)]
    [InlineData("=XMATCH(\"a\",C1:F1,0,-1)", "a|b|a|d", 3)]
    [InlineData("=XMATCH(4,C1:F1,-1)", "1|3|5|7", 2)]
    [InlineData("=XMATCH(0,C1:F1,-1)", "1|3|5|7", "#N/A")]
    [InlineData("=XMATCH(4,C1:F1,1)", "1|3|5|7", 3)]
    [InlineData("=XMATCH(9,C1:F1,1)", "1|3|5|7", "#N/A")]
    [InlineData("=XMATCH(\"b*\",C1:F1,2)", "abc|bcd|b|d", 2)]
    [InlineData("=XMATCH(5,C1:F1,0,2)", "1|3|5|7", 3)]
    [InlineData("=XMATCH(4,C1:F1,-1,2)", "1|3|5|7", 2)]
    [InlineData("=XMATCH(4,C1:F1,1,2)", "1|3|5|7", 3)]
    [InlineData("=XMATCH(5,C1:F1,0,-2)", "7|5|3|1", 2)]
    [InlineData("=XMATCH(4,C1:F1,0,2)", "1|3|5|7", "#N/A")]
    [InlineData("=XMATCH(3,C1:F1,0,3)", "1|3|5|7", "#VALUE!")]
    [InlineData("=XMATCH(3,C1:F1,3)", "1|3|5|7", "#VALUE!")]
    [InlineData("=XMATCH(3,C1:F1,,1)", "1|3|5|7", 2)]
    [InlineData("=XMATCH(#N/A,C1:F1)", "1|#N/A|5|7", "#N/A")]
    [InlineData("=XMATCH(1/0,C1:F1)", "1|#DIV/0!|5|7", "#DIV/0!")]
    [InlineData("=XMATCH(1/0,C1:F1)", "1|#N/A|5|7", "#DIV/0!")]
    // An empty cell is found among empty cells alone, never as a 0.
    [InlineData("=XMATCH(C1,D1:G1)", "|1|0|5|7", "#N/A")]
    [InlineData("=XMATCH(C1,D1:G1)", "|1||0|", 2)]
    [InlineData("=XMATCH(C1,D1:G1,0,-1)", "|1||0|", 4)]
    [InlineData("=XMATCH(C1,D1:G1,0,2)", "|0|1|a|", 4)]
    [InlineData("=XMATCH(C1,D1:G1,-1)", "|1|#N/A|0|2", 2)]
    [InlineData("=XMATCH(C1,D1:G1,1)", "|1|TRUE|a|b", "#N/A")]
    // The next smaller and the next larger cross kinds: a number, a text, a boolean, an error, an empty cell.
    [InlineData("=XMATCH(\"b\",C1:E1,-1)", "||1", 3)]
    [InlineData("=XMATCH(9,C1:E1,1)", "1||5", 2)]
    [InlineData("=XMATCH(9,C1:E1,1)", "1|#N/A|TRUE", 3)]
    [InlineData("=XMATCH(9,C1:E1,1)", "1|TRUE|a", 3)]
    // Halving finds the first of the equals sorted upwards and the last sorted downwards.
    [InlineData("=XMATCH(2,C1:G1,0,2)", "1|2|2|2|3", 2)]
    [InlineData("=XMATCH(2,C1:G1,0,-2)", "3|2|2|2|1", 4)]
    [InlineData("=XMATCH(2,C1:D2)", "1|2;3|4", "#VALUE!")]
    public void XMatch_AnswersThePlace_AsItsModesSay(string formula, string inputs, object expected) =>
        Holds(formula, inputs, expected);

    [Theory]
    [InlineData("=XLOOKUP(\"B\",C1:F1,G1:J1)", Keys, 2)]
    [InlineData("=XLOOKUP(\"z\",C1:F1,G1:J1)", Keys, "#N/A")]
    [InlineData("=XLOOKUP(\"z\",C1:F1,G1:J1,\"none\")", Keys, "none")]
    [InlineData("=XLOOKUP(\"z\",C1:F1,G1:J1,1/0)", Keys, "#DIV/0!")]
    [InlineData("=XLOOKUP(\"b\",C1:F1,G1:J1,1/0)", Keys, 2)]
    [InlineData("=XLOOKUP(\"z\",C1:F1,G1:J1,K1)", "a|b|c|d|1|2|3|4|n/a", "n/a")]
    [InlineData("=XLOOKUP(\"a\",C1:F1,G1:J1,\"x\",0,-1)", "a|b|a|d|1|2|3|4", 3)]
    [InlineData("=XLOOKUP(\"b*\",C1:F1,G1:J1,\"x\")", "bb|b|c|d|1|2|3|4", "x")]
    [InlineData("=XLOOKUP(\"b*\",C1:F1,G1:J1,\"x\",2)", "a|bb|b|d|1|2|3|4", 2)]
    [InlineData("=XLOOKUP(6,C1:F1,G1:J1,\"x\",-1)", "7|1|5|3|a|b|c|d", "c")]
    [InlineData("=XLOOKUP(4,C1:F1,G1:J1,\"x\",1)", "7|1|5|3|a|b|c|d", "c")]
    [InlineData("=XLOOKUP(3,C1:F1,G1:J1,\"x\",-2)", Odd, "#VALUE!")]
    [InlineData("=XLOOKUP(3,C1:F1,G1:J1,\"x\",,1)", Odd, "b")]
    [InlineData("=XLOOKUP(5,C1:F1,G1:J1,\"x\",0,2)", Odd, "c")]
    [InlineData("=XLOOKUP(4,C1:F1,G1:J1,\"x\",-1,-2)", "7|5|3|1|a|b|c|d", "c")]
    [InlineData("=XLOOKUP(4,C1:F1,G1:J1,\"x\",0,2)", Odd, "x")]
    [InlineData("=XLOOKUP(\"b\",C1:F1,G1:H1)", "a|b|c|d|1|2", "#VALUE!")]
    [InlineData("=XLOOKUP(\"a\",C1,D1)", "a|5", 5)]
    [InlineData("=XLOOKUP(NA(),C1:F1,G1:J1,\"x\")", Keys, "#N/A")]
    [InlineData("=XLOOKUP(1/0,C1:F1,G1:J1,\"x\")", Keys, "#DIV/0!")]
    [InlineData("=XLOOKUP(#N/A,C1:F1,G1:J1,\"x\")", "a|#N/A|c|d|1|2|3|4", "#N/A")]
    [InlineData("=XLOOKUP(\"b\",C1:C3,D1:D3)", Table, 2)]
    [InlineData("=XLOOKUP(\"b\",C1:C3,D1:F1)", "a|1|2|3;b;c", "#VALUE!")]
    [InlineData("=SUM(XLOOKUP(\"b\",C1:C3,D1:E3))", "a|1|10;b|2|20;c|3|30", 22)]
    [InlineData("=SUM(XLOOKUP(\"b\",C1:E1,C1:E2))", "a|b|c;1|2|3", 2)]
    [InlineData("=XLOOKUP(1,(C1:E1=\"a\")*(F1:H1=2),I1:K1)", "a|a|b|1|2|2|x|y|z", "y")]
    public void XLookup_AnswersTheLineFound(string formula, string inputs, object expected) =>
        Holds(formula, inputs, expected);

    [Theory]
    [InlineData("=INDEX(C1:F1,1,2)", "a|b|c|d", "b")]
    [InlineData("=INDEX(C1:F1,2)", "a|b|c|d", "b")]
    [InlineData("=INDEX(C1:F1,,3)", "a|b|c|d", "c")]
    [InlineData("=SUM(INDEX(C1:F1,0,3))", "1|2|3|4", 3)]
    [InlineData("=SUM(INDEX(C1:F1,1,0))", "1|2|3|4", 10)]
    [InlineData("=INDEX(C1:F1,2,1)", "a|b|c|d", "#REF!")]
    [InlineData("=INDEX(C1:F1,5)", "a|b|c|d", "#REF!")]
    [InlineData("=INDEX(C1:F1,-1)", "a|b|c|d", "#VALUE!")]
    [InlineData("=INDEX(C1:F1,NA())", "a|b|c|d", "#N/A")]
    [InlineData("=INDEX(C1,1)", "a", "a")]
    [InlineData("=INDEX(C1,2)", "a", "#REF!")]
    [InlineData("=INDEX(C1:F1,1,1,2)", "a|b|c|d", "#REF!")]
    [InlineData("=INDEX(C1:C3,3,)", "a;b;c", "c")]
    [InlineData("=INDEX(C1:D3,2,2)", Table, 2)]
    [InlineData("=INDEX(C1:D3,2)", Table, "#REF!")]
    [InlineData("=SUM(INDEX(C1:D3,0,2))", "1|10;2|20;3|30", 60)]
    [InlineData("=SUM(INDEX(C1:D3,2,0))", "1|10;2|20;3|30", 22)]
    [InlineData("=INDEX(G1:J1,MATCH(3,C1:F1,0))", "1|2|3|4|a|b|c|d", "c")]
    [InlineData("=INDEX(I1:K1,MATCH(1,(C1:E1=\"a\")*(F1:H1=2),0))", "a|a|b|1|2|2|x|y|z", "y")]
    [InlineData("=SUM(INDEX(C1:D2*10,0,2))", "1|2;3|4", 60)]
    public void Index_AnswersThePartAsked(string formula, string inputs, object expected) =>
        Holds(formula, inputs, expected);

    [Fact]
    public void Index_OfADate_StaysADate()
    {
        var value = FormulaTestSheet.Of("d:2024-01-31|d:2024-03-01").Evaluate("=INDEX(C1:D1,2)");

        value.Kind.Should().Be(SheetValueKind.Date);
        value.Number.Should().Be(45352);
    }

    [Theory]
    [InlineData("=CHOOSE(2,\"a\",\"b\",\"c\")", "", "b")]
    [InlineData("=CHOOSE(2.9,\"a\",\"b\",\"c\")", "", "b")]
    [InlineData("=CHOOSE(0,\"a\")", "", "#VALUE!")]
    [InlineData("=CHOOSE(4,\"a\",\"b\",\"c\")", "", "#VALUE!")]
    [InlineData("=CHOOSE(TRUE,\"a\",\"b\")", "", "a")]
    [InlineData("=CHOOSE(\"x\",\"a\")", "", "#VALUE!")]
    [InlineData("=CHOOSE(1,\"a\",1/0)", "", "a")]
    [InlineData("=CHOOSE(2,1,,3)", "", 0)]
    [InlineData("=SUM(CHOOSE(2,C1:D1,E1:F1))", "1|2|3|4", 7)]
    public void Choose_AnswersTheValueNamed(string formula, string inputs, object expected) =>
        Holds(formula, inputs, expected);

    [Theory]
    [InlineData("=ROW()", "Z100", 100)]
    [InlineData("=ROW($C$7)", "Z100", 7)]
    [InlineData("=ROW(C3:F3)", "Z100", 3)]
    [InlineData("=SUM(ROW(C3:C5))", "Z100", 12)]
    [InlineData("=ROW(C1048576)", "Z100", 1048576)]
    [InlineData("=ROW(B5)", "B5", 5)]
    [InlineData("=ROW(INDIRECT(\"C7\"))", "Z100", 7)]
    [InlineData("=COLUMN()", "B1", 2)]
    [InlineData("=COLUMN(XFD1)", "Z100", 16384)]
    [InlineData("=SUM(COLUMN(C1:E1))", "Z100", 12)]
    [InlineData("=COLUMN(OFFSET(C1,0,2))", "Z100", 5)]
    [InlineData("=ROWS(C1:F5)", "Z100", 5)]
    [InlineData("=ROWS(C1:C1048576)", "Z100", 1048576)]
    [InlineData("=ROWS(OFFSET(C1,0,0,3,1))", "Z100", 3)]
    [InlineData("=COLUMNS(A1:XFD1)", "Z100", 16384)]
    [InlineData("=COLUMNS(INDIRECT(\"C1:H1\"))", "Z100", 6)]
    [InlineData("=ROWS(NA())", "Z100", "#N/A")]
    [InlineData("=COLUMNS(5)", "Z100", 1)]
    [InlineData("=ROWS(C1:F3*2)", "Z100", 3)]
    [InlineData("=COLUMNS(C1:F3*2)", "Z100", 4)]
    [InlineData("=ROWS(C:C=\"\")", "Z100", 1048576)]
    [InlineData("=ROWS(1/C1:C3)", "Z100", 3)]
    [InlineData("=ROWS(ROW(C3:C6))", "Z100", 4)]
    public void RowsAndColumns_SayWhereCellsAre(string formula, string at, object expected) =>
        new FormulaTestSupport().Evaluate(formula, at: at).Should().Be(FormulaTestSheet.Value(expected), formula);

    [Theory]
    [InlineData("=OFFSET(C1,0,1)", "5|6", 6)]
    [InlineData("=OFFSET(D1,0,-1)", "5|6", 5)]
    [InlineData("=OFFSET(C1,0,1.9)", "5|6|7", 6)]
    [InlineData("=OFFSET(D1,0,-1.5)", "5|6", 5)]
    [InlineData("=OFFSET(C1,\"x\",0)", "5", "#VALUE!")]
    [InlineData("=OFFSET(C1,NA(),0)", "5", "#N/A")]
    [InlineData("=SUM(OFFSET(C1,0,1,1,3))", "1|2|3|4", 9)]
    [InlineData("=SUM(OFFSET(C1:E1,0,1))", "1|2|3|4", 9)]
    [InlineData("=SUM(OFFSET(C1,0,0,1,0))", "1|2", "#REF!")]
    [InlineData("=SUM(OFFSET(E1,0,0,1,-3))", "1|2|3", 6)]
    [InlineData("=OFFSET(C1,,1)", "5|6", 6)]
    [InlineData("=OFFSET(C1,-1,0)", "5", "#REF!")]
    [InlineData("=OFFSET(C1,0,-3)", "5", "#REF!")]
    [InlineData("=OFFSET(C1,0,20000)", "5", "#REF!")]
    [InlineData("=OFFSET(C1,2000000,0)", "5", "#REF!")]
    [InlineData("=SUM(OFFSET(C1,1,1,2,2))", "1|2|3;4|5|6;7|8|9", 28)]
    [InlineData("=SUM(OFFSET(C3,0,0,-3,1))", "1;2;3", 6)]
    [InlineData("=OFFSET(OFFSET(C1,0,1),0,1)", "1|2|3", 3)]
    [InlineData("=VLOOKUP(\"b\",OFFSET(C1,0,0,3,2),2,FALSE)", Table, 2)]
    public void Offset_MovesAndSizesTheCells(string formula, string inputs, object expected) =>
        Holds(formula, inputs, expected);

    [Theory]
    [InlineData("=INDIRECT(\"c1\")", "5", 5)]
    [InlineData("=INDIRECT(\"$C$1\")", "5", 5)]
    [InlineData("=SUM(INDIRECT(\"C1:E1\"))", "1|2|3", 6)]
    [InlineData("=SUM(INDIRECT(\"C:C\"))", "1;2;3", 6)]
    [InlineData("=INDIRECT(C1&D1)", "E|1|7", 7)]
    [InlineData("=INDIRECT(\"not a ref\")", "", "#REF!")]
    [InlineData("=INDIRECT(\"abc\")", "", "#REF!")]
    [InlineData("=INDIRECT(\"\")", "", "#REF!")]
    [InlineData("=INDIRECT(5)", "", "#REF!")]
    [InlineData("=INDIRECT(1/0)", "", "#DIV/0!")]
    [InlineData("=INDIRECT(\"C0\")", "", "#REF!")]
    [InlineData("=INDIRECT(\"C1048577\")", "", "#REF!")]
    [InlineData("=INDIRECT(\"XFE1\")", "", "#REF!")]
    [InlineData("=INDIRECT(\"C\")", "", "#REF!")]
    [InlineData("=INDIRECT(\"C1 D1\")", "5|6", "#REF!")]
    [InlineData("=INDIRECT(\"=C1\")", "5|6", 5)]
    [InlineData("=INDIRECT(\"==C1\")", "5|6", "#REF!")]
    [InlineData("=INDIRECT(\" C1\")", "5|6", "#REF!")]
    [InlineData("=INDIRECT(\"C1 \")", "5|6", "#REF!")]
    [InlineData("=SUM(INDIRECT(\"C1 : D1\"))", "5|6", 11)]
    [InlineData("=SUM(INDIRECT(\"C1,D1\"))", "5|6", "#REF!")]
    [InlineData("=INDIRECT(\"C1:E1 D1:D3\")", "5|6|7", "#REF!")]
    [InlineData("=INDIRECT(\"SUM(C1)\")", "5", "#REF!")]
    [InlineData("=INDIRECT(\"R1C3\",FALSE)", "5", "#REF!")]
    [InlineData("=INDIRECT(\"C1\",TRUE)", "5", 5)]
    [InlineData("=INDIRECT(\"C1\",)", "5", "#REF!")]
    [InlineData("=INDIRECT(INDIRECT(\"C1\"))", "D1|7", 7)]
    public void Indirect_ReadsTheCellsItsTextNames(string formula, string inputs, object expected) =>
        Holds(formula, inputs, expected);

    [Fact]
    public void AReferenceReadFromText_IsFollowedByTheSheet()
    {
        var document = new SheetDocument(100, 26) { Calculator = new FormulaCalculator() };
        foreach (var (cell, input) in new[] { ("A1", "5"), ("B1", "A1"), ("C1", "=INDIRECT(B1)"), ("C2", "=INDIRECT(\"nowhere\")") })
            document.SetCell(CellRef.ParseA1(cell)!.Value, input);

        document.SetCell(CellRef.ParseA1("A1")!.Value, "7");

        document.GetValue(CellRef.ParseA1("C1")!.Value).Number.Should().Be(7);
        document.GetValue(CellRef.ParseA1("C2")!.Value).Error.Should().Be(SheetError.Reference);
    }

    [Fact]
    public void ARowOfItsOwn_IsCountedAgain_WhenAnInsertMovesIt()
    {
        var controller = new SheetController(100, 26, new FormulaCalculator());
        var document = controller.Document;
        document.SetCell(CellRef.ParseA1("A3")!.Value, "=ROW()");

        controller.Insert(SheetAxis.Rows, 0);

        document.GetValue(CellRef.ParseA1("A4")!.Value).Number.Should().Be(4);
    }
}
