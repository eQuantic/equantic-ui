using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The function catalogue is a registry an app adds to in C# (#989, 7b): the standard one holds the tiers' lists, each
/// as the spec lists it, an app's own function is one expression, a name already taken is refused with an exception
/// that names it, and no catalogue changes what another holds.
/// </summary>
public class FormulaCatalogTests
{
    /// <summary>Tier 1, as the spec's catalogue requirement lists it: forty-two functions (the design's heading says forty-three).</summary>
    private static readonly string[] TierOne =
    [
        "SUM", "PRODUCT", "ABS", "ROUND", "ROUNDUP", "ROUNDDOWN", "INT", "TRUNC", "MOD", "POWER", "SQRT", "SIGN", "PI",
        "AVERAGE", "COUNT", "COUNTA", "COUNTBLANK", "MIN", "MAX",
        "IF", "AND", "OR", "NOT", "IFERROR", "IFNA", "TRUE", "FALSE",
        "LEN", "LEFT", "RIGHT", "MID", "UPPER", "LOWER", "TRIM", "CONCAT", "CONCATENATE",
        "ISBLANK", "ISNUMBER", "ISTEXT", "ISERROR", "ISNA", "NA",
    ];

    /// <summary>The logic, the text and the numbers of tier 2.</summary>
    private static readonly string[] TierTwoText =
    [
        "IFS", "SWITCH", "XOR", "FIND", "SEARCH", "SUBSTITUTE", "REPLACE", "REPT", "EXACT", "VALUE", "TEXTJOIN", "PROPER",
        "CEILING.MATH", "FLOOR.MATH", "EXP", "LN", "LOG", "LOG10", "RAND", "RANDBETWEEN",
    ];

    private static readonly string[] TierThree =
    [
        "DATE", "TIME", "YEAR", "MONTH", "DAY", "HOUR", "MINUTE", "SECOND", "TODAY", "NOW", "WEEKDAY", "WEEKNUM",
        "EDATE", "EOMONTH", "DATEDIF", "DAYS", "NETWORKDAYS", "WORKDAY", "DATEVALUE", "TIMEVALUE",
    ];

    private static FormulaFunction Commission() => new("COMMISSION", [new FormulaParameter("amount")],
        args => SheetValue.FromNumber(args.Number(0) * 0.05));

    [Fact]
    public void TheStandardCatalogue_HoldsTheTiers_AndNothingElse()
    {
        var names = FormulaCatalog.Standard.Functions.Select(function => function.Name).ToList();

        FormulaTierOne.Functions().Select(function => function.Name).Should().BeEquivalentTo(TierOne).And.HaveCount(42);
        FormulaTierTwoText.Functions().Select(function => function.Name).Should().BeEquivalentTo(TierTwoText);
        FormulaTierThree.Functions().Select(function => function.Name).Should().BeEquivalentTo(TierThree).And.HaveCount(20);
        names.Should().BeEquivalentTo(FormulaTierOne.Functions().Concat(FormulaTierTwo.Functions()).Concat(FormulaTierTwoText.Functions())
            .Concat(FormulaTierThree.Functions()).Concat(FormulaTierFour.Functions()).Select(function => function.Name));
        names.Should().OnlyHaveUniqueItems();
        names.Should().OnlyContain(name => name == name.ToUpperInvariant());
    }

    [Fact]
    public void TheVolatileFunctions_AreTheOnesThatReadTheClockOrTheDice() =>
        FormulaTierOne.Functions().Concat(FormulaTierTwoText.Functions()).Concat(FormulaTierThree.Functions())
            .Where(function => function.Volatile).Select(function => function.Name)
            .Should().BeEquivalentTo(["RAND", "RANDBETWEEN", "TODAY", "NOW"]);

    [Fact]
    public void EveryFunction_IsFound_InAnyCase_AndKnowsItsFamily()
    {
        foreach (var name in TierOne)
        {
            var function = FormulaCatalog.Standard.Find(name.ToLowerInvariant());
            function.Should().NotBeNull(name);
            function!.Name.Should().Be(name);
            function.Category.Should().NotBe(FormulaCategory.Custom, name + " is the engine's");
            function.Volatile.Should().BeFalse(name + " is not volatile: tier 1 has no clock or dice");
            function.Parameters.All(parameter => parameter.Name.Length > 0).Should().BeTrue(name + " names each parameter");
        }
        FormulaCatalog.Standard.Find("NOPE").Should().BeNull();
    }

    [Theory]
    [InlineData("SUM", FormulaCategory.Math)]
    [InlineData("PI", FormulaCategory.Math)]
    [InlineData("COUNTBLANK", FormulaCategory.Statistics)]
    [InlineData("IFNA", FormulaCategory.Logic)]
    [InlineData("TRUE", FormulaCategory.Logic)]
    [InlineData("CONCATENATE", FormulaCategory.Text)]
    [InlineData("NA", FormulaCategory.Information)]
    public void AFunction_IsListedInItsFamily(string name, FormulaCategory category) =>
        FormulaCatalog.Standard.Find(name)!.Category.Should().Be(category);

    [Fact]
    public void EveryFunction_RefusesTooFewAndTooManyArguments_AsItsParametersSay()
    {
        var sheet = new FormulaTestSupport();

        foreach (var function in FormulaCatalog.Standard.Functions)
        {
            var required = function.Parameters.Count(parameter => !parameter.Optional);
            var open = function.Parameters.Any(parameter => parameter.Repeating);
            if (required > 0)
                sheet.Evaluate("=" + function.Name + "(" + string.Join(",", Enumerable.Repeat("1", required - 1)) + ")")
                    .Should().Be(SheetValue.FromError(SheetError.Value), function.Name + " with one argument fewer than it needs");
            if (!open)
                sheet.Evaluate("=" + function.Name + "(" + string.Join(",", Enumerable.Repeat("1", function.Parameters.Count + 1)) + ")")
                    .Should().Be(SheetValue.FromError(SheetError.Value), function.Name + " with one argument more than it takes");
        }
    }

    [Fact]
    public void AnAppsOwnFunction_IsOneExpression_AndComputesAlike()
    {
        var sheet = new FormulaTestSupport();
        var evaluator = new FormulaEvaluator(sheet.Document, FormulaCatalog.Standard.With(Commission()));

        evaluator.Evaluate(FormulaTestSupport.Parse("=COMMISSION(200)"), new CellRef(0, 0), FormulaTestSupport.Step()).Should().Be(SheetValue.FromNumber(10));
        evaluator.Evaluate(FormulaTestSupport.Parse("=COMMISSION(\"x\")"), new CellRef(0, 0), FormulaTestSupport.Step()).Should().Be(SheetValue.FromError(SheetError.Value));
        evaluator.Evaluate(FormulaTestSupport.Parse("=commission(SUM(100,100))+1"), new CellRef(0, 0), FormulaTestSupport.Step()).Should().Be(SheetValue.FromNumber(11));
    }

    [Fact]
    public void AnAppsFunction_IsCustom_AndNotVolatile_UnlessItSaysOtherwise()
    {
        var plain = Commission();
        var clock = new FormulaFunction("TICKS", [], _ => SheetValue.FromNumber(1), FormulaCategory.Date, Volatile: true);

        plain.Category.Should().Be(FormulaCategory.Custom);
        plain.Volatile.Should().BeFalse();
        clock.Category.Should().Be(FormulaCategory.Date);
        clock.Volatile.Should().BeTrue();
    }

    [Theory]
    [InlineData("SUM")]
    [InlineData("sum")]
    [InlineData("Sum")]
    public void ANameTheCatalogueHolds_IsRefused_WithAnExceptionThatNamesIt(string name)
    {
        var add = () => FormulaCatalog.Standard.With(new FormulaFunction(name, [new FormulaParameter("x")], _ => SheetValue.Empty));

        add.Should().Throw<ArgumentException>().WithMessage("*SUM*");
    }

    [Fact]
    public void ACatalogue_IsImmutable_AddingOrRemovingAnswersAnother()
    {
        var standard = FormulaCatalog.Standard;
        var more = standard.With(Commission());
        var fewer = standard.Without("sum");

        standard.Find("COMMISSION").Should().BeNull("an app's catalogue is its own");
        more.Find("COMMISSION").Should().NotBeNull();
        more.Functions.Should().HaveCount(standard.Functions.Count + 1);
        standard.Find("SUM").Should().NotBeNull();
        fewer.Find("SUM").Should().BeNull();
        fewer.Functions.Should().HaveCount(standard.Functions.Count - 1);
        FormulaCatalog.Standard.Functions.Should().HaveCount(standard.Functions.Count);
        FormulaCatalog.Empty.Functions.Should().BeEmpty();
    }

    [Fact]
    public void WithoutAName_ThatIsNotThere_IsNothing_AndLetsTheOneThatMeansToReplace()
    {
        FormulaCatalog.Standard.Without("NOPE").Functions.Should().HaveCount(FormulaCatalog.Standard.Functions.Count);

        var sum = new FormulaFunction("SUM", [new FormulaParameter("x")], _ => SheetValue.FromNumber(1));
        var replaced = FormulaCatalog.Standard.Without("SUM").With(sum);
        var sheet = new FormulaTestSupport();

        new FormulaEvaluator(sheet.Document, replaced).Evaluate(FormulaTestSupport.Parse("=SUM(5)"), new CellRef(0, 0), FormulaTestSupport.Step())
            .Should().Be(SheetValue.FromNumber(1));
    }

    [Fact]
    public void TheCatalogue_IsShared_BySheetsOnSeveralThreads()
    {
        // A catalogue is immutable, so a sheet per thread may share the standard one.
        var results = new double[8];
        Parallel.For(0, results.Length, index =>
        {
            var sheet = new FormulaTestSupport();
            results[index] = sheet.Evaluate("=SUM(1,2)+LEN(\"abc\")").Number;
        });

        results.Should().OnlyContain(result => result == 6);
    }

    [Theory]
    [InlineData("TAX-2026")]
    [InlineData("2X")]
    [InlineData("VAT RATE")]
    [InlineData("")]
    public void ANameTheGrammarCannotCall_IsRefused(string name)
    {
        // A name is read from letters, digits, underscores and points, starting with a letter or an underscore, and called
        // when a parenthesis follows it: any other name would register and never be reached.
        var add = () => FormulaCatalog.Empty.With(new FormulaFunction(name, [], _ => SheetValue.FromNumber(1)));

        add.Should().Throw<ArgumentException>().WithMessage("*" + name + "*");
    }

    [Theory]
    [InlineData("TAX2026")]
    [InlineData("VAT.RATE")]
    [InlineData("_RATE")]
    public void ANameTheGrammarCalls_IsTaken(string name)
    {
        var catalog = FormulaCatalog.Empty.With(new FormulaFunction(name, [], _ => SheetValue.FromNumber(1)));

        catalog.Find(name).Should().NotBeNull();
    }

    [Fact]
    public void TheConditionsAndTheLookups_AreTierTwoAndTierFour_OffsetAndIndirectAloneVolatile()
    {
        FormulaTierTwo.Functions().Select(function => function.Name).Should().BeEquivalentTo(
            "SUMIF", "SUMIFS", "COUNTIF", "COUNTIFS", "AVERAGEIF", "AVERAGEIFS", "MAXIFS", "MINIFS", "MEDIAN", "MODE.SNGL",
            "STDEV.S", "STDEV.P", "VAR.S", "VAR.P", "LARGE", "SMALL", "RANK.EQ", "SUMPRODUCT");
        FormulaTierFour.Functions().Select(function => function.Name).Should().BeEquivalentTo(
            "VLOOKUP", "HLOOKUP", "XLOOKUP", "MATCH", "XMATCH", "INDEX", "CHOOSE", "ROW", "COLUMN", "ROWS", "COLUMNS",
            "OFFSET", "INDIRECT");
        FormulaTierTwo.Functions().Concat(FormulaTierFour.Functions()).Where(function => function.Volatile)
            .Select(function => function.Name).Should().BeEquivalentTo("OFFSET", "INDIRECT");
    }
}
