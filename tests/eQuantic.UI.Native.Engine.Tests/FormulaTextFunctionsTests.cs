using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;
using static eQuantic.UI.Native.Engine.Tests.FormulaTestExpectation;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>The text functions of tier 2 compute as Excel does (#989), and arithmetic reads an amount of money as a
/// number as <c>VALUE</c> does.</summary>
public class FormulaTextFunctionsTests
{
    [Theory]
    [InlineData("=FIND(\"b\",\"abc\")", 2)]
    [InlineData("=FIND(\"B\",\"abc\")", "#VALUE!")]
    [InlineData("=FIND(\"b\",\"abcb\",3)", 4)]
    [InlineData("=FIND(\"b\",\"abcb\",1.9)", 2)]
    [InlineData("=FIND(\"\",\"abc\",4)", 4)]
    [InlineData("=FIND(\"\",\"abc\",5)", "#VALUE!")]
    [InlineData("=FIND(\"a\",\"\")", "#VALUE!")]
    [InlineData("=FIND(\"\",\"\")", 1)]
    [InlineData("=FIND(\"a\",\"abc\",0)", "#VALUE!")]
    [InlineData("=FIND(\"*\",\"a*b\")", 2)]
    [InlineData("=FIND(\"e\",\"café\")", "#VALUE!")]
    public void Find_TellsCapitalsAndAccentsApart(string formula, object expected) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(Is(expected));

    [Theory]
    [InlineData("=LEN(CONCAT(REPT(\"x\",32766),\"y\"))", 32767)]
    [InlineData("=CONCAT(REPT(\"x\",32767),\"y\")", "#VALUE!")]
    [InlineData("=LEN(CONCATENATE(REPT(\"x\",32766),\"y\"))", 32767)]
    [InlineData("=LEN(CONCATENATE(REPT(\"x\",32767),\"y\"))", 32767)]
    [InlineData("=LEN(REPT(\"x\",32766)&\"y\")", 32767)]
    [InlineData("=LEN(REPT(\"x\",32767)&\"y\"&\"z\")", 32767)]
    public void AJoinedText_PastWhatACellHolds_IsValueOrIsCut(string formula, object expected) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(Is(expected));

    /// <summary>
    /// A function that writes a text as long as a cell holds writes it once (#2212). What is counted is what the evaluation
    /// allocates: the text is 64 KB, and one written again at each character took a gigabyte, for each cell of a range.
    /// </summary>
    [Theory]
    [InlineData("=LEN(REPT(\"x\",32767))", 32767)]
    [InlineData("=LEN(REPT(\"abc\",10922))", 32766)]
    [InlineData("=LEN(PROPER(A1))", 32767)]
    [InlineData("=LEN(SUBSTITUTE(A1,\"a\",\"b\"))", 32767)]
    [InlineData("=LEN(CONCAT(B1:B4000))", 4000)]
    [InlineData("=LEN(TEXTJOIN(\"-\",TRUE,B1:B4000))", 7999)]
    public void ALongText_IsWrittenOnce(string formula, double expected)
    {
        var document = new SheetDocument(5000, 26);
        document.SetValue(new CellRef(0, 0), "a", SheetValue.FromText(new string('a', 32767)));
        for (var row = 0; row < 4000; row++) document.SetValue(new CellRef(row, 1), "b", SheetValue.FromText("b"));
        var evaluator = new FormulaEvaluator(document, FormulaCatalog.Standard);
        var node = FormulaTestSupport.Parse(formula);
        var step = FormulaTestSupport.Step();
        evaluator.Evaluate(node, new CellRef(0, 5), step);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var value = evaluator.Evaluate(node, new CellRef(0, 5), step);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        value.Should().Be(SheetValue.FromNumber(expected));
        allocated.Should().BeLessThan(3_000_000);
    }

    [Theory]
    [InlineData("=REPT(\"ab\",0)", "")]
    [InlineData("=REPT(\"ab\",1)", "ab")]
    [InlineData("=REPT(\"ab\",2)", "abab")]
    [InlineData("=REPT(\"ab\",5)", "ababababab")]
    [InlineData("=REPT(\"ab\",6)", "abababababab")]
    [InlineData("=REPT(\"ab\",7)", "ababababababab")]
    public void Rept_WritesTheTextItsCountOfTimes(string formula, string expected) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(SheetValue.FromText(expected));

    /// <summary>A million places joined one after another would copy what is joined so far a million times.</summary>
    [Fact]
    public void AWholeColumnJoined_StopsAtWhatACellHolds()
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();

        new FormulaTestSupport().Evaluate("=CONCAT(B:B&\"x\")", at: "G9").Should().Be(Is("#VALUE!"));

        clock.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(10));
    }

    [Theory]
    [InlineData("=SEARCH(\"B\",\"abc\")", 2)]
    [InlineData("=SEARCH(\"a*c\",\"xabbc\")", 2)]
    [InlineData("=SEARCH(\"a?c\",\"xabc\")", 2)]
    [InlineData("=SEARCH(\"~*\",\"a*b\")", 2)]
    [InlineData("=SEARCH(\"~b\",\"a~b\")", 3)]
    [InlineData("=SEARCH(\"\",\"\")", "#VALUE!")]
    [InlineData("=SEARCH(\"*\",\"\")", "#VALUE!")]
    [InlineData("=SEARCH(\"\",\"abc\",3)", 3)]
    [InlineData("=SEARCH(\"\",\"abc\",4)", "#VALUE!")]
    [InlineData("=SEARCH(\"a\",\"abc\",4)", "#VALUE!")]
    [InlineData("=SEARCH(\"a\",\"\")", "#VALUE!")]
    [InlineData("=SEARCH(\"e\",\"café\")", "#VALUE!")]
    public void Search_TellsNoCapitalsApart_AndReadsWildcards(string formula, object expected) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(Is(expected));

    [Fact]
    public void TextJoin_JoinsWhatAConditionPicksPlaceByPlace() =>
        new FormulaTestSupport().Has(("A1", "a"), ("A2", "b"), ("A3", "c"), ("C1", "pending"), ("C2", "done"), ("C3", "pending"))
            .Evaluate("=TEXTJOIN(\", \",TRUE,IF(C1:C3=\"pending\",A1:A3,\"\"))").Should().Be(Is("a, c"));

    [Theory]
    [InlineData("=SUBSTITUTE(\"a-b-c\",\"-\",\"+\")", "a+b+c")]
    [InlineData("=SUBSTITUTE(\"a-b-c\",\"-\",\"+\",2)", "a-b+c")]
    [InlineData("=SUBSTITUTE(\"a-b-c\",\"-\",\"+\",3)", "a-b-c")]
    [InlineData("=SUBSTITUTE(\"a-b-c\",\"-\",\"+\",0)", "#VALUE!")]
    [InlineData("=SUBSTITUTE(\"aAa\",\"a\",\"x\")", "xAx")]
    [InlineData("=SUBSTITUTE(\"abc\",\"\",\"x\")", "abc")]
    [InlineData("=SUBSTITUTE(\"aaa\",\"aa\",\"b\")", "ba")]
    [InlineData("=SUBSTITUTE(\"aaaa\",\"aa\",\"b\",2)", "aba")]
    [InlineData("=SUBSTITUTE(\"aaa\",\"a\",\"aa\")", "aaaaaa")]
    [InlineData("=LEN(SUBSTITUTE(REPT(\"a\",20000),\"a\",\"aa\"))", "#VALUE!")]
    public void Substitute_ReplacesEveryOne_OrTheOneItIsAsked(string formula, object expected) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(Is(expected));

    [Theory]
    [InlineData("=REPLACE(\"abcdef\",2,3,\"X\")", "aXef")]
    [InlineData("=REPLACE(\"abc\",2,0,\"X\")", "aXbc")]
    [InlineData("=REPLACE(\"abc\",10,2,\"X\")", "abcX")]
    [InlineData("=REPLACE(\"abc\",2,10,\"X\")", "aX")]
    [InlineData("=REPLACE(\"abc\",0,1,\"X\")", "#VALUE!")]
    [InlineData("=REPLACE(\"abc\",1,-1,\"X\")", "#VALUE!")]
    public void Replace_PutsATextWhereCharactersWere(string formula, object expected) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(Is(expected));

    [Theory]
    [InlineData("=REPT(\"ab\",2.9)", "abab")]
    [InlineData("=REPT(\"ab\",-1)", "#VALUE!")]
    [InlineData("=REPT(\"\",10000000)", "")]
    [InlineData("=LEN(REPT(\"a\",32767))", 32767)]
    [InlineData("=REPT(\"a\",32768)", "#VALUE!")]
    [InlineData("=REPT(\"ab\",16384)", "#VALUE!")]
    [InlineData("=REPT(\"a\",10000000000)", "#VALUE!")]
    public void Rept_WritesATextACountOfTimes_UpToWhatACellHolds(string formula, object expected) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(Is(expected));

    [Theory]
    [InlineData("=EXACT(\"abc\",\"ABC\")", false)]
    [InlineData("=EXACT(1,\"1\")", true)]
    [InlineData("=EXACT(0.1+0.2,0.3)", true)]
    [InlineData("=EXACT(TRUE,1)", false)]
    [InlineData("=EXACT(\"é\",\"e\")", false)]
    public void Exact_ComparesCharacterForCharacter(string formula, object expected) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(Is(expected));

    [Theory]
    [InlineData("=PROPER(\"hELLO wORLD\")", "Hello World")]
    [InlineData("=PROPER(\"o'neil's\")", "O'Neil'S")]
    [InlineData("=PROPER(\"2nd place a1b2c\")", "2Nd Place A1B2C")]
    [InlineData("=PROPER(\"élan ÉCOLE\")", "Élan École")]
    [InlineData("=PROPER(TRUE)", "True")]
    public void Proper_CapitalisesALetterAfterAnythingThatIsNone(string formula, object expected) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(Is(expected));

    [Theory]
    [InlineData("=VALUE(\"1,234.5\")", 1234.5)]
    [InlineData("=VALUE(\"$1,234\")", 1234)]
    [InlineData("=VALUE(\"-$5\")", -5)]
    [InlineData("=VALUE(\"(5)\")", -5)]
    [InlineData("=VALUE(\"($1,234.50)\")", -1234.5)]
    [InlineData("=VALUE(\"$7,01\")", "#VALUE!")]
    [InlineData("=VALUE(\"7,01\")", "#VALUE!")]
    [InlineData("=VALUE(\"12%\")", 0.12)]
    [InlineData("=VALUE(\"1/31/2024\")", 45322)]
    [InlineData("=VALUE(\"3:30 PM\")", 0.6458333333333334)]
    [InlineData("=VALUE(\"\")", "#VALUE!")]
    [InlineData("=VALUE(\"TRUE\")", "#VALUE!")]
    [InlineData("=VALUE(TRUE)", "#VALUE!")]
    [InlineData("=VALUE(\"0x10\")", "#VALUE!")]
    [InlineData("=VALUE(C1)", 0)]
    [InlineData("=\"$5\"+1", 6)]
    [InlineData("=\"(5)\"*2", -10)]
    public void Value_ReadsATextAsArithmeticDoes(string formula, object expected) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(Is(expected));

    [Theory]
    [InlineData("=VALUE(\"R$ 1.234,50\")", 1234.5)]
    [InlineData("=VALUE(\"R$ 7.01\")", "#VALUE!")]
    public void Value_ReadsAnAmountInTheCulturesOwnCurrency(string formula, object expected) =>
        new FormulaTestSupport().Evaluate(formula, "pt-BR").Should().Be(Is(expected));

    [Theory]
    [InlineData("=TEXTJOIN(\"-\",TRUE,\"a\",\"\",\"b\")", "a-b")]
    [InlineData("=TEXTJOIN(\"-\",FALSE,\"a\",\"\",\"b\")", "a--b")]
    [InlineData("=TEXTJOIN(,TRUE,\"a\",\"b\")", "ab")]
    [InlineData("=TEXTJOIN(\",\",,\"a\",\"\",\"b\")", "a,b")]
    [InlineData("=TEXTJOIN(\",\",\"x\",\"a\")", "#VALUE!")]
    [InlineData("=TEXTJOIN(\",\",TRUE,1/0,NA())", "#DIV/0!")]
    [InlineData("=LEN(TEXTJOIN(\"\",TRUE,REPT(\"a\",20000),REPT(\"b\",12767)))", 32767)]
    [InlineData("=TEXTJOIN(\"\",TRUE,REPT(\"a\",20000),REPT(\"b\",12768))", "#VALUE!")]
    [InlineData("=TEXTJOIN(\",\",FALSE,A:A)", "#VALUE!")]
    public void TextJoin_JoinsWithADelimiter(string formula, object expected) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(Is(expected));

    [Fact]
    public void TextJoin_KeepsTheEmptyPlacesOfARange_UnlessItIsToldToIgnoreThem()
    {
        var sheet = new FormulaTestSupport().Has(("C1", "a"), ("E1", "c"), ("C2", "d"));

        sheet.Evaluate("=TEXTJOIN(\",\",FALSE,C1:E2)").Should().Be(Is("a,,c,d,,"));
        sheet.Evaluate("=TEXTJOIN(\",\",TRUE,C1:E2)").Should().Be(Is("a,c,d"));
        sheet.Evaluate("=TEXTJOIN(\"\",FALSE,C:E)").Should().Be(Is("acd"), "an empty delimiter writes nothing around an empty cell");
    }

    [Fact]
    public void TextJoin_UsesARangeOfDelimitersInTurn() =>
        new FormulaTestSupport().Has(("C1", "-"), ("D1", "+"))
            .Evaluate("=TEXTJOIN(C1:D1,TRUE,\"a\",\"b\",\"c\",\"d\")").Should().Be(Is("a-b+c-d"));

    /// <summary>What Excel for the web answered, with C1 <c>-</c>, C2 empty and C3 <c>*</c> (#2776).</summary>
    [Theory]
    [InlineData("=TEXTJOIN(C1:C3,TRUE,\"a\",\"b\",\"c\",\"d\")", "a-bc*d")]
    [InlineData("=TEXTJOIN(C1:C3,FALSE,\"a\",\"b\",\"c\",\"d\")", "a-bc*d")]
    [InlineData("=TEXTJOIN(C1:C3,TRUE,\"a\",\"\",\"c\",\"d\")", "a-cd")]
    [InlineData("=TEXTJOIN(C2,TRUE,\"a\",\"b\")", "ab")]
    [InlineData("=TEXTJOIN(C2:C3,TRUE,\"a\",\"b\",\"c\")", "ab*c")]
    [InlineData("=TEXTJOIN(C1:C3&\"\",TRUE,\"a\",\"b\",\"c\",\"d\")", "a-bc*d")]
    [InlineData("=TEXTJOIN(C1:C4,TRUE,\"a\",\"b\",\"c\",\"d\",\"e\",\"f\")", "a-bc*de-f")]
    [InlineData("=TEXTJOIN(C1:D3,TRUE,\"a\",\"b\",\"c\",\"d\",\"e\",\"f\",\"g\",\"h\")", "a-bcde*fg-h")]
    [InlineData("=TEXTJOIN(C:C,TRUE,\"a\",\"b\",\"c\",\"d\",\"e\")", "a-bc*de")]
    public void TextJoin_AnEmptyDelimiterWritesNothingInItsTurn(string formula, string expected) =>
        new FormulaTestSupport().Has(("C1", "-"), ("C3", "*")).Evaluate(formula).Should().Be(Is(expected));

    /// <summary>An array holds so many characters and no more, on every target: thirty billion of them are what a browser
    /// answers and .NET has no memory for (#2776).</summary>
    [Fact]
    public void AnArrayOfTexts_HoldsAsManyCharactersAsItMay()
    {
        var document = new SheetDocument(10, 5);
        document.SetValue(new CellRef(0, 0), "a", SheetValue.FromText(new string('a', 30000)));
        var evaluator = new FormulaEvaluator(document, FormulaCatalog.Standard);

        evaluator.Evaluate(FormulaTestSupport.Parse("=SUM(LEN(A1&ROW(1:99)))"), new CellRef(5, 4), FormulaTestSupport.Step())
            .Should().Be(Is(99 * 30000 + 9 + 90 * 2));
        evaluator.Evaluate(FormulaTestSupport.Parse("=SUM(LEN(A1&ROW(1:1048576)))"), new CellRef(5, 4), FormulaTestSupport.Step())
            .Should().Be(Is("#NUM!"));
        evaluator.Evaluate(FormulaTestSupport.Parse("=SUM(LEN(REPT(\"a\",ROW(1:1048576))))"), new CellRef(5, 4), FormulaTestSupport.Step())
            .Should().Be(Is("#NUM!"));
    }
}
