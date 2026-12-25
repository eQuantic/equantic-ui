using System.Globalization;
using System.Text.Json;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using eQuantic.UI.Sheet;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The fill handle continues a source alike on both sides (#987): the C# engine and its twin in the bundle the Server
/// serves, run by the SDK's embedded Bun in the page's culture, over numbers, a trend, dates, the culture's weekday and
/// month names, numbered texts, percents, copies swapped in and fills that count back, past the calendar's ends too.
/// </summary>
public class SheetFillTwinTests
{
    private static string Runtime() =>
        ConformanceRunner.RuntimeJsUrl() ?? throw new InvalidOperationException("No served runtime.js.");

    private static void OnBun() =>
        Skip.IfNot(JsExecutor.EngineName == "bun", "The twin runs in the embedded Bun, and the engine here is not Bun.");

    /// <summary>Each column's source cells, from row 2. Row 1 is left empty for a fill that counts back.</summary>
    private static string[][] Sources(string culture) => culture == "pt-BR"
        ?
        [
            ["1", "3"], ["7"], ["1", "3", "4"], ["10/12/2026"], ["seg"], ["dezembro"], ["Item 1"], ["10%", "20%"],
            ["14:30"], ["sábado"], ["jan"], ["30/12/9999"], ["01/01/1900"],
        ]
        :
        [
            ["1", "3"], ["7"], ["1", "3", "4"], ["12/10/2026"], ["Mon"], ["December"], ["Item 1"], ["10%", "20%"],
            ["2:30 PM"], ["SATURDAY"], ["jan"], ["12/30/9999"], ["1/1/1900"],
        ];

    [SkippableTheory]
    [InlineData("en-US", false)]
    [InlineData("en-US", true)]
    [InlineData("pt-BR", false)]
    [InlineData("pt-BR", true)]
    public void EveryFill_ContinuesAlike(string culture, bool swapped)
    {
        OnBun();
        var sources = Sources(culture);
        var before = CultureInfo.CurrentCulture;
        var dotnet = new List<string>();
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            var sheet = new SheetController(40, sources.Length);
            for (var c = 0; c < sources.Length; c++)
            {
                for (var r = 0; r < sources[c].Length; r++) sheet.Document.SetCell(new CellRef(r + 1, c), sources[c][r]);
                var source = new SheetRange(new CellRef(1, c), new CellRef(sources[c].Length, c));
                sheet.Fill(source, new SheetRange(new CellRef(sources[c].Length + 1, c), new CellRef(sources[c].Length + 4, c)),
                    series: true, swapped: swapped);
                sheet.Fill(source, new SheetRange(new CellRef(0, c)), series: true, swapped: swapped);
                for (var r = 0; r <= sources[c].Length + 4; r++) dotnet.Add(sheet.Document.GetCell(new CellRef(r, c)));
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }

        var program = $$"""
            {{ConformanceRunner.CultureInstall(culture)}}
            import { CellRef, SheetController, SheetRange } from '{{Runtime()}}';
            const sources = {{JsonSerializer.Serialize(sources)}};
            const sheet = new SheetController(40, sources.length);
            sources.forEach((source, c) => {
              source.forEach((input, r) => sheet.document.setCell(new CellRef(r + 1, c), input));
              const range = new SheetRange(new CellRef(1, c), new CellRef(source.length, c));
              sheet.fill(range, new SheetRange(new CellRef(source.length + 1, c), new CellRef(source.length + 4, c)), null, true, {{(swapped ? "true" : "false")}});
              sheet.fill(range, new SheetRange(new CellRef(0, c)), null, true, {{(swapped ? "true" : "false")}});
              for (let r = 0; r <= source.length + 4; r++) console.log('=' + JSON.stringify(sheet.document.getCell(new CellRef(r, c))));
            });
            """;

        var web = JsExecutor.Run(program, timeoutMs: 120_000).Split('\n')
            .Where(line => line.StartsWith('=')).Select(line => JsonSerializer.Deserialize<string>(line[1..])!).ToList();
        web.Should().HaveCount(dotnet.Count, "every cell is read on the web");
        for (var i = 0; i < dotnet.Count; i++)
            web[i].Should().Be(dotnet[i], $"cell {i} continues alike in {culture}{(swapped ? ", swapped" : "")}");
    }
}
