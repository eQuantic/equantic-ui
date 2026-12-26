using System.Globalization;
using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>A criteria of <c>SUMIF</c> and its family (#989), met value by value, in the culture it is read in.</summary>
public class FormulaCriterionTests
{
    private static FormulaCriterion Criterion(string text) =>
        new(SheetValue.FromText(text), new FormulaCoercion(SheetValueReader.Default));

    private static T In<T>(string culture, Func<T> read)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            return read();
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Theory]
    [InlineData("en-US", ">1.5", 2)]
    [InlineData("pt-BR", ">1,5", 2)]
    [InlineData("de-DE", "<=2.000", 2000)]
    public void TheOperand_IsReadInTheCulture(string culture, string criteria, double met) =>
        In(culture, () => Criterion(criteria).Meets(SheetValue.FromNumber(met))).Should().BeTrue();

    [Theory]
    [InlineData("", true)]
    [InlineData("=", true)]
    [InlineData("<>", false)]
    [InlineData("<>a", true)]
    [InlineData("a", false)]
    [InlineData("*", false)]
    [InlineData("<1", false)]
    public void AnEmptyCell_MeetsOnlyWhatAsksForNothingOrForSomethingElse(string criteria, bool met) =>
        Criterion(criteria).MeetsEmpty.Should().Be(met);

    [Fact]
    public void AnEmptyText_IsWhatTheEmptyCriteriaMeets_AndNotWhatEqualsNothingMeets()
    {
        var empty = SheetValue.FromText("");

        Criterion("").Meets(empty).Should().BeTrue();
        Criterion("=").Meets(empty).Should().BeFalse();
        Criterion("<>").Meets(empty).Should().BeTrue();
    }

    [Fact]
    public void AnEmptyCellAsTheCriteria_IsTheNumberZero()
    {
        var criterion = new FormulaCriterion(SheetValue.Empty, new FormulaCoercion(SheetValueReader.Default));

        criterion.Meets(SheetValue.FromNumber(0)).Should().BeTrue();
        criterion.MeetsEmpty.Should().BeFalse();
    }
}
