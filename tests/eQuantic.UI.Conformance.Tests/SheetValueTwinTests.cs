using System.Globalization;
using System.Text.Json;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using eQuantic.UI.Sheet;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// What an input means is read alike on both sides (#987): the C# reader and its twin in the bundle the Server serves,
/// run by the SDK's embedded Bun in the culture the page is in, over a table of numbers grouped and misgrouped,
/// percents, dates, clocks, words, Excel's error codes and what .NET reads more leniently than Excel. A page reads a
/// cell through the twin and a window through .NET, so every input must hold the same value in each culture.
/// </summary>
public class SheetValueTwinTests
{
    private static string Runtime() =>
        ConformanceRunner.RuntimeJsUrl() ?? throw new InvalidOperationException("No served runtime.js.");

    private static void OnBun() =>
        Skip.IfNot(JsExecutor.EngineName == "bun", "The twin runs in the embedded Bun, and the engine here is not Bun.");

    private static readonly string[] Inputs =
    [
        "1234567", "1,000", "7,01", "7.01", "-1.5e3", "50%", "-5 %", "1.000,5", "1.00,5", "1,00,000", "1 000", "1 000,5",
        "1.5", "0.5", ".5", ",5", "+3", " 42 ", "1,2,3", "1,0000", "(5)", "$10", "NaN", "Infinity", "1e400", "1e5",
        "10/12/2026", "12/10/2026", "14:30", "2:30 PM", "14:30:15", "10/12/2026 14:30", "2026-12-10", "1/2", "3-4", "1 2",
        "Dec 10, 2026", "10 Dec 2026", "March 2026", "10.12.2026", "10 de dezembro de 2026", "Mon", "Item 1",
        "TRUE", "true", "verdadeiro", "FALSO", "wahr", "Faux", "#N/A", "#div/0!", "#name?", "#nope", "=7*6", "", "   ",
        "-", "%", "5%x", "5,", "1,,000", "1,000,", "5.", "3 PM", "10 de dezembro",
        "1, Jan 2026", "Thu, 1 Jan 2026", "1, 2, x", "999,999,999,999,999,999", "999.999.999.999.999.999",
        "9,99,99,99,99,99,99,99,999", "999,999,999,999,999,99", "1,000,000,000,000,000,000", "001,000", "0,001",
        "1/1/1900", "2/28/1900", "3/1/1900", "12/31/1899", "1900-01-01", "28/02/1900", "01.01.1899",
        "2/29/1900", "29/2/1900", "29.2.1900", "29-Feb-1900", "1/31/24", "31/1/29", "1/31/30", "1 - 31 - 2024", "31 Jan 2024",
        "31/jan/2024", "31 janeiro 2024", "31 janv. 2024", "31. Januar 2024", "5. März 2024", "Septem 5, 2024", "Jan 2024",
        "1/2024", "1/32", "13/24", "2024/1", "January 31 2024", "January 31,2024", "Jan-31-2024", "Jan. 31, 2024",
        "Wednesday, January 31, 2024", "quarta-feira, 31 de janeiro de 2024", "1 31 2024", "1/31/2024,", "1/31/2024 12",
        "2024-01-31T18:00:00", "2024. 01. 31.", "2024/1/31", "Jan 5", "5 jan", "2-1",
        "1:30 p", "6 PM", "6PM", "1:30PM", "12:00 AM", "1 : 30", "12:", ":30", "25:00", "0:90", "25:75", "0:0:9999", "10000:00",
        "001:30", "1:30.5", "1:30:15.5", "1:30:15,5", "0:0:0.0001", "13:30 PM", "1:2:3:4", "PM 1:30", "오후 1:30", "午後1:30",
        "1/31/2024 6:00 PM", "6 PM 1/31/2024", "31/01/2024 18:00", "18:00 31/01/2024", "1/31/2024 25:00", "2/29/1900 12:00",
        "2024年1月31日", "2024年1月31日 13:30", "2024/1/31 午後1:30", "下午1:30", "13時30分", "2024년 1월 31일", "31. januar 2024.",
        "31\u200F/1\u200F/2024", "31 जनवरी 2024", "जनवरी 2024", "1:30 p. m.", "1:30 p.\u00A0m.", "6 p. m.", "30 KASIM 2024",
        "1 NİSAN 2024", "31. januar", "31. tammikuuta", "13.30", "14.30", "31.1.2024 13.30", "13.30 31.1.2024",
        "31/01/2024 14.30", "5 jui 2024", "A10-12", "1-2A", "1/31/2024 AD", "1/31/2024 Z",
        "jan/24", "jan-24", "Jan 24", "jan/5", "fev/30", "dez/31", "ene/24", "janv. 24", "1月", "5日", "2024年", "1월", "5일",
        "2024年1月31日,", "05. Jan,", "13.30.", "Ionawr 24", "Ionawr 31", "janvāris 24", "31. janvāris", "ജനുവരി 24",
        "2024 ജനുവരി", "2024 January", "იანვარი, 2024", "January, 2024",
    ];

    /// <summary>The words each culture's strings hand the reader for true and false.</summary>
    private static (string True, string False) Words(string culture) => culture switch
    {
        "pt-BR" => ("VERDADEIRO", "FALSO"),
        "de-DE" => ("WAHR", "FALSCH"),
        "fr-FR" => ("VRAI", "FAUX"),
        _ => ("TRUE", "FALSE"),
    };

    /// <summary>A line of the twin's answer with its number written as .NET writes it: JavaScript prints 1e18 in full where
    /// .NET's round-trip form is <c>1E+18</c>, and what is compared is the number, not its spelling.</summary>
    private static string InDotNetsNotation(string line)
    {
        var parts = line.Split('|');
        parts[1] = double.Parse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture).ToString("R", CultureInfo.InvariantCulture);
        return string.Join("|", parts);
    }

    private static readonly string[] Kinds = ["empty", "number", "text", "boolean", "date", "error"];
    private static readonly string[] Errors = ["none", "null", "divideByZero", "value", "reference", "name", "number", "notAvailable"];

    [SkippableTheory]
    [InlineData("en-US")]
    [InlineData("pt-BR")]
    [InlineData("de-DE")]
    [InlineData("fr-FR")]
    // A short date that begins with the year, and a clock whose afternoon stands before the hour.
    [InlineData("sv-SE")]
    [InlineData("ko-KR")]
    [InlineData("ja-JP")]
    [InlineData("zh-CN")]
    // A mark nobody sees before each slash, vowels written over the letters, two letters i, a space no line breaks at.
    [InlineData("ar-EG")]
    [InlineData("hi-IN")]
    [InlineData("tr-TR")]
    [InlineData("es-ES")]
    // A point after the year, and the date's point or the thousands' in the clock too.
    [InlineData("sr-Latn-RS")]
    [InlineData("fi-FI")]
    [InlineData("da-DK")]
    [InlineData("id-ID")]
    // A month written before its day beside a short date that begins with the day, and a year written before its month.
    [InlineData("cy-GB")]
    [InlineData("lv-LV")]
    [InlineData("ml-IN")]
    [InlineData("ka-GE")]
    public void EveryInput_MeansTheSameOnBothSides(string culture)
    {
        OnBun();
        var (yes, no) = Words(culture);
        var reader = new SheetValueReader(yes, no);
        var before = CultureInfo.CurrentCulture;
        var dotnet = new List<string>();
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            foreach (var input in Inputs)
            {
                var value = reader.Read(input);
                dotnet.Add(string.Join("|", Kinds[(int)value.Kind], value.Number.ToString("R", CultureInfo.InvariantCulture),
                    value.Text, Errors[(int)value.Error]));
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }

        var program = $$"""
            {{ConformanceRunner.CultureInstall(culture)}}
            import { SheetValueReader } from '{{Runtime()}}';
            const inputs = {{JsonSerializer.Serialize(Inputs)}};
            const reader = new SheetValueReader({{JsonSerializer.Serialize(yes)}}, {{JsonSerializer.Serialize(no)}});
            for (const input of inputs) {
              const v = reader.read(input);
              console.log('=' + [v.kind, String(v.number), v.text, v.error].join('|'));
            }
            """;

        var web = JsExecutor.Run(program, timeoutMs: 120_000).Split('\n')
            .Where(line => line.StartsWith('=')).Select(line => line[1..]).Select(InDotNetsNotation).ToList();
        web.Should().HaveCount(Inputs.Length, "every input is read on the web");
        for (var i = 0; i < Inputs.Length; i++)
            web[i].Should().Be(dotnet[i], $"`{Inputs[i]}` means the same in {culture}");
    }
}
