using eQuantic.UI.Sheet;
using FluentAssertions;
using Xunit;
using static eQuantic.UI.Native.Engine.Tests.FormulaTestExpectation;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary><c>IFS</c>, <c>SWITCH</c> and <c>XOR</c> compute as Excel does (#989): what each takes, what it never reads,
/// and the errors it answers.</summary>
public class FormulaLogicFunctionsTests
{
    [Theory]
    [InlineData("=IFS(FALSE,\"a\",TRUE,\"b\")", "b")]
    [InlineData("=IFS(FALSE,\"a\",FALSE,\"b\")", "#N/A")]
    [InlineData("=IFS(\"x\",\"a\",TRUE,\"b\")", "#VALUE!")]
    [InlineData("=IFS(NA(),\"a\",TRUE,\"b\")", "#N/A")]
    [InlineData("=IFS(FALSE,\"a\",1/0,\"b\")", "#DIV/0!")]
    [InlineData("=IFS(TRUE,1,1/0,2)", 1)]
    [InlineData("=IFS(TRUE,1,TRUE,1/0)", 1)]
    [InlineData("=IFS(TRUE,1,TRUE)", "#VALUE!")]
    public void Ifs_AnswersBesideTheFirstTrueTest_ReadingNoneAfterIt(string formula, object expected) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(Is(expected));

    [Theory]
    [InlineData("=SWITCH(2,1,\"a\",2,\"b\",3,\"c\")", "b")]
    [InlineData("=SWITCH(9,1,\"a\",2,\"b\",\"other\")", "other")]
    [InlineData("=SWITCH(9,1,\"a\",2,\"b\")", "#N/A")]
    [InlineData("=SWITCH(\"B\",\"a\",1,\"b\",2)", 2)]
    [InlineData("=SWITCH(1,\"1\",\"a\",1,\"b\")", "b")]
    [InlineData("=SWITCH(TRUE,1,\"one\",TRUE,\"t\")", "t")]
    [InlineData("=SWITCH(0.1+0.2,0.3,\"eq\",\"ne\")", "eq")]
    [InlineData("=SWITCH(NA(),1,\"a\",\"d\")", "#N/A")]
    [InlineData("=SWITCH(1,1,\"a\",2,1/0)", "a")]
    [InlineData("=SWITCH(1,1,\"a\",1/0)", "a")]
    [InlineData("=SWITCH(1,1,\"a\",1/0,\"b\")", "a")]
    [InlineData("=SWITCH(C1,0,\"zero\",\"other\")", "zero")]
    public void Switch_AnswersBesideTheFirstEqualValue_ElseTheOneThatStandsAlone(string formula, object expected) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(Is(expected));

    [Theory]
    [InlineData("=XOR(TRUE,TRUE)", false)]
    [InlineData("=XOR(TRUE,TRUE,TRUE)", true)]
    [InlineData("=XOR(FALSE)", false)]
    [InlineData("=XOR(2,5)", false)]
    [InlineData("=XOR(1,0)", true)]
    [InlineData("=XOR(\"TRUE\",TRUE)", false)]
    [InlineData("=XOR(\"x\",TRUE)", true)]
    [InlineData("=XOR(\"x\")", "#VALUE!")]
    [InlineData("=XOR(TRUE,NA())", "#N/A")]
    [InlineData("=XOR(C1:E1)", "#VALUE!")]
    public void Xor_IsTrue_ForAnOddNumberOfTruths(string formula, object expected) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(Is(expected));

    /// <summary>The empty rows past the last held one are kept as one place that stands for them all, and each of them
    /// still counts.</summary>
    [Theory]
    [InlineData("=XOR(C1:C4=\"\")", false)]
    [InlineData("=XOR(C1:C5=\"\")", true)]
    public void Xor_CountsEachEmptyPlaceOfAnArray(string formula, object expected) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(Is(expected));

    [Fact]
    public void Xor_SkipsTheTextsAndEmptyCellsOfARange() =>
        new FormulaTestSupport().Has(("C1", "TRUE"), ("D1", "x"), ("E1", "TRUE"), ("F1", "1"))
            .Evaluate("=XOR(C1:G1)").Should().Be(Is(true));
}
