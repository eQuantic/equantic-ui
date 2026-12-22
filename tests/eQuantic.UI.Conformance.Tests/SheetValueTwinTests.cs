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
