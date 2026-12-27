using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;
using static eQuantic.UI.Native.Engine.Tests.FormulaTestExpectation;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>The dates of tier 3 compute as Excel does (#989), over Excel's serials, its 29 February 1900 included.</summary>
public class FormulaDateFunctionsTests
{
    private static double Number(string formula) => new FormulaTestSupport().Evaluate(formula).Number;

    [Theory]
    [InlineData("=DATE(2024,1,31)", 45322)]
    [InlineData("=DATE(2023,2,29)", 44986)]
    [InlineData("=DATE(2024,0,1)", 45261)]
    [InlineData("=DATE(2024,1,0)", 45291)]
    [InlineData("=DATE(2024,1,366)", 45657)]
    [InlineData("=DATE(1900,1,1)", 1)]
    [InlineData("=DATE(1900,1,0)", 0)]
    [InlineData("=DATE(1900,2,28)", 59)]
    [InlineData("=DATE(1900,2,29)", 60)]
    [InlineData("=DATE(1900,3,1)", 61)]
    [InlineData("=DATE(1900,3,0)", 60)]
    [InlineData("=DATE(1900,12,31)", 366)]
    [InlineData("=DATE(50,1,1)", 18264)]
    [InlineData("=DATE(2000,2,29)", 36585)]
    [InlineData("=DATE(9999,12,31)", 2958465)]
    public void Date_IsTheSerialOfAYearAMonthAndADay(string formula, double serial)
    {
        var value = new FormulaTestSupport().Evaluate(formula);

        value.Kind.Should().Be(SheetValueKind.Date);
        value.Number.Should().Be(serial);
    }

    [Theory]
    [InlineData("=DATE(1900,1,-1)")]
    [InlineData("=DATE(9999,12,32)")]
    [InlineData("=DATE(10000,1,1)")]
    [InlineData("=DATE(-1,1,1)")]
    [InlineData("=TIME(32768,0,0)")]
    [InlineData("=TIME(-1,0,0)")]
    [InlineData("=TIME(1,-61,0)")]
    [InlineData("=YEAR(-1)")]
    [InlineData("=DAY(2958466)")]
    [InlineData("=HOUR(-0.5)")]
    [InlineData("=WEEKDAY(45322,0)")]
    [InlineData("=WEEKDAY(45322,10)")]
    [InlineData("=WEEKNUM(45458,3)")]
    [InlineData("=EDATE(DATE(1900,1,31),-1)")]
    [InlineData("=EOMONTH(DATE(9999,12,31),1)")]
    [InlineData("=DATEDIF(2,1,\"D\")")]
    [InlineData("=DATEDIF(1,2,\"X\")")]
    [InlineData("=DAYS(-0.5,0)")]
    [InlineData("=NETWORKDAYS(1,2958466)")]
    [InlineData("=WORKDAY(2958465,1)")]
    [InlineData("=WORKDAY(5,-10)")]
    public void OutsideTheCalendar_OrAnUnknownType_IsNum(string formula) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(SheetValue.FromError(SheetError.Number));

    [Theory]
    [InlineData("=YEAR(60)", 1900)]
    [InlineData("=MONTH(60)", 2)]
    [InlineData("=DAY(60)", 29)]
    [InlineData("=DAY(59)", 28)]
    [InlineData("=DAY(61)", 1)]
    [InlineData("=DAY(0)", 0)]
    [InlineData("=MONTH(0)", 1)]
    [InlineData("=YEAR(\"2024-01-31\")", 2024)]
    [InlineData("=HOUR(0.75)", 18)]
    [InlineData("=MINUTE(45322.563020833)", 30)]
    [InlineData("=SECOND(45322.563020833)", 45)]
    [InlineData("=HOUR(1/3)", 8)]
    [InlineData("=TIME(25,0,0)*24", 1)]
    [InlineData("=TIME(0,0,86400)", 0)]
    [InlineData("=TIME(12,30,45)*86400", 45045)]
    [InlineData("=WEEKDAY(45322)", 4)]
    [InlineData("=WEEKDAY(45322,2)", 3)]
    [InlineData("=WEEKDAY(45322,3)", 2)]
    [InlineData("=WEEKDAY(45322,11)", 3)]
    [InlineData("=WEEKDAY(45322,17)", 4)]
    [InlineData("=WEEKDAY(45322,14)", 7)]
    [InlineData("=WEEKDAY(1)", 1)]
    [InlineData("=WEEKNUM(DATE(2024,1,1))", 1)]
    [InlineData("=WEEKNUM(DATE(2024,12,29))", 53)]
    [InlineData("=WEEKNUM(DATE(2024,12,29),2)", 52)]
    [InlineData("=WEEKNUM(DATE(2024,12,30),21)", 1)]
    [InlineData("=WEEKNUM(DATE(2020,12,31),21)", 53)]
    [InlineData("=WEEKNUM(DATE(2021,1,3),21)", 53)]
    public void ThePartsOfAMoment(string formula, double expected) => Number(formula).Should().BeApproximately(expected, 1e-9);

    [Theory]
    [InlineData("=EDATE(DATE(2024,1,31),1)", "=DATE(2024,2,29)")]
    [InlineData("=EDATE(DATE(2024,3,31),-1.9)", "=DATE(2024,2,29)")]
    [InlineData("=EDATE(DATE(2024,2,29),12)", "=DATE(2025,2,28)")]
    [InlineData("=EDATE(DATE(2024,1,31),-1200)", "=DATE(1924,1,31)")]
    [InlineData("=EDATE(DATE(2024,1,31)+0.99999999999,1)", "=DATE(2024,2,29)")]
    [InlineData("=EOMONTH(DATE(2024,1,15),1)", "=DATE(2024,2,29)")]
    [InlineData("=EOMONTH(DATE(2024,1,15),-1)", "=DATE(2023,12,31)")]
    [InlineData("=EOMONTH(0,0)", "=DATE(1900,1,31)")]
    [InlineData("=EOMONTH(59,0)", "=DATE(1900,2,28)")]
    [InlineData("=WORKDAY(DATE(2024,1,31),5)", "=DATE(2024,2,7)")]
    [InlineData("=WORKDAY(DATE(2024,2,5),-1)", "=DATE(2024,2,2)")]
    [InlineData("=WORKDAY(DATE(2024,2,3),0)", "=DATE(2024,2,3)")]
    [InlineData("=WORKDAY(DATE(2024,1,31),1,DATE(2024,2,1))", "=DATE(2024,2,2)")]
    public void TheDaysAfter(string formula, string same)
    {
        var sheet = new FormulaTestSupport();

        sheet.Evaluate(formula).Should().Be(sheet.Evaluate(same));
    }

    [Theory]
    [InlineData("=DATEDIF(DATE(2020,2,29),DATE(2024,2,28),\"Y\")", 3)]
    [InlineData("=DATEDIF(DATE(2024,1,31),DATE(2024,2,29),\"M\")", 0)]
    [InlineData("=DATEDIF(DATE(2024,1,31),DATE(2024,3,1),\"d\")", 30)]
    [InlineData("=DATEDIF(DATE(1990,5,17),DATE(2024,1,31),\"YM\")", 8)]
    [InlineData("=DATEDIF(DATE(2024,1,20),DATE(2024,3,10),\"MD\")", 19)]
    [InlineData("=DATEDIF(DATE(2023,3,1),DATE(2024,3,1),\"YD\")", 0)]
    [InlineData("=DATEDIF(DATE(2023,12,1),DATE(2024,3,1),\"YD\")", 91)]
    [InlineData("=DATEDIF(59,61,\"D\")", 2)]
    [InlineData("=DAYS(DATE(2024,3,1),DATE(2024,1,31))", 30)]
    [InlineData("=DAYS(45324.1,45322.9)", 2)]
    [InlineData("=NETWORKDAYS(DATE(2024,1,29),DATE(2024,2,2))", 5)]
    [InlineData("=NETWORKDAYS(DATE(2024,2,2),DATE(2024,1,29))", -5)]
    [InlineData("=NETWORKDAYS(DATE(2024,1,1),DATE(2024,12,31))", 262)]
    [InlineData("=NETWORKDAYS(DATE(2024,2,3),DATE(2024,2,4))", 0)]
    [InlineData("=NETWORKDAYS(DATE(2024,1,29),DATE(2024,2,2),\"1/31/2024\")", 4)]
    public void TheSpanBetweenTwoDates(string formula, double expected) => Number(formula).Should().Be(expected);

    [Fact]
    public void Holidays_OfARange_TakeEachDayOnce_AndAreNumbers()
    {
        var sheet = new FormulaTestSupport().Has(("C1", "1/31/2024"), ("D1", "1/31/2024"), ("E1", "2/3/2024"), ("C2", "x"));

        sheet.Evaluate("=NETWORKDAYS(DATE(2024,1,29),DATE(2024,2,2),C1:F1)").Should().Be(Is(4));
        sheet.Evaluate("=NETWORKDAYS(DATE(2024,1,29),DATE(2024,2,2),C2)").Should().Be(Is("#VALUE!"));
        sheet.Evaluate("=WORKDAY(DATE(2024,1,30),1,C1:E1)").Should().Be(sheet.Evaluate("=DATE(2024,2,1)"));
    }

    [Theory]
    [InlineData("=DATEVALUE(\"1/31/2024\")", 45322)]
    [InlineData("=DATEVALUE(\"1/31/2024 3:30 PM\")", 45322)]
    [InlineData("=DATEVALUE(\"45322\")", "#VALUE!")]
    [InlineData("=DATEVALUE(45322)", "#VALUE!")]
    [InlineData("=DATEVALUE(\"12/31/1899\")", "#VALUE!")]
    [InlineData("=TIMEVALUE(\"13:30\")", 0.5625)]
    [InlineData("=TIMEVALUE(\"1/31/2024 6:00 PM\")", 0.75)]
    [InlineData("=TIMEVALUE(\"x\")", "#VALUE!")]
    public void DateValueAndTimeValue_ReadATextAsADate(string formula, object expected)
    {
        var value = new FormulaTestSupport().Evaluate(formula);
        var wanted = Is(expected);

        if (wanted.Kind == SheetValueKind.Error) value.Should().Be(wanted);
        else value.Number.Should().BeApproximately(wanted.Number, 1e-9);
    }

    [Fact]
    public void TheClockIsTheSteps_ForTodayAndNow()
    {
        var sheet = new FormulaTestSupport();
        var evaluator = new FormulaEvaluator(sheet.Document, sheet.Catalog);
        var now = new DateTime(2024, 3, 15, 18, 0, 0);
        SheetValue At(string formula) =>
            evaluator.Evaluate(FormulaTestSupport.Parse(formula), new CellRef(0, 0), FormulaTestSupport.Step(now));

        At("=TODAY()").Should().Be(SheetValue.FromDate(now.Date));
        At("=NOW()").Should().Be(SheetValue.FromDate(now));
        At("=HOUR(NOW())").Should().Be(Is(18));
    }

    /// <summary>The calculator hands every formula of a step the moment the document read once, so two cells agree while
    /// the clock runs, and the next step reads it again.</summary>
    [Fact]
    public void TwoFormulasOfAStep_ReadTheSameMoment()
    {
        var reads = 0;
        var document = new SheetDocument
        {
            Calculator = new FormulaCalculator(),
            Now = () => new DateTime(2024, 1, 31).AddDays(reads++),
        };
        using (document.BeginStep())
        {
            document.SetCell(new CellRef(0, 0), "=NOW()");
            document.SetCell(new CellRef(1, 0), "=NOW()");
        }

        document.GetValue(new CellRef(1, 0)).Should().Be(document.GetValue(new CellRef(0, 0)));
        reads.Should().Be(1);

        document.SetCell(new CellRef(0, 1), "1");
        document.GetValue(new CellRef(0, 0)).Number.Should().Be(45323, "a volatile cell is calculated in every step");
        document.GetValue(new CellRef(1, 0)).Number.Should().Be(45323);
    }
}
