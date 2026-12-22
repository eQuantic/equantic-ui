using System.Globalization;
using eQuantic.UI.Sheet;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The dates and the times of day a cell reads (#2212). What English reads is Excel's own answer, measured with
/// <c>DATEVALUE</c> and <c>TIMEVALUE</c> over the fixture's hundred and fifty texts; the rows here say the rule, and that
/// the other cultures follow it in their own order, names and words.
/// </summary>
public class SheetMomentReaderTests
{
    private static SheetValue Read(string input, string culture)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            return new SheetValueReader().Read(input);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Theory]
    [InlineData("en-US", "1/31/24", "2024-01-31")]
    [InlineData("en-US", "1/31/29", "2029-01-31")]
    [InlineData("en-US", "1/31/30", "1930-01-31")]
    [InlineData("en-US", "2024/01/31", "2024-01-31")]
    [InlineData("en-US", "1 - 31 - 2024", "2024-01-31")]
    [InlineData("en-US", "31 Jan 2024", "2024-01-31")]
    [InlineData("en-US", "31-january-24", "2024-01-31")]
    [InlineData("en-US", "Jan 31, 2024", "2024-01-31")]
    [InlineData("en-US", "Septem 5, 2024", "2024-09-05")]
    [InlineData("en-US", "Jan 2024", "2024-01-01")]
    [InlineData("en-US", "1/2024", "2024-01-01")]
    [InlineData("en-US", "1/32", "1932-01-01")]
    [InlineData("pt-BR", "31/1/24", "2024-01-31")]
    [InlineData("pt-BR", "31/jan/2024", "2024-01-31")]
    [InlineData("pt-BR", "31 janeiro 2024", "2024-01-31")]
    [InlineData("pt-BR", "31 de janeiro de 2024", "2024-01-31")]
    [InlineData("pt-BR", "2024-01-31", "2024-01-31")]
    [InlineData("de-DE", "31.1.2024", "2024-01-31")]
    [InlineData("de-DE", "31. Januar 2024", "2024-01-31")]
    [InlineData("de-DE", "5. März 2024", "2024-03-05")]
    [InlineData("fr-FR", "31 janv. 2024", "2024-01-31")]
    [InlineData("fr-FR", "31/01/2024", "2024-01-31")]
    [InlineData("sv-SE", "2024-01-31", "2024-01-31")]
    [InlineData("ja-JP", "2024/1/31", "2024-01-31")]
    // The year last, where the culture writes it first, is .NET's to read.
    [InlineData("ja-JP", "1/31/2024", "2024-01-31")]
    [InlineData("ko-KR", "2024-01-31", "2024-01-31")]
    [InlineData("hu-HU", "2024. 01. 31.", "2024-01-31")]
    public void ADate_IsReadInTheCulturesOrderAndNames(string culture, string input, string date) =>
        Read(input, culture).Should().Be(
            SheetValue.FromDate(DateTime.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture)));

    [Theory]
    [InlineData("en-US", "2/29/1900")]
    [InlineData("en-US", "29-Feb-1900")]
    [InlineData("pt-BR", "29/02/1900")]
    [InlineData("de-DE", "29.2.1900")]
    public void The29thOfFebruary1900_IsTheDayExcelsCalendarHas(string culture, string input) =>
        Read(input, culture).Should().Be(SheetValue.FromSerial(60));

    [Theory]
    [InlineData("en-US", "31/1/2024")]
    [InlineData("en-US", "2/30/2024")]
    [InlineData("en-US", "January 31 2024")]
    [InlineData("en-US", "January 31,2024")]
    [InlineData("en-US", "Jan-31-2024")]
    [InlineData("en-US", "Jan. 31, 2024")]
    [InlineData("en-US", "Wednesday, January 31, 2024")]
    [InlineData("en-US", "2024 January 31")]
    [InlineData("en-US", "January 31st, 2024")]
    [InlineData("en-US", "1.31.2024")]
    [InlineData("en-US", "1 31 2024")]
    [InlineData("en-US", "2024/1")]
    [InlineData("en-US", "13/24")]
    [InlineData("en-US", "1/31/190")]
    [InlineData("en-US", "1/31/2024,")]
    [InlineData("en-US", "January")]
    [InlineData("en-US", "2024-01-31T18:00:00")]
    [InlineData("en-US", "1/31/2024 12")]
    [InlineData("en-US", "1/31/2024 6PM")]
    [InlineData("pt-BR", "1/31/2024")]
    [InlineData("pt-BR", "quarta-feira, 31 de janeiro de 2024")]
    [InlineData("de-DE", "1.31.2024")]
    public void WhatExcelReadsAsNoDate_IsText(string culture, string input) =>
        Read(input, culture).Should().Be(SheetValue.FromText(input));

    [Theory]
    [InlineData("en-US", "12:00", 12, 0, 0)]
    [InlineData("en-US", "1:30:45", 1, 30, 45)]
    [InlineData("en-US", "1:30 PM", 13, 30, 0)]
    [InlineData("en-US", "1:30 p", 13, 30, 0)]
    [InlineData("en-US", "6 PM", 18, 0, 0)]
    [InlineData("en-US", "12:00 AM", 0, 0, 0)]
    [InlineData("en-US", "1 : 30", 1, 30, 0)]
    [InlineData("en-US", "12:", 12, 0, 0)]
    // One part may be past what it counts to: an hour of the next day, an hour and a half.
    [InlineData("en-US", "25:00", 25, 0, 0)]
    [InlineData("en-US", "0:90", 1, 30, 0)]
    [InlineData("en-US", "0:0:9999", 0, 0, 9999)]
    // Two parts and a fraction are minutes and seconds.
    [InlineData("en-US", "1:30.5", 0, 1, 30.5)]
    [InlineData("en-US", "0:0:0.0001", 0, 0, 0)]
    [InlineData("pt-BR", "13:30", 13, 30, 0)]
    [InlineData("pt-BR", "1:30:15,5", 1, 30, 15.5)]
    [InlineData("de-DE", "13:30:45", 13, 30, 45)]
    [InlineData("ko-KR", "오후 1:30", 13, 30, 0)]
    public void ATimeOfDay_IsItsPartOfADay(string culture, string input, double hours, double minutes, double seconds)
    {
        var value = Read(input, culture);

        value.Kind.Should().Be(SheetValueKind.Date);
        value.Number.Should().BeApproximately((hours * 3600 + minutes * 60 + seconds) / 86400, 1e-12);
    }

    [Theory]
    [InlineData("en-US", "25:75")]
    [InlineData("en-US", "13:30 PM")]
    [InlineData("en-US", "1:30PM")]
    [InlineData("en-US", "1:30 p.m.")]
    [InlineData("en-US", "6PM")]
    [InlineData("en-US", "PM 1:30")]
    [InlineData("en-US", "10000:00")]
    [InlineData("en-US", "001:30")]
    [InlineData("en-US", ":30")]
    [InlineData("en-US", "-1:00")]
    [InlineData("en-US", "1:2:3:4")]
    [InlineData("en-US", "1:30:15,5")]
    [InlineData("pt-BR", "1:30:15.5")]
    public void WhatExcelReadsAsNoTime_IsText(string culture, string input) =>
        Read(input, culture).Should().Be(SheetValue.FromText(input));

    [Theory]
    [InlineData("en-US", "1/31/2024 6:00 PM", 45322.75)]
    [InlineData("en-US", "6 PM 1/31/2024", 45322.75)]
    [InlineData("en-US", "Jan 31, 2024 6:00", 45322.25)]
    [InlineData("en-US", "1/31/2024 25:00", 45323.041666666664)]
    [InlineData("en-US", "2/29/1900 12:00", 60.5)]
    [InlineData("pt-BR", "31/01/2024 18:00", 45322.75)]
    [InlineData("pt-BR", "18:00 31/01/2024", 45322.75)]
    public void ADateAndATime_StandInEitherOrder(string culture, string input, double serial)
    {
        var value = Read(input, culture);

        value.Kind.Should().Be(SheetValueKind.Date);
        value.Number.Should().BeApproximately(serial, 1e-9);
    }

    /// <summary>A date before 1900 has no serial, whoever reads it, and a time stands before a date or after it and never
    /// inside it.</summary>
    [Theory]
    [InlineData("en-US", "1/31/1850")]
    [InlineData("en-US", "Jan 31, 1899")]
    [InlineData("pt-BR", "31 de janeiro de 1850")]
    [InlineData("en-US", "Jan 31, 6:00 2024")]
    [InlineData("en-US", "31 6:00 Jan 2024")]
    public void WhatHoldsNoSerial_OrIsBrokenByATime_IsText(string culture, string input) =>
        Read(input, culture).Should().Be(SheetValue.FromText(input));

    [Theory]
    [InlineData("en-US", "1/2", 1, 2)]
    [InlineData("pt-BR", "1/2", 2, 1)]
    [InlineData("en-US", "3-4", 3, 4)]
    [InlineData("en-US", "5 Jan", 1, 5)]
    [InlineData("en-US", "Jan 5", 1, 5)]
    [InlineData("sv-SE", "2-1", 2, 1)]
    public void ADayAndAMonth_AreThisYears(string culture, string input, int month, int day) =>
        Read(input, culture).Should().Be(SheetValue.FromDate(new DateTime(DateTime.Today.Year, month, day)));

    /// <summary>The names a reader holds are the culture's it last read in, so one reader serves a page whose language
    /// changes.</summary>
    [Fact]
    public void AReader_FollowsTheCulture_AsItChanges()
    {
        var before = CultureInfo.CurrentCulture;
        var reader = new SheetValueReader();
        try
        {
            foreach (var (culture, input) in new[] { ("en-US", "31 Feb 2024"), ("pt-BR", "31 fev 2024"), ("en-US", "5 May 2024"), ("pt-BR", "5 mai 2024") })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                reader.Read(input).Kind.Should().Be(input.StartsWith('5') ? SheetValueKind.Date : SheetValueKind.Text, input + " in " + culture);
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }
}
