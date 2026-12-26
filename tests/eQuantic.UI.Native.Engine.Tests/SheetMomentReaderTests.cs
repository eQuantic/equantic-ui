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
    // A month and its year, where the day is written before the month.
    [InlineData("pt-BR", "jan/24", "2024-01-01")]
    [InlineData("pt-BR", "jan/5", "2005-01-01")]
    [InlineData("pt-BR", "dez/31", "1931-12-01")]
    [InlineData("es-ES", "ene-24", "2024-01-01")]
    [InlineData("fr-FR", "janv. 24", "2024-01-01")]
    [InlineData("de-DE", "Jan 24", "2024-01-01")]
    [InlineData("en-GB", "Jan 24", "2024-01-01")]
    [InlineData("en-US", "Jan 32", "1932-01-01")]
    [InlineData("fr-FR", "31/01/2024", "2024-01-31")]
    [InlineData("sv-SE", "2024-01-31", "2024-01-31")]
    [InlineData("ja-JP", "2024/1/31", "2024-01-31")]
    // The year last, where the culture writes it first, is .NET's to read.
    [InlineData("ja-JP", "1/31/2024", "2024-01-31")]
    [InlineData("ko-KR", "2024-01-31", "2024-01-31")]
    [InlineData("hu-HU", "2024. 01. 31.", "2024-01-31")]
    // The characters after the numbers are the names of Monday and of Sunday too.
    [InlineData("ja-JP", "2024年1月31日", "2024-01-31")]
    [InlineData("ja-JP", "2024年1月", "2024-01-01")]
    [InlineData("zh-CN", "2024年1月31日", "2024-01-31")]
    [InlineData("ko-KR", "2024년 1월 31일", "2024-01-31")]
    // A mark nobody sees stands before each slash, as the culture writes its own short date.
    [InlineData("ar-EG", "31\u200F/1\u200F/2024", "2024-01-31")]
    [InlineData("ar-EG", "31/1/2024", "2024-01-31")]
    // A vowel written over or beside a letter is of the month's name.
    [InlineData("hi-IN", "31 जनवरी 2024", "2024-01-31")]
    [InlineData("hi-IN", "जनवरी 2024", "2024-01-01")]
    [InlineData("ta-IN", "31 ஜனவரி 2024", "2024-01-31")]
    [InlineData("te-IN", "31 జనవరి 2024", "2024-01-31")]
    // The point the culture ends its dates with stands after a month's name as well.
    [InlineData("sr-Latn-RS", "31. januar 2024.", "2024-01-31")]
    [InlineData("sr-Latn-RS", "januar 2024.", "2024-01-01")]
    [InlineData("hr-HR", "siječanj 2024.", "2024-01-01")]
    // Turkish has two letters i, each with a capital of its own.
    [InlineData("tr-TR", "30 KASIM 2024", "2024-11-30")]
    [InlineData("tr-TR", "1 NİSAN 2024", "2024-04-01")]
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
    // The first letters of two months: juin and juillet.
    [InlineData("fr-FR", "5 jui 2024")]
    [InlineData("en-US", "Ma 5, 2024")]
    [InlineData("en-US", "Ju 5, 2024")]
    [InlineData("en-US", "1/31/2024 Z")]
    [InlineData("en-US", "Jan 31, 2024 GMT")]
    [InlineData("en-US", "1/31/2024 UTC")]
    // A code, which .NET reads as a day of the years since Christ.
    [InlineData("en-US", "A10-12")]
    [InlineData("en-US", "1-2A")]
    [InlineData("en-US", "A1/2 5:00")]
    [InlineData("en-US", "1/31/2024 AD")]
    // The date of another writing, and a time .NET lays over today.
    [InlineData("en-US", "2024年1月31日")]
    [InlineData("ja-JP", "13時30分")]
    [InlineData("ja-JP", "2024年1月31日 水曜日")]
    // One number and its character, and a mark left at the end.
    [InlineData("ja-JP", "1月")]
    [InlineData("zh-CN", "2024年")]
    [InlineData("ko-KR", "5일")]
    [InlineData("ja-JP", "2024年1月31日,")]
    [InlineData("fi-FI", "13.30.")]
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
    [InlineData("fi-FI", "13.30", 13, 30, 0)]
    [InlineData("fi-FI", "13:30", 13, 30, 0)]
    // The point is the mark between thousands there too.
    [InlineData("id-ID", "14.30", 14, 30, 0)]
    // A space no line breaks at, which the culture's own word holds and a person does not type.
    [InlineData("es-ES", "1:30 p. m.", 13, 30, 0)]
    [InlineData("es-ES", "1:30 p.\u00A0m.", 13, 30, 0)]
    [InlineData("es-ES", "6 p. m.", 18, 0, 0)]
    // Written before the hour, though the culture's own clock counts to 24.
    [InlineData("ja-JP", "午後1:30", 13, 30, 0)]
    [InlineData("zh-CN", "下午1:30", 13, 30, 0)]
    public void ATimeOfDay_IsItsPartOfADay(string culture, string input, double hours, double minutes, double seconds)
    {
        var value = Read(input, culture);

        value.Kind.Should().Be(SheetValueKind.Date);
        value.Number.Should().BeApproximately((hours * 3600 + minutes * 60 + seconds) / 86400, 1e-12);
    }

    /// <summary>Where a culture writes the half of the day before the time, so does the person. The word is the culture's
    /// data's own, which differs between one version of it and another ("오후" or "PM").</summary>
    [Fact]
    public void TheHalfOfTheDay_IsReadBeforeTheTime_WhereTheCultureWritesItThere()
    {
        var after = CultureInfo.GetCultureInfo("ko-KR").DateTimeFormat.PMDesignator;

        Read(after + " 1:30", "ko-KR").Number.Should().BeApproximately(13.5 / 24, 1e-12);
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
    [InlineData("pt-BR", "5/jan", 1, 5)]
    [InlineData("sv-SE", "2-1", 2, 1)]
    public void ADayAndAMonth_AreThisYears(string culture, string input, int month, int day) =>
        Read(input, culture).Should().Be(SheetValue.FromDate(new DateTime(DateTime.Today.Year, month, day)));

    /// <summary>A date's day and month in the culture's own words, which .NET takes for a time of day where the clock's mark
    /// is the date's too.</summary>
    [Theory]
    [InlineData("da-DK", "31. januar", 1, 31)]
    [InlineData("da-DK", "3. maj", 5, 3)]
    [InlineData("fi-FI", "31. tammikuuta", 1, 31)]
    public void ADayAndAMonthsName_AreNoTime_WhereTheClockIsWrittenWithTheDatesMark(string culture, string input, int month, int day) =>
        Read(input, culture).Should().Be(SheetValue.FromDate(new DateTime(DateTime.Today.Year, month, day)));

    [Theory]
    [InlineData("fi-FI", "31.1.2024 13.30")]
    [InlineData("fi-FI", "31.1.2024 13:30")]
    [InlineData("fi-FI", "13.30 31.1.2024")]
    [InlineData("da-DK", "31.01.2024 13.30")]
    [InlineData("da-DK", "31. januar 2024 13.30")]
    [InlineData("ja-JP", "2024/1/31 午後1:30")]
    [InlineData("ja-JP", "2024年1月31日 13:30")]
    [InlineData("zh-CN", "2024年1月31日 下午1:30")]
    [InlineData("es-ES", "31/1/2024 1:30 p. m.")]
    public void ADateAndATime_AreReadTogether_InTheCulturesOwnMarks(string culture, string input) =>
        Read(input, culture).Should().Be(SheetValue.FromDate(new DateTime(2024, 1, 31, 13, 30, 0)));

    /// <summary>What a culture writes of a date is what a sheet in it shows, so it is read back. Hebrew is not here: it joins
    /// a letter to the month's name after a day, which .NET does not read either.</summary>
    [Theory]
    [InlineData("ar-AE")]
    [InlineData("ar-EG")]
    [InlineData("cs-CZ")]
    [InlineData("cy-GB")]
    [InlineData("da-DK")]
    [InlineData("de-DE")]
    [InlineData("el-GR")]
    [InlineData("en-GB")]
    [InlineData("en-US")]
    [InlineData("es-ES")]
    [InlineData("fi-FI")]
    [InlineData("fr-FR")]
    [InlineData("hi-IN")]
    [InlineData("hr-HR")]
    [InlineData("hu-HU")]
    [InlineData("id-ID")]
    [InlineData("it-IT")]
    [InlineData("ja-JP")]
    [InlineData("ka-GE")]
    [InlineData("ko-KR")]
    [InlineData("ml-IN")]
    [InlineData("nl-NL")]
    [InlineData("pl-PL")]
    [InlineData("pt-BR")]
    [InlineData("ru-RU")]
    [InlineData("sr-Latn-RS")]
    [InlineData("sv-FI")]
    [InlineData("sv-SE")]
    [InlineData("ta-IN")]
    [InlineData("te-IN")]
    [InlineData("tr-TR")]
    [InlineData("uk-UA")]
    [InlineData("vi-VN")]
    [InlineData("zh-CN")]
    [InlineData("zh-TW")]
    public void WhatACultureWrites_IsReadBack(string culture)
    {
        var moment = new DateTime(DateTime.Today.Year, 8, 31, 14, 30, 0);
        var format = CultureInfo.GetCultureInfo(culture);

        foreach (var (written, meant) in new[]
                 {
                     ("d", moment.Date), ("g", moment), ("m", moment.Date), ("y", new DateTime(moment.Year, 8, 1)),
                 })
        {
            var text = moment.ToString(written, format);
            Read(text, culture).Should().Be(SheetValue.FromDate(meant), $"`{text}` is what {culture} writes with \"{written}\"");
        }
        Read(moment.ToString("t", format), culture).Number.Should().BeApproximately(14.5 / 24, 1e-12);
    }

    /// <summary>The number after a month's name is a year only where the culture writes a day before its month and a month
    /// before its year, as .NET takes it. The order of the short date's numbers does not say it: Welsh writes 31/10 and
    /// Hydref 31, and Latvian the day first and the year first.</summary>
    [Theory]
    [InlineData("am-ET")]
    [InlineData("cy-GB")]
    [InlineData("de-DE")]
    [InlineData("en-GB")]
    [InlineData("en-MX")]
    [InlineData("en-US")]
    [InlineData("fr-FR")]
    [InlineData("kk-KZ")]
    [InlineData("ky-KG")]
    [InlineData("lv-LV")]
    [InlineData("ml-IN")]
    [InlineData("pt-BR")]
    public void ANumberAfterAMonthsName_IsADayOrAYear_AsDotNetTakesIt(string culture)
    {
        var format = CultureInfo.GetCultureInfo(culture);
        var input = format.DateTimeFormat.MonthNames[0] + " 24";
        var meant = DateTime.Parse(input, format);

        meant.Should().BeOneOf(new DateTime(DateTime.Today.Year, 1, 24), new DateTime(2024, 1, 1));
        Read(input, culture).Should().Be(SheetValue.FromDate(meant), $"`{input}` is that date in {culture}");
    }

    /// <summary>Two cultures can write one date alike and name the morning each in its own way.</summary>
    [Fact]
    public void AReader_FollowsTheCulture_WhereTwoWriteADateAlike()
    {
        var before = CultureInfo.CurrentCulture;
        var reader = new SheetValueReader();
        try
        {
            foreach (var culture in new[] { "sr-Latn-RS", "sr-Latn-BA", "es-ES", "es-GQ", "sr-Latn-RS" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                var morning = CultureInfo.CurrentCulture.DateTimeFormat.AMDesignator;
                reader.Read("7:30 " + morning).Number.Should().BeApproximately(7.5 / 24, 1e-12, $"`{morning}` is the morning in {culture}");
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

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
