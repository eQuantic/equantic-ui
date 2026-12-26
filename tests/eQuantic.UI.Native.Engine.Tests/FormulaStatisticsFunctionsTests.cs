using eQuantic.UI.Sheet;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The statistics and <c>SUMPRODUCT</c> (#989): each over the inputs of its rows of <c>formulas.fixture.tsv</c>, which
/// stands from C1 on (<see cref="FormulaTestSheet"/>). Excel's save of the fixture is the authority on every answer.
/// </summary>
public class FormulaStatisticsFunctionsTests
{
    private const string Large = "5|1|9|3|7";

    private static void Holds(string formula, string inputs, object expected) =>
        FormulaTestSheet.Of(inputs).Evaluate(formula).Should().Be(FormulaTestSheet.Value(expected), formula + " over " + inputs);

    [Theory]
    [InlineData("=MEDIAN(3,1,2)", "", 2)]
    [InlineData("=MEDIAN(4,1,3,2)", "", 2.5)]
    [InlineData("=MEDIAN(7)", "", 7)]
    [InlineData("=MEDIAN(C1:G1)", "5|1|3|2|4", 3)]
    [InlineData("=MEDIAN(C1:F1)", "5|1|3|2", 2.5)]
    [InlineData("=MEDIAN(C1:G1)", "5|x|3|TRUE|1", 3)]
    [InlineData("=MEDIAN(C1:G1)", "", "#NUM!")]
    [InlineData("=MEDIAN(C1:G1)", "x|y", "#NUM!")]
    [InlineData("=MEDIAN(C1:G1)", "1|#N/A|3|#DIV/0!|5", "#N/A")]
    [InlineData("=MEDIAN(1,\"3\",5)", "", 3)]
    [InlineData("=MEDIAN(1,TRUE,5)", "", 1)]
    [InlineData("=MEDIAN(1,\"x\",5)", "", "#VALUE!")]
    [InlineData("=MEDIAN(1,NA(),5)", "", "#N/A")]
    [InlineData("=MEDIAN(1,,5)", "", 1)]
    [InlineData("=MEDIAN(-5,-1,-3,-2)", "", -2.5)]
    [InlineData("=MEDIAN(C1:D1,E1:F1)", "1|9|3|5", 4)]
    [InlineData("=MEDIAN(C1)", "t:5", "#NUM!")]
    public void Median_IsTheMiddleNumber(string formula, string inputs, object expected) => Holds(formula, inputs, expected);

    [Theory]
    [InlineData("=MODE.SNGL(1,2,2,3)", "", 2)]
    [InlineData("=MODE.SNGL(1,2,2,1)", "", 1)]
    [InlineData("=MODE.SNGL(3,3,2,2,1)", "", 3)]
    [InlineData("=MODE.SNGL(1,2,3)", "", "#N/A")]
    [InlineData("=MODE.SNGL(C1:G1)", "1|2|2|3|2", 2)]
    [InlineData("=MODE.SNGL(C1:G1)", "1|x|1|x|2", 1)]
    [InlineData("=MODE.SNGL(C1:G1)", "", "#N/A")]
    [InlineData("=MODE.SNGL(C1:G1)", "1|#N/A|1|2|2", "#N/A")]
    [InlineData("=MODE.SNGL(C1:G1)", "TRUE|TRUE|1|2|2", 2)]
    [InlineData("=MODE.SNGL(1,\"1\",2)", "", "#N/A")]
    [InlineData("=MODE.SNGL(1,TRUE,2)", "", "#N/A")]
    [InlineData("=MODE.SNGL(1,\"x\",1)", "", 1)]
    [InlineData("=MODE.SNGL(1,,1)", "", "#VALUE!")]
    [InlineData("=MODE.SNGL(0,1,)", "", "#VALUE!")]
    [InlineData("=MODE.SNGL(0.1,0.2,0.1+0.1,0.2)", "", 0.2)]
    public void ModeSngl_IsTheFirstOfTheNumbersThatAppearMost(string formula, string inputs, object expected) =>
        Holds(formula, inputs, expected);

    [Theory]
    [InlineData("=VAR.P(2,4,4,4,5,5,7,9)", "", 4)]
    [InlineData("=STDEV.P(2,4,4,4,5,5,7,9)", "", 2)]
    [InlineData("=VAR.S(1,3)", "", 2)]
    [InlineData("=VAR.P(1,3)", "", 1)]
    [InlineData("=STDEV.P(1,3)", "", 1)]
    [InlineData("=VAR.S(5)", "", "#DIV/0!")]
    [InlineData("=STDEV.S(5)", "", "#DIV/0!")]
    [InlineData("=VAR.P(5)", "", 0)]
    [InlineData("=STDEV.P(5)", "", 0)]
    [InlineData("=VAR.S(C1:G1)", "", "#DIV/0!")]
    [InlineData("=VAR.P(C1:G1)", "", "#DIV/0!")]
    [InlineData("=STDEV.S(3,3,3)", "", 0)]
    [InlineData("=VAR.S(C1:G1)", "1|x|3|TRUE|5", 4)]
    [InlineData("=STDEV.S(C1:G1)", "1|x|3|TRUE|5", 2)]
    [InlineData("=VAR.S(1,\"3\",5)", "", 4)]
    [InlineData("=STDEV.P(1,\"x\",5)", "", "#VALUE!")]
    [InlineData("=STDEV.S(C1:G1)", "1|#N/A|3|#DIV/0!|5", "#N/A")]
    public void TheSpread_IsASamplesOrAWholePopulations(string formula, string inputs, object expected) =>
        Holds(formula, inputs, expected);

    [Fact]
    public void TheSpreadOfASample_IsOverOneLessThanItsCount()
    {
        var sheet = FormulaTestSheet.Of("");

        sheet.Evaluate("=VAR.S(2,4,4,4,5,5,7,9)").Number.Should().BeApproximately(32d / 7, 1e-12);
        sheet.Evaluate("=STDEV.S(2,4,4,4,5,5,7,9)").Number.Should().BeApproximately(Math.Sqrt(32d / 7), 1e-12);
        sheet.Evaluate("=VAR.P(1,3,5)").Number.Should().BeApproximately(8d / 3, 1e-12);
    }

    [Theory]
    [InlineData("=LARGE(C1:G1,1)", Large, 9)]
    [InlineData("=LARGE(C1:G1,2)", Large, 7)]
    [InlineData("=LARGE(C1:G1,5)", Large, 1)]
    [InlineData("=LARGE(C1:G1,0)", Large, "#NUM!")]
    [InlineData("=LARGE(C1:G1,6)", Large, "#NUM!")]
    [InlineData("=LARGE(C1:G1,-1)", Large, "#NUM!")]
    [InlineData("=LARGE(C1:G1,1.5)", Large, 7)]
    [InlineData("=LARGE(C1:G1,1.1)", Large, 7)]
    [InlineData("=LARGE(C1:G1,\"2\")", Large, 7)]
    [InlineData("=LARGE(C1:G1,\"x\")", Large, "#VALUE!")]
    [InlineData("=LARGE(C1:G1,TRUE)", Large, 9)]
    [InlineData("=LARGE(C1:G1,2)", "5|x|9|TRUE|7", 7)]
    [InlineData("=LARGE(C1:G1,1)", "", "#NUM!")]
    [InlineData("=LARGE(C1:G1,1)", "5|#N/A|9|3|7", "#N/A")]
    [InlineData("=LARGE(C1:G1,2)", "9|9|3|3|1", 9)]
    [InlineData("=LARGE(C1:G1,3)", "9|9|3|3|1", 3)]
    [InlineData("=LARGE(C1,1)", "4", 4)]
    [InlineData("=LARGE(C1:F1,G1)", "5|1|9|3|2", 5)]
    [InlineData("=LARGE(C1:D3,3)", "1|9;3|5;7|x", 5)]
    [InlineData("=LARGE((C1:E1=\"a\")*F1:H1,2)", "a|b|a|1|9|3", 1)]
    [InlineData("=SMALL(IF(C1:E1=\"a\",F1:H1),2)", "a|b|a|5|1|3", 5)]
    [InlineData("=SMALL(C1:G1,1)", Large, 1)]
    [InlineData("=SMALL(C1:G1,2)", Large, 3)]
    [InlineData("=SMALL(C1:G1,5)", Large, 9)]
    [InlineData("=SMALL(C1:G1,6)", Large, "#NUM!")]
    [InlineData("=SMALL(C1:G1,1.5)", Large, 1)]
    [InlineData("=SMALL(C1:G1,5.5)", Large, "#NUM!")]
    [InlineData("=SMALL(C1:G1,0.5)", Large, "#NUM!")]
    [InlineData("=SMALL(C1:E1,2)", "d:2024-03-01|d:2024-01-01|d:2024-02-01", 45323)]
    public void LargeAndSmall_AnswerTheKthNumber(string formula, string inputs, object expected) =>
        Holds(formula, inputs, expected);

    [Theory]
    [InlineData("=RANK.EQ(C1,C1:G1)", Large, 3)]
    [InlineData("=RANK.EQ(9,C1:G1)", Large, 1)]
    [InlineData("=RANK.EQ(5,C1:G1,0)", Large, 3)]
    [InlineData("=RANK.EQ(1,C1:G1,1)", Large, 1)]
    [InlineData("=RANK.EQ(9,C1:G1,1)", Large, 5)]
    [InlineData("=RANK.EQ(1,C1:G1,-5)", Large, 1)]
    [InlineData("=RANK.EQ(1,C1:G1,TRUE)", Large, 1)]
    [InlineData("=RANK.EQ(1,C1:G1,\"x\")", Large, "#VALUE!")]
    [InlineData("=RANK.EQ(5,C1:G1)", "5|5|9|3|7", 3)]
    [InlineData("=RANK.EQ(3,C1:G1)", "5|5|9|3|7", 5)]
    [InlineData("=RANK.EQ(4,C1:G1)", Large, "#N/A")]
    [InlineData("=RANK.EQ(5,C1:G1)", "5|x|9|TRUE|7", 3)]
    [InlineData("=RANK.EQ(\"5\",C1:G1)", Large, 3)]
    [InlineData("=RANK.EQ(\"x\",C1:G1)", Large, "#VALUE!")]
    [InlineData("=RANK.EQ(NA(),C1:G1)", Large, "#N/A")]
    [InlineData("=RANK.EQ(5,C1:G1)", "5|#N/A|9|3|7", "#N/A")]
    [InlineData("=RANK.EQ(5,C1:G1)", "", "#N/A")]
    [InlineData("=RANK.EQ(-3,C1:G1)", "-5|-1|-9|-3|-7", 2)]
    [InlineData("=RANK.EQ(0.3,C1:F1)", "0.1|0.2|0.3|=0.1+0.2", 2)]
    [InlineData("=RANK.EQ(5,C1)", "5", 1)]
    [InlineData("=RANK.EQ(C1,D1:F1)", "t:5|5|6|7", 3)]
    [InlineData("=RANK.EQ(C1,C1:C4)", "5;1;9;3", 2)]
    [InlineData("=RANK.EQ(5,C1:D3)", "1|9;3|5;7|x", 3)]
    public void RankEq_SaysWhereANumberStands(string formula, string inputs, object expected) =>
        Holds(formula, inputs, expected);

    [Theory]
    [InlineData("=SUMPRODUCT(C1:E1,F1:H1)", "1|2|3|4|5|6", 32)]
    [InlineData("=SUMPRODUCT(C1:E1)", "1|2|3", 6)]
    [InlineData("=SUMPRODUCT(C1:D1,E1:F1,G1:H1)", "1|2|3|4|5|6", 63)]
    [InlineData("=SUMPRODUCT(C1:E1,F1:G1)", "1|2|3|4|5", "#VALUE!")]
    [InlineData("=SUMPRODUCT(C1:E1,F1:F1)", "1|2|3|4", "#VALUE!")]
    [InlineData("=SUMPRODUCT(C1:E1,F1:H1)", "1|x|3|4|5|6", 22)]
    [InlineData("=SUMPRODUCT(C1:E1,F1:H1)", "1|TRUE|3|4|5|6", 22)]
    [InlineData("=SUMPRODUCT(C1:E1,F1:H1)", "1||3|4|5|6", 22)]
    [InlineData("=SUMPRODUCT(C1:E1,F1:H1)", "1|#N/A|3|4|5|6", "#N/A")]
    [InlineData("=SUMPRODUCT(2,3)", "", 6)]
    [InlineData("=SUMPRODUCT(2,\"3\")", "", 0)]
    [InlineData("=SUMPRODUCT(2,C1:E1)", "1|2|3", "#VALUE!")]
    [InlineData("=SUMPRODUCT(2,NA())", "", "#N/A")]
    [InlineData("=SUMPRODUCT(C1:E1,F1:H1)", "-1|2|-3|4|-5|6", -32)]
    [InlineData("=SUMPRODUCT(C1,D1)", "3|4", 12)]
    [InlineData("=SUMPRODUCT(C1:E1)", "", 0)]
    [InlineData("=SUMPRODUCT(C1:C3,D1:D3)", "1|4;2|5;3|6", 32)]
    [InlineData("=SUMPRODUCT(C1:D2,E1:F2)", "1|2|5|6;3|4|7|8", 70)]
    [InlineData("=SUMPRODUCT(C1:D2,E1:E2)", "1|2|5;3|4|7", "#VALUE!")]
    [InlineData("=SUMPRODUCT(C1:D2)", "1|2;3|x", 6)]
    public void SumProduct_MultipliesPlaceByPlace(string formula, string inputs, object expected) =>
        Holds(formula, inputs, expected);

    [Theory]
    [InlineData("=SUMPRODUCT((C1:E1=\"a\")*F1:H1)", "a|b|a|1|2|3", 4)]
    [InlineData("=SUMPRODUCT((C1:E1=\"a\")*(F1:H1>1))", "a|b|a|1|2|3", 1)]
    [InlineData("=SUMPRODUCT((C1:E1=\"a\")*(F1:H1>1)*I1:K1)", "a|b|a|1|2|3|10|20|30", 30)]
    [InlineData("=SUMPRODUCT(((C1:E1=\"a\")+(C1:E1=\"b\")>0)*F1:H1)", "a|b|c|1|2|3", 3)]
    [InlineData("=SUMPRODUCT((C1:E1=\"a\")*1,F1:H1)", "a|b|a|1|2|3", 4)]
    [InlineData("=SUMPRODUCT(--(C1:E1>1))", "1|2|3", 2)]
    [InlineData("=SUMPRODUCT(--(C1:E1=\"a\"),F1:H1)", "a|b|a|1|2|3", 4)]
    [InlineData("=SUMPRODUCT(C1:E1>1)", "1|2|3", 0)]
    [InlineData("=SUMPRODUCT(C1:E1*2)", "1|2|3", 12)]
    [InlineData("=SUMPRODUCT(10-C1:E1)", "1|2|3", 24)]
    [InlineData("=SUMPRODUCT(C1:E1*F1:H1)", "1|x|3|4|5|6", "#VALUE!")]
    [InlineData("=SUMPRODUCT(C1:E1/F1:H1)", "1|2|3|2|0|6", "#DIV/0!")]
    [InlineData("=SUMPRODUCT(C1:E1^2)", "1|2|3", 14)]
    [InlineData("=SUMPRODUCT(C1:E1%)", "100|200|300", 6)]
    [InlineData("=SUMPRODUCT(--(C1:E1&F1:H1=\"a1\"))", "a|b|a|1|2|1", 2)]
    [InlineData("=SUMPRODUCT(--(C1:G1=\"\"))", "a||b||", 3)]
    [InlineData("=SUMPRODUCT((C1:E1>0)*F1:G1)", "1|2|3|4|5", "#N/A")]
    [InlineData("=SUMPRODUCT((C1:E1>=DATE(2024,2,1))*F1:H1)", "d:2024-01-31|d:2024-02-01|d:2024-03-01|1|2|3", 5)]
    [InlineData("=SUMPRODUCT(LEN(C1:E1))", "abc|d|ef", 6)]
    [InlineData("=SUMPRODUCT(--ISNUMBER(C1:E1))", "1|x|3", 2)]
    [InlineData("=SUMPRODUCT(ROUND(C1:E1,0))", "1.4|2.6|3.5", 8)]
    [InlineData("=SUMPRODUCT(1/COUNTIF(C1:G1,C1:G1))", "a|b|a|c|b", 3)]
    [InlineData("=SUMPRODUCT(IF(C1:E1>1,C1:E1,0))", "1|2|3", 5)]
    [InlineData("=SUMPRODUCT(C1:D1*E1:E2)", "1|2|10;||20", 90)]
    [InlineData("=SUMPRODUCT((C1:C3=\"a\")*D1:D3)", "a|1;b|2;a|3", 4)]
    public void SumProduct_ReadsItsArgumentsPlaceByPlace(string formula, string inputs, object expected) =>
        Holds(formula, inputs, expected);

    [Fact]
    public void SumProductOverAWholeColumn_CountsItsEmptyCells()
    {
        var sheet = FormulaTestSheet.Of("a;b;a");

        sheet.Evaluate("=SUMPRODUCT(--(C:C=\"\"))").Should().Be(SheetValue.FromNumber(1048573));
    }
}
