using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;
using static eQuantic.UI.Native.Engine.Tests.FormulaTestExpectation;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>The numbers of tier 2 compute as Excel does (#989): the multiples, the logarithms and the dice, which the
/// calculator's source rolls.</summary>
public class FormulaMathFunctionsTests
{
    private static SheetValue Rolled(string formula, params double[] dice)
    {
        var sheet = new FormulaTestSupport();
        return new FormulaEvaluator(sheet.Document, sheet.Catalog)
            .Evaluate(FormulaTestSupport.Parse(formula), new CellRef(0, 0), FormulaTestSupport.Step(dice: dice));
    }

    [Theory]
    [InlineData("=CEILING.MATH(6.3)", 7)]
    [InlineData("=CEILING.MATH(-6.3)", -6)]
    [InlineData("=CEILING.MATH(24.3,5)", 25)]
    [InlineData("=CEILING.MATH(-8.1,2)", -8)]
    [InlineData("=CEILING.MATH(-5.5,2,-1)", -6)]
    [InlineData("=CEILING.MATH(6.3,-2)", 8)]
    [InlineData("=CEILING.MATH(6.3,0)", 0)]
    [InlineData("=CEILING.MATH(0.3,0.1)", 0.30000000000000004)]
    [InlineData("=CEILING.MATH(6.3,,0)", 7)]
    [InlineData("=CEILING.MATH(\"x\",2)", "#VALUE!")]
    public void CeilingMath_RoundsUp_AndAwayFromZeroWithAMode(string formula, object expected) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(Is(expected));

    [Theory]
    [InlineData("=FLOOR.MATH(24.3,5)", 20)]
    [InlineData("=FLOOR.MATH(6.7)", 6)]
    [InlineData("=FLOOR.MATH(-8.1,2)", -10)]
    [InlineData("=FLOOR.MATH(-5.5,2,-1)", -4)]
    [InlineData("=FLOOR.MATH(-6.3,2,1)", -6)]
    [InlineData("=FLOOR.MATH(0.3,0.1)", 0.30000000000000004)]
    public void FloorMath_RoundsDown_AndTowardZeroWithAMode(string formula, object expected) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(Is(expected));

    [Theory]
    [InlineData("=EXP(0)", 1)]
    [InlineData("=EXP(710)", "#NUM!")]
    [InlineData("=LN(1)", 0)]
    [InlineData("=LN(0)", "#NUM!")]
    [InlineData("=LOG10(1000)", 3)]
    [InlineData("=LOG10(-5)", "#NUM!")]
    [InlineData("=LOG(1000)", 3)]
    [InlineData("=LOG(8,2)", 3)]
    [InlineData("=LOG(0,10)", "#NUM!")]
    [InlineData("=LOG(10,0)", "#NUM!")]
    [InlineData("=LOG(10,1)", "#DIV/0!")]
    [InlineData("=LOG(1/0,NA())", "#DIV/0!")]
    public void TheLogarithms_AndTheExponential(string formula, object expected) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(Is(expected));

    [Fact]
    public void Rand_IsTheNextNumberOfTheDice() => Rolled("=RAND()", 0.25).Should().Be(Is(0.25));

    [Theory]
    [InlineData("=RANDBETWEEN(1,6)", 0, 1)]
    [InlineData("=RANDBETWEEN(1,6)", 0.999999, 6)]
    [InlineData("=RANDBETWEEN(1.2,2.8)", 0.9, 2)]
    [InlineData("=RANDBETWEEN(-2.5,-1.5)", 0.5, -2)]
    [InlineData("=RANDBETWEEN(1.2,1.8)", 0.5, "#NUM!")]
    [InlineData("=RANDBETWEEN(10,5)", 0.5, "#NUM!")]
    public void RandBetween_IsAWholeNumberBetweenTheTwo(string formula, double die, object expected) =>
        Rolled(formula, die).Should().Be(Is(expected));
}
