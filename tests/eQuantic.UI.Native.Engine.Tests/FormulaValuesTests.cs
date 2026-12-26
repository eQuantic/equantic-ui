using System.Globalization;
using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A formula's value is what Excel computes for it (#989): arithmetic on numbers, a result that is no finite number being
/// <c>#NUM!</c> and a division by zero <c>#DIV/0!</c>; text the culture reads as a number taken as one; <c>TRUE</c> as 1;
/// an empty cell as 0 or as nothing; comparison across kinds; the first error an operand or an argument holds as the
/// result, never an exception; dates as serials. Evaluated here over a sheet's values, without a calculator.
/// </summary>
public class FormulaValuesTests
{
    private static SheetValue Error(SheetError error) => SheetValue.FromError(error);

    private static SheetValue Number(double number) => SheetValue.FromNumber(number);

    [Theory]
    [InlineData("=\"1\"+1", 2d)]
    [InlineData("=TRUE+1", 2d)]
    [InlineData("=FALSE+1", 1d)]
    [InlineData("=\" 5 \"*2", 10d)]
    [InlineData("=\"50%\"+1", 1.5d)]
    public void Arithmetic_ReadsTextAndBooleansAsNumbers(string formula, double expected) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(Number(expected));

    [Fact]
    public void Coercion_AndErrors_AsExcelAnswers()
    {
        var sheet = new FormulaTestSupport();

        sheet.Evaluate("=\"1\"+1").Should().Be(Number(2));
        sheet.Evaluate("=\"x\"+1").Should().Be(Error(SheetError.Value));
        sheet.Evaluate("=TRUE+1").Should().Be(Number(2));
        sheet.Evaluate("=1/0").Should().Be(Error(SheetError.DivideByZero));
        sheet.Evaluate("=SQRT(-1)").Should().Be(Error(SheetError.Number));
        sheet.Evaluate("=FOO(1)").Should().Be(Error(SheetError.Name));
        sheet.Evaluate("=NA()").Should().Be(Error(SheetError.NotAvailable));
        sheet.Evaluate("=1+#DIV/0!").Should().Be(Error(SheetError.DivideByZero));
        sheet.Evaluate("=\"TRUE\"+1").Should().Be(Error(SheetError.Value), "a boolean's word is no number");
        sheet.Evaluate("=\"\"+1").Should().Be(Error(SheetError.Value), "an empty text is no number");
    }

    [Theory]
    [InlineData("=(-8)^(2/3)")]
    [InlineData("=(-8)^0.5")]
    [InlineData("=(-8)^(1/4)")]
    [InlineData("=(-8)^0.33")]
    [InlineData("=0^0")]
    [InlineData("=10^400")]
    [InlineData("=10^200*10^200")]
    public void AResultThatIsNoFiniteNumber_IsNum(string formula) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(Error(SheetError.Number));

    [Theory]
    [InlineData("=(-8)^(1/3)", -1.9999999999999998d)]
    [InlineData("=POWER(-8,1/3)", -1.9999999999999998d)]
    public void ANegativeNumber_RaisedToTheReciprocalOfAnOddNumber_IsItsRealRoot(string formula, double expected) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(Number(expected));

    [Theory]
    [InlineData("=(-27)^(1/3)", -3d)]
    [InlineData("=(-32)^(1/5)", -2d)]
    [InlineData("=(-1/8)^(1/3)", -0.5d)]
    [InlineData("=(-27)^(-1/3)", -1d / 3)]
    [InlineData("=(-128)^(1/7)", -2d)]
    public void TheRealRoot_IsNegative_AndAsExactAsTheRootIs(string formula, double expected) =>
        new FormulaTestSupport().Evaluate(formula).Number.Should().BeApproximately(expected, 1e-14);

    [Fact]
    public void ZeroToANegativePower_IsADivision_ByZero() =>
        new FormulaTestSupport().Evaluate("=0^-1").Should().Be(Error(SheetError.DivideByZero));

    [Fact]
    public void TheFirstErrorWins_LeftBeforeRight_AndTheLeftOperandsCoercionFailureBeforeTheRightOperandsError()
    {
        var sheet = new FormulaTestSupport();

        sheet.Evaluate("=#N/A+#DIV/0!").Should().Be(Error(SheetError.NotAvailable));
        sheet.Evaluate("=1/0+NA()").Should().Be(Error(SheetError.DivideByZero));
        sheet.Evaluate("=\"x\"+NA()").Should().Be(Error(SheetError.Value), "the left operand's failed reading comes before the right one's error");
        sheet.Evaluate("=NA()+\"x\"").Should().Be(Error(SheetError.NotAvailable));
        sheet.Evaluate("=-#REF!").Should().Be(Error(SheetError.Reference));
        sheet.Evaluate("=#NAME?&\"a\"").Should().Be(Error(SheetError.Name));
        sheet.Evaluate("=#NUM!=1").Should().Be(Error(SheetError.Number));
    }

    [Theory]
    [InlineData("=\"x\"+NA()")]
    [InlineData("=\"x\"-NA()")]
    [InlineData("=\"x\"*NA()")]
    [InlineData("=\"x\"/NA()")]
    [InlineData("=\"x\"^NA()")]
    public void EveryArithmeticOperator_ReadsItsLeftOperandBeforeLookingAtTheRightOnesError(string formula) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(Error(SheetError.Value));

    [Theory]
    [InlineData("=\"x\"&NA()")]
    [InlineData("=\"x\"=NA()")]
    [InlineData("=\"x\"<NA()")]
    [InlineData("=1+NA()")]
    [InlineData("=\"1\"+NA()")]
    [InlineData("=TRUE*NA()")]
    public void AnOperatorThatReadsItsLeftOperandWithoutFailing_AnswersTheRightOnesError(string formula) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(Error(SheetError.NotAvailable));

    [Fact]
    public void NegativeZero_IsZero() =>
        new FormulaTestSupport().Evaluate("=-0").Should().Be(Number(0)).And.Match<SheetValue>(v => !double.IsNegative(v.Number));

    [Theory]
    [InlineData("=\"A\"=\"a\"")]
    [InlineData("=\"a\"<\"B\"")]
    [InlineData("=1<\"a\"")]
    [InlineData("=\"a\"<FALSE")]
    [InlineData("=FALSE<TRUE")]
    [InlineData("=TRUE>1E300")]
    [InlineData("=\"é\"=\"É\"")]
    [InlineData("=0.1+0.2=0.3")]
    [InlineData("=1<>2")]
    [InlineData("=2>=2")]
    [InlineData("=2<=2")]
    [InlineData("=\"\"<\"a\"")]
    [InlineData("=\"é\"<\"f\"")]
    [InlineData("=\"É\"<\"f\"")]
    [InlineData("=\"f\">\"é\"")]
    [InlineData("=\"é\">=\"e\"")]
    [InlineData("=\"é\"<>\"e\"")]
    public void Comparison_AcrossKinds_IsExcels(string formula) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(SheetValue.FromBoolean(true));

    [Theory]
    [InlineData("=1=\"1\"")]
    [InlineData("=\"a\">\"b\"")]
    [InlineData("=TRUE<\"a\"")]
    [InlineData("=TRUE<1")]
    [InlineData("=1.0000000000001=1")]
    [InlineData("=\"f\"<\"é\"")]
    [InlineData("=\"é\"=\"e\"")]
    public void Comparison_ThatIsFalse(string formula) =>
        new FormulaTestSupport().Evaluate(formula).Should().Be(SheetValue.FromBoolean(false));

    [Fact]
    public void AnEmptyCell_IsZeroOrNothing()
    {
        var sheet = new FormulaTestSupport();

        sheet.Evaluate("=A1", at: "B1").Should().Be(Number(0));
        sheet.Evaluate("=A1+1", at: "B2").Should().Be(Number(1));
        sheet.Evaluate("=A1&\"x\"", at: "B3").Should().Be(SheetValue.FromText("x"));
        sheet.Evaluate("=A1=0", at: "B4").Should().Be(SheetValue.FromBoolean(true));
        sheet.Evaluate("=A1=\"\"", at: "B5").Should().Be(SheetValue.FromBoolean(true));
        sheet.Evaluate("=A1=FALSE", at: "B6").Should().Be(SheetValue.FromBoolean(true));
        sheet.Evaluate("=A1<1", at: "B7").Should().Be(SheetValue.FromBoolean(true));
        sheet.Evaluate("=\"a\">A1", at: "B8").Should().Be(SheetValue.FromBoolean(true));
    }

    [Fact]
    public void ACell_IsReadAsItsValue()
    {
        var sheet = new FormulaTestSupport().Has(("A1", "2"), ("A2", "x"), ("A3", "TRUE"), ("A4", "#N/A"), ("A5", "50%"));

        sheet.Evaluate("=A1*A1", at: "B1").Should().Be(Number(4));
        sheet.Evaluate("=A2", at: "B2").Should().Be(SheetValue.FromText("x"));
        sheet.Evaluate("=A3+1", at: "B3").Should().Be(Number(2));
        sheet.Evaluate("=A4", at: "B4").Should().Be(Error(SheetError.NotAvailable));
        sheet.Evaluate("=A2+1", at: "B5").Should().Be(Error(SheetError.Value));
        sheet.Evaluate("=A5*100", at: "B6").Should().Be(Number(50));
    }

    [Fact]
    public void TextTheCultureReadsAsANumber_IsOneInArithmetic()
    {
        var sheet = new FormulaTestSupport();

        sheet.Evaluate("=\"1,5\"+1", "pt-BR").Should().Be(Number(2.5));
        sheet.Evaluate("=\"1,5\"+1", "en-US").Should().Be(Error(SheetError.Value), "a misgrouped number is text in English");
        sheet.Evaluate("=\"1,000\"+1", "en-US").Should().Be(Number(1001));
        sheet.Evaluate("=\"10/12/2026\"+1", "pt-BR").Should().Be(Number(new DateTime(2026, 12, 11).ToOADate()), "a text is read as the number it means, and the sum of it is a number");
    }

    [Fact]
    public void AValueIsJoinedAsTheCultureWritesIt()
    {
        var sheet = new FormulaTestSupport().Has(("A1", "1.5"));

        sheet.Evaluate("=1.5&\"x\"", "en-US").Should().Be(SheetValue.FromText("1.5x"));
        sheet.Evaluate("=1.5&\"x\"", "pt-BR").Should().Be(SheetValue.FromText("1,5x"));
        sheet.Evaluate("=TRUE&\"x\"").Should().Be(SheetValue.FromText("TRUEx"));
        sheet.Evaluate("=1/3&\"\"").Should().Be(SheetValue.FromText("0.333333333333333"));
        sheet.Evaluate("=DATE(2024,1,31)&\"\"").Should().Be(SheetValue.FromText("45322"), "Excel joins the number a date is");
    }

    [Theory]
    [InlineData("pt-BR", "=0.1+0.2", "0,3")]
    [InlineData("pt-BR", "=1/4", "0,25")]
    [InlineData("en-US", "=1/4", "0.25")]
    [InlineData("de-DE", "=1/4", "0,25")]
    [InlineData("en-US", "=1/3", "0.333333333333333")]
    [InlineData("en-US", "=2/3", "0.666666666666667")]
    [InlineData("en-US", "=10^15", "1E+15")]
    [InlineData("en-US", "=123456789*1000", "123456789000")]
    [InlineData("en-US", "=TRUE", "TRUE")]
    [InlineData("pt-BR", "=1=1", "TRUE")]
    [InlineData("en-US", "=#N/A", "#N/A")]
    public void AValueIsShown_AsGeneralWritesItInTheCulture(string culture, string formula, string shown)
    {
        var sheet = new FormulaTestSupport();
        var before = CultureInfo.CurrentCulture;
        var value = sheet.Evaluate(formula, culture);
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            sheet.Document.Reader.Write(value).Should().Be(shown);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Fact]
    public void Dates_AreSerials()
    {
        var sheet = new FormulaTestSupport().Has(("A1", "1/31/2024"), ("A2", "3/1/2024"));

        sheet.Evaluate("=DATE(2024,1,31)").Should().Be(SheetValue.FromSerial(45322));
        sheet.Evaluate("=DATE(2024,1,31)+1").Should().Be(SheetValue.FromDate(new DateTime(2024, 2, 1)));
        sheet.Evaluate("=DATE(2024,1,31)+1").Kind.Should().Be(SheetValueKind.Date);
        sheet.Evaluate("=DATE(2024,3,1)-DATE(2024,1,31)").Should().Be(Number(30));
        sheet.Evaluate("=DATE(2024,3,1)-DATE(2024,1,31)").Kind.Should().Be(SheetValueKind.Number);
        sheet.Evaluate("=DATE(2024,3,1)-1").Kind.Should().Be(SheetValueKind.Date);
        sheet.Evaluate("=1+DATE(2024,3,1)").Kind.Should().Be(SheetValueKind.Date);
        sheet.Evaluate("=5-DATE(2024,3,1)").Kind.Should().Be(SheetValueKind.Number);
        sheet.Evaluate("=A2-A1", at: "B1").Should().Be(Number(30));
        sheet.Evaluate("=A1+30", at: "B2").Should().Be(SheetValue.FromDate(new DateTime(2024, 3, 1)));
        sheet.Evaluate("=A1<A2", at: "B3").Should().Be(SheetValue.FromBoolean(true));
        sheet.Evaluate("=-A1", at: "B4").Kind.Should().Be(SheetValueKind.Number);
    }

    [Fact]
    public void ATimeAddedToADate_IsADateWithATime()
    {
        var sheet = new FormulaTestSupport().Has(("A1", "1/31/2024"), ("A2", "12:00"));

        sheet.Evaluate("=A1+A2", at: "B1").Should().Be(SheetValue.FromDate(new DateTime(2024, 1, 31, 12, 0, 0)));
    }

    [Fact]
    public void ARange_IsReadByTheFunctionThatAsksForIt_AndByImplicitIntersectionElsewhere()
    {
        var sheet = new FormulaTestSupport().Has(("A1", "1"), ("A2", "x"), ("A3", "TRUE"), ("B1", "10"), ("B2", "20"), ("B3", "30"));

        sheet.Evaluate("=SUM(A1:A3)", at: "C1").Should().Be(Number(1), "texts and booleans in a range are skipped");
        sheet.Evaluate("=COUNT(A1:A3)", at: "C1").Should().Be(Number(1));
        sheet.Evaluate("=SUM(1,\"2\",TRUE)", at: "C1").Should().Be(Number(4), "written in the call, they are read as numbers");
        sheet.Evaluate("=SUM(B1:B3,5)", at: "C1").Should().Be(Number(65));
        sheet.Evaluate("=B1:B3", at: "C2").Should().Be(Number(20), "a column meets the formula's own row");
        sheet.Evaluate("=B2:C2", at: "B5").Should().Be(Number(20), "a row meets the formula's own column");
        sheet.Evaluate("=B1:B3", at: "C7").Should().Be(Error(SheetError.Value));
        sheet.Evaluate("=A1:B3+1", at: "C1").Should().Be(Error(SheetError.Value));
        sheet.Evaluate("=(B1:B3)", at: "C3").Should().Be(Number(30), "a group is the expression it holds");
    }

    [Fact]
    public void AnErrorInARange_IsTheAggregates()
    {
        var sheet = new FormulaTestSupport().Has(("A1", "1"), ("A2", "#N/A"), ("A3", "#DIV/0!"));

        sheet.Evaluate("=SUM(A1:A3)", at: "C1").Should().Be(Error(SheetError.NotAvailable), "the first, in the order the cells are read");
        sheet.Evaluate("=IFERROR(A2,7)", at: "C1").Should().Be(Number(7), "a function that reads the value sees the error");
        sheet.Evaluate("=IFERROR(1/0,\"none\")").Should().Be(SheetValue.FromText("none"));
    }

    [Fact]
    public void TheIntersection_IsTheCellsBothHold()
    {
        var sheet = new FormulaTestSupport().Has(("B2", "5"), ("B3", "6"), ("C2", "7"));

        sheet.Evaluate("=B1:B3 A2:C2", at: "E1").Should().Be(Number(5));
        sheet.Evaluate("=SUM(B2:C3 B3:D3)", at: "E1").Should().Be(Number(6));
        sheet.Evaluate("=B2:B3 D1:D2", at: "E1").Should().Be(Error(SheetError.Null));
    }

    [Fact]
    public void UnknownFunction_AndTooFewOrTooManyArguments()
    {
        var sheet = new FormulaTestSupport();

        sheet.Evaluate("=NOPE(1)").Should().Be(Error(SheetError.Name));
        sheet.Evaluate("=SQRT()").Should().Be(Error(SheetError.Value));
        sheet.Evaluate("=SQRT(1,2)").Should().Be(Error(SheetError.Value));
        sheet.Evaluate("=NA(1)").Should().Be(Error(SheetError.Value));
        sheet.Evaluate("=SUM(1,2,3,4,5,6)").Should().Be(Number(21), "a repeating parameter takes the rest");
        sheet.Evaluate("=sum(1,2)").Should().Be(Number(3), "a function is found in any case");
    }

    [Fact]
    public void AFunctionThatReadsAnError_ReturnsItWhateverItAnswers()
    {
        var commission = new FormulaFunction("COMMISSION", [new FormulaParameter("amount")],
            args => SheetValue.FromNumber(args.Number(0) * 0.05));
        var sheet = new FormulaTestSupport();
        var catalog = sheet.Catalog.With(commission);
        var evaluator = new FormulaEvaluator(sheet.Document, catalog);
        var at = new CellRef(0, 0);

        evaluator.Evaluate(FormulaTestSupport.Parse("=COMMISSION(200)"), at, FormulaTestSupport.Step()).Should().Be(Number(10));
        evaluator.Evaluate(FormulaTestSupport.Parse("=COMMISSION(\"x\")"), at, FormulaTestSupport.Step()).Should().Be(Error(SheetError.Value));
        evaluator.Evaluate(FormulaTestSupport.Parse("=COMMISSION(#N/A)"), at, FormulaTestSupport.Step()).Should().Be(Error(SheetError.NotAvailable));
        evaluator.Evaluate(FormulaTestSupport.Parse("=COMMISSION(1/0)"), at, FormulaTestSupport.Step()).Should().Be(Error(SheetError.DivideByZero));
    }

    [Fact]
    public void ThousandsOfErrors_CostNoException()
    {
        // 100 000 throws and catches cost 67 ms in .NET (measured): an error is a value and travels as one.
        var sheet = new FormulaTestSupport();
        var formula = FormulaTestSupport.Parse("=IFERROR(SQRT(-1)+1/0,0)");
        var evaluator = new FormulaEvaluator(sheet.Document, sheet.Catalog);
        var errors = 0;
        // It is raised on the thread that throws, and other tests throw on theirs.
        var here = Environment.CurrentManagedThreadId;
        void Count(object? sender, System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs thrown)
        {
            if (Environment.CurrentManagedThreadId == here) errors++;
        }
        AppDomain.CurrentDomain.FirstChanceException += Count;
        try
        {
            for (var i = 0; i < 20_000; i++) evaluator.Evaluate(formula, new CellRef(i % 100, 0), FormulaTestSupport.Step());
        }
        finally
        {
            AppDomain.CurrentDomain.FirstChanceException -= Count;
        }

        errors.Should().Be(0, "no error is thrown on the way");
    }

    [Fact]
    public void ACatalog_RefusesAName_ItHolds()
    {
        var catalog = new FormulaTestSupport().Catalog;

        var add = () => catalog.With(new FormulaFunction("sum", [new FormulaParameter("x")], _ => SheetValue.Empty));

        add.Should().Throw<ArgumentException>().WithMessage("*SUM*");
        catalog.Without("Sum").With(new FormulaFunction("SUM", [new FormulaParameter("x")], _ => SheetValue.FromNumber(1)))
            .Find("sum").Should().NotBeNull();
        catalog.Find("SUM").Should().NotBeNull();
        FormulaCatalog.Empty.Find("SUM").Should().BeNull();
        FormulaCatalog.Empty.Functions.Should().BeEmpty();
    }
}
