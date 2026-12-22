using System.Globalization;
using eQuantic.UI.Sheet;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What an input means (#987): read once, in the culture the app runs in, by .NET's own reading and as Excel reads it — a number
/// grouped only where the culture groups, a percent, a date, a time, the culture's words for true and false, Excel's
/// error codes, and text for the rest.
/// </summary>
public class SheetValueReaderTests
{
    private static readonly SheetValueReader English = new();
    private static readonly SheetValueReader Portuguese = new("VERDADEIRO", "FALSO");

    private static SheetValue Read(string input, string culture, SheetValueReader? reader = null)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            return (reader ?? English).Read(input);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Theory]
    [InlineData("1234567", 1234567d)]
    [InlineData("1,000", 1000d)]
    [InlineData("-1.5e3", -1500d)]
    [InlineData("50%", 0.5d)]
    [InlineData(" 42 ", 42d)]
    [InlineData(".5", 0.5d)]
    [InlineData("+3", 3d)]
    public void English_ReadsNumbers(string input, double number) =>
        Read(input, "en-US").Should().Be(SheetValue.FromNumber(number));

    [Theory]
    [InlineData("7,01")]
    [InlineData("1,2,3")]
    [InlineData("1,0000")]
    [InlineData("1,00,000")]
    [InlineData("1 2")]
    [InlineData("(5)")]
    [InlineData("$10")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("1e400")]
    [InlineData("=7*6")]
    [InlineData("Item 1")]
    [InlineData("5%x")]
    [InlineData("5,")]
    [InlineData("1,,000")]
    [InlineData("1,000,")]
    public void English_ReadsText(string input) =>
        Read(input, "en-US").Should().Be(SheetValue.FromText(input));

    [Fact]
    public void Portuguese_ReadsItsDecimalComma_AndItsGroups()
    {
        Read("7,01", "pt-BR").Should().Be(SheetValue.FromNumber(7.01));
        Read("7.01", "pt-BR").Should().Be(SheetValue.FromText("7.01"));
        Read("1.000,5", "pt-BR").Should().Be(SheetValue.FromNumber(1000.5));
        Read("1.00,5", "pt-BR").Should().Be(SheetValue.FromText("1.00,5"));
        Read("1,000", "pt-BR").Should().Be(SheetValue.FromNumber(1), "a comma is the decimal separator in Portuguese");
        Read("5.", "pt-BR").Should().Be(SheetValue.FromText("5."), "a group separator stands between two digits");
    }

    [Fact]
    public void IndianEnglish_GroupsInHundreds() =>
        Read("1,00,000", "en-IN").Should().Be(SheetValue.FromNumber(100000));

    [Fact]
    public void French_TakesASpaceForItsNarrowGroupSeparator() =>
        Read("1 000,5", "fr-FR").Should().Be(SheetValue.FromNumber(1000.5));

    [Fact]
    public void German_ReadsAPointBetweenTwoNumbers_AsADate()
    {
        // The point groups thousands and separates a date in German, and Excel reads `1.5` there as the first of May.
        Read("1.5", "de-DE").Should().Be(SheetValue.FromDate(new DateTime(DateTime.Today.Year, 5, 1)));
        Read("10.12.2026", "de-DE").Should().Be(SheetValue.FromDate(new DateTime(2026, 12, 10)));
        Read("1.000", "de-DE").Should().Be(SheetValue.FromNumber(1000));
    }

    [Fact]
    public void Dates_ReadInTheCulturesOrder()
    {
        Read("10/12/2026", "pt-BR").Should().Be(SheetValue.FromDate(new DateTime(2026, 12, 10)));
        Read("10/12/2026", "en-US").Should().Be(SheetValue.FromDate(new DateTime(2026, 10, 12)));
        Read("2026-12-10", "en-US").Should().Be(SheetValue.FromDate(new DateTime(2026, 12, 10)));
        Read("Dec 10, 2026", "en-US").Should().Be(SheetValue.FromDate(new DateTime(2026, 12, 10)));
        Read("10/12/2026 14:30", "pt-BR").Should().Be(SheetValue.FromDate(new DateTime(2026, 12, 10, 14, 30, 0)));
        Read("10/12/2026", "pt-BR").Number.Should().Be(new DateTime(2026, 12, 10).ToOADate(), "from 1 March 1900 on a serial is .NET's OLE Automation date, which is Excel's");
    }

    // ---- Excel's 1900 calendar (#989) ---------------------------------------------------------------

    [Theory]
    [InlineData("1/1/1900", 1d)]
    [InlineData("2/28/1900", 59d)]
    [InlineData("3/1/1900", 61d)]
    [InlineData("1/1/1900 12:00", 1.5d)]
    public void TheFirstDaysOf1900_HoldExcelsSerials(string input, double serial) =>
        Read(input, "en-US").Should().Be(SheetValue.FromSerial(serial),
            "Excel counts a 29 February 1900, which no calendar had, so the days before 1 March count one less");

    [Theory]
    [InlineData("12/31/1899")]
    [InlineData("1/1/1899")]
    [InlineData("12/31/1899 10:00")]
    public void ADateBefore1900_IsText_AsExcelReadsIt(string input) =>
        Read(input, "en-US").Should().Be(SheetValue.FromText(input));

    [Theory]
    [InlineData(1d, "1/1/1900")]
    [InlineData(59d, "2/28/1900")]
    // Serial 60 is Excel's 29 February 1900, a day .NET does not have: it is written as the 28th.
    [InlineData(60d, "2/28/1900")]
    [InlineData(61d, "3/1/1900")]
    [InlineData(45322d, "1/31/2024")]
    [InlineData(2958465d, "12/31/9999")]
    // Outside the calendar, where arithmetic may take a date, Excel fills the cell with #.
    [InlineData(2958466d, "####")]
    [InlineData(1e15, "####")]
    [InlineData(-1d, "####")]
    [InlineData(-0.5, "####")]
    public void ASerial_IsWrittenAsExcelsDay(double serial, string written)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            English.Write(SheetValue.FromSerial(serial)).Should().Be(written);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Theory]
    [InlineData(1900, 1, 1, 1d)]
    [InlineData(1900, 2, 28, 59d)]
    [InlineData(1900, 3, 1, 61d)]
    [InlineData(2024, 1, 31, 45322d)]
    public void ADateMadeFromDotNet_HoldsExcelsSerial(int year, int month, int day, double serial) =>
        SheetValue.FromDate(new DateTime(year, month, day)).Number.Should().Be(serial);

    [Fact]
    public void AClockAlone_IsATimeOfDay_ItsFractionOfADay()
    {
        Read("14:30", "pt-BR").Should().Be(SheetValue.FromSerial(14.5 / 24));
        Read("2:30 PM", "en-US").Should().Be(SheetValue.FromSerial(14.5 / 24));
        Read("3 PM", "en-US").Should().Be(SheetValue.FromSerial(15.0 / 24), "an hour and its PM are a clock, never today at three");
        Read("14:30", "pt-BR").Kind.Should().Be(SheetValueKind.Date);
    }

    [Fact]
    public void DotNetsLeniency_StaysOutOfACell()
    {
        // .NET reads all three as dates: `7,01` as the first of July, `1 2` as the second of January, `1.5` as the
        // fifth of January in English and the first of May in Portuguese, where Excel writes text or a number.
        Read("7,01", "en-US").Kind.Should().Be(SheetValueKind.Text);
        Read("1 2", "en-US").Kind.Should().Be(SheetValueKind.Text);
        Read("1.5", "en-US").Should().Be(SheetValue.FromNumber(1.5));
        Read("1.5", "pt-BR").Kind.Should().Be(SheetValueKind.Text);
    }

    [Fact]
    public void Booleans_AreTheCulturesWords_InAnyCase()
    {
        Read("TRUE", "en-US").Should().Be(SheetValue.FromBoolean(true));
        Read("false", "en-US").Should().Be(SheetValue.FromBoolean(false));
        Read("verdadeiro", "pt-BR", Portuguese).Should().Be(SheetValue.FromBoolean(true));
        Read("FALSO", "pt-BR", Portuguese).Should().Be(SheetValue.FromBoolean(false));
        Read("TRUE", "pt-BR", Portuguese).Should().Be(SheetValue.FromText("TRUE"));
    }

    [Theory]
    [InlineData("#NULL!", SheetError.Null)]
    [InlineData("#div/0!", SheetError.DivideByZero)]
    [InlineData("#VALUE!", SheetError.Value)]
    [InlineData("#REF!", SheetError.Reference)]
    [InlineData("#name?", SheetError.Name)]
    [InlineData("#NUM!", SheetError.Number)]
    [InlineData("#N/A", SheetError.NotAvailable)]
    public void ExcelsErrorCodes_AreErrors_InEveryCulture(string input, SheetError error)
    {
        Read(input, "en-US").Should().Be(SheetValue.FromError(error));
        Read(input, "pt-BR", Portuguese).Should().Be(SheetValue.FromError(error));
        SheetValue.CodeOf(error).Should().Be(input.ToUpperInvariant());
    }

    [Fact]
    public void NothingAndWhiteSpace()
    {
        Read("", "en-US").Should().Be(SheetValue.Empty);
        Read("   ", "en-US").Should().Be(SheetValue.FromText("   "));
        Read("#nope", "en-US").Should().Be(SheetValue.FromText("#nope"));
        default(SheetValue).Text.Should().BeEmpty();
        default(SheetValue).Should().Be(SheetValue.Empty, "a value never built is the empty one, to equality too");
    }

    [Fact]
    public void ADateWithPunctuationBeforeItsFirstLetter_IsADate()
    {
        // A letter anywhere in the input is .NET's to decide, as the rule says: a comma before the month's name is
        // no reason to refuse it.
        Read("1, Jan 2026", "en-US").Should().Be(SheetValue.FromDate(new DateTime(2026, 1, 1)));
        Read("Thu, 1 Jan 2026", "en-US").Should().Be(SheetValue.FromDate(new DateTime(2026, 1, 1)));
        Read("1, 2, x", "en-US").Kind.Should().Be(SheetValueKind.Text, "a letter that is no date's leaves it to .NET, which refuses");
    }

    [Theory]
    [InlineData("en-US", "999,999,999,999,999,999", 999999999999999999d)]
    [InlineData("en-US", "1,000,000,000,000,000,000", 1e18)]
    [InlineData("en-IN", "9,99,99,99,99,99,99,99,999", 999999999999999999d)]
    [InlineData("pt-BR", "999.999.999.999.999.999", 999999999999999999d)]
    [InlineData("pt-BR", "1.234.567.890.123.456.789,5", 1234567890123456789.5)]
    public void ALongNumber_IsGroupedAsTheCultureWritesItsDigits(string culture, string input, double number) =>
        Read(input, culture).Should().Be(SheetValue.FromNumber(number));

    [Theory]
    [InlineData("en-US", "999,999,999,999,999,99")]
    [InlineData("en-US", "1,000,000,000,000,000,00")]
    [InlineData("pt-BR", "999.999.999.999.999.99")]
    public void ALongNumberMisgrouped_IsStillText(string culture, string input) =>
        Read(input, culture).Should().Be(SheetValue.FromText(input));
}
