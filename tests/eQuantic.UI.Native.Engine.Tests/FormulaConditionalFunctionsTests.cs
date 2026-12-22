using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The conditional functions (#989): each over the inputs of its rows of <c>formulas.fixture.tsv</c>, which stands from
/// C1 on (<see cref="FormulaTestSheet"/>). Excel's save of the fixture is the authority on every answer.
/// </summary>
public class FormulaConditionalFunctionsTests
{
    private const string Five = "1|2|3|2|5";

    private static void Holds(string formula, string inputs, object expected) =>
        FormulaTestSheet.Of(inputs).Evaluate(formula).Should().Be(FormulaTestSheet.Value(expected), formula + " over " + inputs);

    [Theory]
    [InlineData("=SUMIF(C1:G1,2)", Five, 4)]
    [InlineData("=SUMIF(C1:G1,\"2\")", Five, 4)]
    [InlineData("=SUMIF(C1:G1,\">2\")", Five, 8)]
    [InlineData("=SUMIF(C1:G1,\">=2\")", Five, 12)]
    [InlineData("=SUMIF(C1:G1,\"<3\")", Five, 5)]
    [InlineData("=SUMIF(C1:G1,\"<=2\")", Five, 5)]
    [InlineData("=SUMIF(C1:G1,\"<>2\")", Five, 9)]
    [InlineData("=SUMIF(C1:G1,\"=2\")", Five, 4)]
    [InlineData("=SUMIF(C1:F1,\"<>a\",G1:J1)", "a|b|1|a||2|3|4", 5)]
    [InlineData("=SUMIF(C1:F1,\"a\",G1:J1)", "a|b|a|c|1|2|3|4", 4)]
    // The sum range is read in the range's shape from its own first cell, whatever its size.
    [InlineData("=SUMIF(C1:F1,\"a\",G1:H1)", "a|b|a|a|1|2", 1)]
    [InlineData("=SUMIF(C1:F1,\"a\",G1)", "a|b|a|a|1|2|3|4", 8)]
    [InlineData("=SUMIF(C1:E1,\"a\",D1:F1)", "a|b|a|10|20|30", 10)]
    [InlineData("=SUMIF(C1:E1,\"a\",F1:F3)", "a|b|a|1;|||2;|||3", 1)]
    public void SumIf_AddsWhatStandsWhereTheRangeMeetsTheCriteria(string formula, string inputs, object expected) =>
        Holds(formula, inputs, expected);

    [Theory]
    [InlineData("=SUMIF(C1:F1,\"a*\",G1:J1)", "abc|bcd|a|xa|1|2|3|4", 4)]
    [InlineData("=SUMIF(C1:F1,\"a*c\",G1:J1)", "abc|ac|abd|a*c|1|2|3|4", 7)]
    [InlineData("=SUMIF(C1:F1,\"a?c\",G1:J1)", "abc|ac|aXc|abbc|1|2|3|4", 4)]
    [InlineData("=SUMIF(C1:F1,\"??\",G1:J1)", "ab|a|abc|xy|1|2|3|4", 5)]
    [InlineData("=SUMIF(C1:F1,\"a~*\",G1:J1)", "a*|ab|a*|a|1|2|3|4", 4)]
    [InlineData("=SUMIF(C1:F1,\"a~?\",G1:J1)", "a?|ab|a?|a|1|2|3|4", 4)]
    [InlineData("=SUMIF(C1:F1,\"a~~\",G1:J1)", "a~|ab|a~~|a|1|2|3|4", 3)]
    [InlineData("=SUMIF(C1:F1,\"~a\",G1:J1)", "a|~a|a~|b|1|2|3|4", 2)]
    [InlineData("=SUMIF(C1:F1,\"~a*\",G1:J1)", "ab|~a|a~|b|1|2|3|4", 4)]
    [InlineData("=COUNTIF(C1:F1,\">\")", "a|1||TRUE", 0)]
    [InlineData("=COUNTIF(C1:F1,\"<=\")", "a|1||TRUE", 0)]
    [InlineData("=SUMIF(C1:F1,\"1*\",G1:J1)", "123|t:123|1|10|1|2|3|4", 2)]
    [InlineData("=SUMIF(C1:F1,\"<>a*\",G1:J1)", "abc|b|ax|c|1|2|3|4", 6)]
    [InlineData("=SUMIF(C1:F1,\"A\",G1:J1)", "a|A|b|a|1|2|3|4", 7)]
    [InlineData("=SUMIF(C1:F1,\"\",G1:J1)", "a||=\"\"|b|1|2|3|4", 5)]
    [InlineData("=SUMIF(C1:F1,\"=\",G1:J1)", "a||=\"\"|b|1|2|3|4", 2)]
    [InlineData("=SUMIF(C1:F1,\"<>\",G1:J1)", "a||=\"\"|b|1|2|3|4", 8)]
    [InlineData("=SUMIF(C1:F1,G1,H1:K1)", "1|2|1|3|1|10|20|30|40", 40)]
    [InlineData("=SUMIF(C1:F1,\">\"&G1,H1:K1)", "1|2|3|4|2|10|20|30|40", 70)]
    [InlineData("=SUMIF(C1:F1,G1,H1:K1)", "0||1|0||10|20|30|40", 50)]
    [InlineData("=SUMIF(C1:F1,TRUE,G1:J1)", "TRUE|FALSE|TRUE|1|1|2|3|4", 4)]
    [InlineData("=SUMIF(C1:F1,\"TRUE\",G1:J1)", "TRUE|FALSE|TRUE|1|1|2|3|4", 4)]
    [InlineData("=SUMIF(C1:F1,#N/A,G1:J1)", "#N/A|#DIV/0!|#N/A|1|1|2|3|4", 4)]
    [InlineData("=SUMIF(C1:F1,\">b\",G1:J1)", "a|b|c|d|1|2|3|4", 7)]
    [InlineData("=SUMIF(C1:F1,\">b\",G1:J1)", "a|5|c|TRUE|1|2|3|4", 3)]
    [InlineData("=SUMIF(C1:F1,\">1\",G1:J1)", "t:5|2|x|t:7|1|2|3|4", 2)]
    [InlineData("=SUMIF(C1:F1,1,G1:J1)", "t:1|1|x|1|1|2|3|4", 7)]
    [InlineData("=SUMIF(C1:F1,\">\"&DATE(2024,1,31),G1:J1)", "d:2024-01-30|d:2024-01-31|d:2024-02-01|d:2024-03-01|1|2|3|4", 7)]
    [InlineData("=SUMIF(C1:F1,\">1/31/2024\",G1:J1)", "d:2024-01-30|d:2024-01-31|d:2024-02-01|d:2024-03-01|1|2|3|4", 7)]
    [InlineData("=SUMIF(C1:F1,\"1/31/2024\",G1:J1)", "d:2024-01-30|d:2024-01-31|d:2024-02-01|d:2024-03-01|1|2|3|4", 2)]
    [InlineData("=SUMIF(C1:F1,\"1.5\",G1:J1)", "1.5|2|1.5|t:1.5|1|2|3|4", 8)]
    [InlineData("=SUMIF(C1:F1,\"50%\",G1:J1)", "0.5|2|0.5|1|1|2|3|4", 4)]
    [InlineData("=SUMIF(C1:F1,\">=1E+30\",G1:J1)", "1E+30|1|2E+30|0|1|2|3|4", 4)]
    [InlineData("=SUMIF(C1:F1,0.3,G1:J1)", "=0.1+0.2|0.3|0.30000000000000004|0.31|1|2|3|4", 6)]
    public void ACriteria_IsReadAsExcelReadsIt(string formula, string inputs, object expected) =>
        Holds(formula, inputs, expected);

    [Theory]
    [InlineData("=SUMIF(C1:F1,\">1\",G1:J1)", "#N/A|2|3|#DIV/0!|1|2|3|4", 5)]
    [InlineData("=SUMIF(C1:F1,\">1\",G1:J1)", "1|2|3|4|1|#N/A|3|4", "#N/A")]
    [InlineData("=SUMIF(C1:F1,\">1\",G1:J1)", "1|2|3|4|#N/A|2|3|4", 9)]
    [InlineData("=SUMIF(C1:F1,\">0\",G1:J1)", "1|2|3|4|x|2|TRUE|4", 6)]
    [InlineData("=SUMIF(C1:F1,\">0\")", "1|x|3|4", 8)]
    [InlineData("=SUMIF(C1:F1,\"x\")", "1|x|3|x", 0)]
    [InlineData("=SUMIF(C1,\">0\")", "5", 5)]
    [InlineData("=SUMIF(C1,\">9\",D1)", "5|7", 0)]
    [InlineData("=SUMIF(C1:F1,\">0\")", "", 0)]
    [InlineData("=SUMIF(C1:D3,\">1\",E1:F3)", "1|2|10|20;3|4|30|40;5|0|50|60", 140)]
    public void SumIf_SumsNumbersAlone_AndReadsAnErrorOnlyWhereItAdds(string formula, string inputs, object expected) =>
        Holds(formula, inputs, expected);

    [Theory]
    [InlineData("=COUNTIF(C1:G1,2)", Five, 2)]
    [InlineData("=COUNTIF(C1:G1,\"2\")", Five, 2)]
    [InlineData("=COUNTIF(C1:G1,\">2\")", Five, 2)]
    [InlineData("=COUNTIF(C1:G1,\">=2\")", Five, 4)]
    [InlineData("=COUNTIF(C1:G1,\"<2\")", Five, 1)]
    [InlineData("=COUNTIF(C1:G1,\"<=2\")", Five, 3)]
    [InlineData("=COUNTIF(C1:G1,\"<>2\")", Five, 3)]
    [InlineData("=COUNTIF(C1:G1,\"<>a\")", "a|b|1||a", 3)]
    [InlineData("=COUNTIF(C1:G1,\"a\")", "a|A|b|a|1", 3)]
    [InlineData("=COUNTIF(C1:G1,\"=a\")", "a|A|b|a|1", 3)]
    [InlineData("=COUNTIF(C1:G1,\"a*\")", "abc|a|bca|ab|1", 3)]
    [InlineData("=COUNTIF(C1:G1,\"*\")", "abc||=\"\"|1|x", 3)]
    [InlineData("=COUNTIF(C1:G1,\"?*\")", "abc||=\"\"|1|x", 2)]
    [InlineData("=COUNTIF(C1:G1,\"a?\")", "ab|a|abc|ax|1", 2)]
    [InlineData("=COUNTIF(C1:G1,\"a~*\")", "a*|ab|a*|a|1", 2)]
    [InlineData("=COUNTIF(C1:G1,\"~?\")", "?|a|??|1|?", 2)]
    [InlineData("=COUNTIF(C1:G1,\"*b*\")", "abc|b|xyz|B|1", 3)]
    [InlineData("=COUNTIF(C1:G1,\"\")", "a||=\"\"|1|", 3)]
    [InlineData("=COUNTIF(C1:G1,\"=\")", "a||=\"\"|1|", 2)]
    [InlineData("=COUNTIF(C1:G1,\"<>\")", "a||=\"\"|1|", 3)]
    [InlineData("=COUNTIF(C1:G1,\"\")", "", 5)]
    [InlineData("=COUNTIF(C1:G1,0)", "||0||", 1)]
    [InlineData("=COUNTIF(C1:G1,TRUE)", "TRUE|FALSE|1|TRUE|x", 2)]
    [InlineData("=COUNTIF(C1:G1,#N/A)", "#N/A|#DIV/0!|1|#N/A|x", 2)]
    [InlineData("=COUNTIF(C1:G1,\"#DIV/0!\")", "#N/A|#DIV/0!|1|#N/A|x", 1)]
    [InlineData("=COUNTIF(C1:G1,\">0\")", "#N/A|1|2|#DIV/0!|x", 2)]
    [InlineData("=COUNTIF(C1:G1,\">=\"&DATE(2024,2,1))", "d:2024-01-30|d:2024-02-01|d:2024-03-01|x|", 2)]
    [InlineData("=COUNTIF(C1:G1,\"<2/1/2024\")", "d:2024-01-30|d:2024-02-01|d:2024-03-01|x|", 1)]
    [InlineData("=COUNTIF(C1:F1,G1)", "1|2|1|x|1", 2)]
    [InlineData("=COUNTIF(C1:F1,G1)", "a|A|b|a|a", 3)]
    [InlineData("=COUNTIF(C1:F1,G1&\"*\")", "ab|ac|b|a|a", 3)]
    [InlineData("=COUNTIF(C1:F1,G1)", "#N/A|1|#N/A|x|#N/A", 2)]
    [InlineData("=COUNTIF(C1:F1,G1)", "0||1|x|", 1)]
    [InlineData("=COUNTIF(C1:G1,1)", "t:1|1|x|1.0|", 3)]
    [InlineData("=COUNTIF(C1:G1,\">0\")", "t:5|3|x|-1|", 1)]
    [InlineData("=COUNTIF(C1,\"a\")", "a", 1)]
    [InlineData("=COUNTIF(C1:C4,\">1\")", "1;2;3;x", 2)]
    [InlineData("=COUNTIF(C1:D3,\"a\")", "a|b;a|a;c|d", 3)]
    [InlineData("=COUNTIF(C1:D3,\"\")", "a|;|a;c|d", 2)]
    public void CountIf_CountsThePlacesThatMeetTheCriteria(string formula, string inputs, object expected) =>
        Holds(formula, inputs, expected);

    [Theory]
    [InlineData("=COUNTIFS(C1:F1,\">1\")", "1|2|3|4", 3)]
    [InlineData("=COUNTIFS(C1:F1,\">1\",G1:J1,\"a\")", "1|2|3|4|a|a|b|a", 2)]
    [InlineData("=COUNTIFS(C1:G1,\">=2\",C1:G1,\"<=4\")", "1|2|3|4|5", 3)]
    [InlineData("=COUNTIFS(C1:F1,\">0\",G1:J1,\"<>b\",C1:F1,\"<4\")", "1|2|3|4|a|b|a|a", 2)]
    [InlineData("=COUNTIFS(C1:F1,\">9\",G1:J1,\"a\")", "1|2|3|4|a|a|b|a", 0)]
    [InlineData("=COUNTIFS(C1:F1,\">1\",G1:H1,\"a\")", "1|2|3|4|a|a", "#VALUE!")]
    [InlineData("=COUNTIFS(C1:E1,\">1\",F1:F1,\"a\")", "1|2|3|a", "#VALUE!")]
    [InlineData("=COUNTIFS(C1:F1,\"a\",C1:F1,\"a\")", "a|b|a|c", 2)]
    [InlineData("=COUNTIFS(C1:F1,\"a*\",G1:J1,\"?\")", "ab|ac|b|a|x|yy|z|w", 2)]
    [InlineData("=COUNTIFS(C1:F1,\"\",G1:J1,\"\")", "a||b||x|||y", 1)]
    [InlineData("=COUNTIFS(C1:F1,\">0\",G1:J1,\"<>#N/A\")", "1|2|3|4|a|#N/A|b|#DIV/0!", 3)]
    [InlineData("=COUNTIFS(C1:F1,K1,G1:J1,\">\"&H1)", "1|2|1|1|a|b|a|c|2", 0)]
    [InlineData("=COUNTIFS(C1:F1,#N/A,G1:J1,1)", "#N/A|1|#N/A|2|1|1|2|1", 1)]
    [InlineData("=COUNTIFS(C1:F1,\">=\"&DATE(2024,1,31),C1:F1,\"<\"&DATE(2024,3,1))", "d:2024-01-30|d:2024-01-31|d:2024-02-29|d:2024-03-01", 2)]
    [InlineData("=COUNTIFS(C1,\">1\",D1,\"a\")", "2|a", 1)]
    [InlineData("=COUNTIFS(C1:C4,\">1\",D1:D4,\"a\")", "1|a;2|a;3|b;4|a", 2)]
    [InlineData("=COUNTIFS(C1:D3,\">1\",E1:F3,\"a\")", "1|2|a|a;3|4|b|a;5|0|a|a", 3)]
    [InlineData("=COUNTIFS(C1:D2,\">1\",E1:E2,\"a\")", "1|2|a;3|4|b", "#VALUE!")]
    [InlineData("=COUNTIFS(C1:F1,\">1\",G1:J1)", "1|2|3|4", "#VALUE!")]
    public void CountIfs_CountsThePlacesThatMeetEveryPair(string formula, string inputs, object expected) =>
        Holds(formula, inputs, expected);

    [Theory]
    [InlineData("=SUMIFS(G1:J1,C1:F1,\">1\")", "1|2|3|4|10|20|30|40", 90)]
    [InlineData("=SUMIFS(G1:J1,C1:F1,\">1\",C1:F1,\"<4\")", "1|2|3|4|10|20|30|40", 50)]
    [InlineData("=SUMIFS(G1:J1,C1:F1,\"a\",C1:F1,\"<>b\")", "a|b|a|c|1|2|3|4", 4)]
    [InlineData("=SUMIFS(G1:J1,C1:F1,\">9\")", "1|2|3|4|10|20|30|40", 0)]
    [InlineData("=SUMIFS(G1:J1,C1:E1,\">1\")", "1|2|3|4|10|20|30|40", "#VALUE!")]
    [InlineData("=SUMIFS(G1:J1,C1:F1,\">1\",C1:E1,\"<4\")", "1|2|3|4|10|20|30|40", "#VALUE!")]
    [InlineData("=SUMIFS(G1:J1,C1:F1,\"a*\",C1:F1,\"*c\")", "abc|ab|ac|c|1|2|3|4", 4)]
    [InlineData("=SUMIFS(G1:J1,C1:F1,\">1\")", "1|2|3|4|10|#N/A|30|40", "#N/A")]
    [InlineData("=SUMIFS(G1:J1,C1:F1,\">1\")", "1|2|3|4|#N/A|20|30|40", 90)]
    [InlineData("=SUMIFS(G1:J1,C1:F1,\">1\")", "1|2|3|4|10|x|TRUE|40", 40)]
    [InlineData("=SUMIFS(G1:J1,C1:F1,\">1\")", "1|#N/A|3|4|10|20|30|40", 70)]
    [InlineData("=SUMIFS(G1:J1,C1:F1,\"\")", "1||3||10|20|30|40", 60)]
    [InlineData("=SUMIFS(G1:J1,C1:F1,\">=\"&DATE(2024,2,1),C1:F1,\"<=\"&DATE(2024,2,29))", "d:2024-01-31|d:2024-02-01|d:2024-02-29|d:2024-03-01|1|2|3|4", 5)]
    [InlineData("=SUMIFS(G1:J1,C1:F1,K1)", "1|2|1|3|10|20|30|40|1", 40)]
    [InlineData("=SUMIFS(C1:F1,C1:F1,\">1\",C1:F1,\"<4\")", "1|2|3|4", 5)]
    [InlineData("=SUMIFS(D1,C1,\">1\")", "2|5", 5)]
    [InlineData("=SUMIFS(E1:E4,C1:C4,\"a\",D1:D4,\">1\")", "a|1|10;a|2|20;b|3|30;a|4|40", 60)]
    [InlineData("=SUMIFS(E1:F2,C1:D2,\">1\")", "1|2|10|20;3|4|30|40", 90)]
    [InlineData("=SUMIFS(C1:D1,E1:E2,\">0\")", "1|2|1;||2", "#VALUE!")]
    public void SumIfs_AddsWhereEveryPairIsMet(string formula, string inputs, object expected) =>
        Holds(formula, inputs, expected);

    [Theory]
    [InlineData("=AVERAGEIF(C1:F1,\">1\")", "1|2|3|4", 3)]
    [InlineData("=AVERAGEIF(C1:F1,\"a\",G1:J1)", "a|b|a|c|10|20|30|40", 20)]
    [InlineData("=AVERAGEIF(C1:F1,\">9\")", "1|2|3|4", "#DIV/0!")]
    [InlineData("=AVERAGEIF(C1:F1,\">0\")", "1|x|3|TRUE", 2)]
    [InlineData("=AVERAGEIF(C1:F1,\"a\",G1:J1)", "a|a|a|b|10|x||40", 10)]
    [InlineData("=AVERAGEIF(C1:F1,\"a\",G1:J1)", "a|a|b|b|10|#N/A|30|40", "#N/A")]
    [InlineData("=AVERAGEIF(C1:F1,\"a\",G1:J1)", "a|b|b|b|||30|40", "#DIV/0!")]
    [InlineData("=AVERAGEIF(C1:F1,\"a*\",G1:J1)", "ab|ac|b|a|1|2|3|6", 3)]
    [InlineData("=AVERAGEIF(C1:F1,\"\",G1:J1)", "a||b||1|2|3|4", 3)]
    [InlineData("=AVERAGEIF(C1:F1,\">1\")", "#N/A|2|3|#DIV/0!", 2.5)]
    [InlineData("=AVERAGEIF(C1:F1,\"a\",G1:H1)", "a|b|a|a|2|4", 2)]
    [InlineData("=AVERAGEIFS(G1:J1,C1:F1,\">1\")", "1|2|3|4|10|20|30|40", 30)]
    [InlineData("=AVERAGEIFS(G1:J1,C1:F1,\">1\",C1:F1,\"<4\")", "1|2|3|4|10|20|30|40", 25)]
    [InlineData("=AVERAGEIFS(G1:J1,C1:F1,\">9\")", "1|2|3|4|10|20|30|40", "#DIV/0!")]
    [InlineData("=AVERAGEIFS(G1:J1,C1:E1,\">1\")", "1|2|3|4|10|20|30|40", "#VALUE!")]
    [InlineData("=AVERAGEIFS(G1:J1,C1:F1,\">0\")", "1|2|3|4|10|x|30|", 20)]
    [InlineData("=AVERAGEIFS(G1:J1,C1:F1,\">0\")", "1|2|3|4|a|b|c|d", "#DIV/0!")]
    [InlineData("=AVERAGEIFS(E1:E4,C1:C4,\"a\",D1:D4,\">1\")", "a|1|10;a|2|20;b|3|30;a|4|40", 30)]
    public void AverageIf_AndAverageIfs_MeanWhatTheyMeet(string formula, string inputs, object expected) =>
        Holds(formula, inputs, expected);

    [Theory]
    [InlineData("=MAXIFS(G1:J1,C1:F1,\"a\")", "a|b|a|c|10|50|30|40", 30)]
    [InlineData("=MAXIFS(G1:J1,C1:F1,\"z\")", "a|b|a|c|10|50|30|40", 0)]
    [InlineData("=MAXIFS(G1:J1,C1:F1,\">1\",C1:F1,\"<4\")", "1|2|3|4|10|20|30|40", 30)]
    [InlineData("=MAXIFS(G1:J1,C1:F1,\"a\")", "a|a|b|b|-10|-5|30|40", -5)]
    [InlineData("=MAXIFS(G1:J1,C1:F1,\"a\")", "a|a|a|b|x|5|TRUE|40", 5)]
    [InlineData("=MAXIFS(G1:J1,C1:F1,\"a\")", "a|a|b|b|x|y|30|40", 0)]
    [InlineData("=MAXIFS(G1:J1,C1:E1,\"a\")", "a|b|a|c|10|50|30|40", "#VALUE!")]
    [InlineData("=MAXIFS(G1:J1,C1:F1,\"a\")", "a|b|a|c|10|#N/A|30|40", 30)]
    [InlineData("=MAXIFS(G1:J1,C1:F1,\"a\")", "a|b|a|c|10|50|#N/A|40", "#N/A")]
    [InlineData("=MINIFS(G1:J1,C1:F1,\"a\")", "a|b|a|c|10|50|30|40", 10)]
    [InlineData("=MINIFS(G1:J1,C1:F1,\">1\",C1:F1,\"<4\")", "1|2|3|4|10|20|30|40", 20)]
    [InlineData("=MINIFS(G1:J1,C1:F1,\"a\")", "a|a|a|b|x|5|TRUE|40", 5)]
    [InlineData("=MINIFS(G1:J1,C1:F1,\"a\")", "a|a|b|b|-10|-5|30|40", -10)]
    [InlineData("=MINIFS(G1:J1,C1:F1,\"z\")", "a|a|b|b|10|5|30|40", 0)]
    public void MaxIfs_AndMinIfs_AnswerTheExtremeOfWhatTheyMeet(string formula, string inputs, object expected) =>
        Holds(formula, inputs, expected);

    [Fact]
    public void ACriteriaLongerThanExcelReads_IsRefused()
    {
        var sheet = FormulaTestSheet.Of("a|b|c|d|e|" + new string('x', 256));

        sheet.Evaluate("=COUNTIF(C1:G1,H1)").Should().Be(FormulaTestSheet.Value("#VALUE!"));
    }

    [Fact]
    public void ARangeThatIsNoReference_IsRefused_AndAnErrorInItsPlaceIsItsOwn()
    {
        var sheet = FormulaTestSheet.Of("1|2");

        sheet.Evaluate("=COUNTIF(5,5)").Should().Be(FormulaTestSheet.Value("#VALUE!"));
        sheet.Evaluate("=COUNTIF(#REF!,5)").Should().Be(FormulaTestSheet.Value("#REF!"));
        sheet.Evaluate("=SUMIFS(C1:D1,NA(),5)").Should().Be(FormulaTestSheet.Value("#N/A"));
    }

    [Fact]
    public void AWholeColumn_IsCountedForWhatItHoldsAndForTheRestOfIt()
    {
        var sheet = FormulaTestSheet.Of("a;;b");

        sheet.Evaluate("=COUNTIF(C:C,\"\")").Should().Be(FormulaTestSheet.Value(1048574));
        sheet.Evaluate("=COUNTIF(C:C,\"<>a\")").Should().Be(FormulaTestSheet.Value(1048575));
        sheet.Evaluate("=COUNTIF(C:C,\"*\")").Should().Be(FormulaTestSheet.Value(2));
    }
}
