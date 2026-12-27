using System.Text.Json;
using System.Text.Json.Serialization;

namespace BenchBoard.Harness.Reporting;

/// <summary>How a published <c>REPORT.json</c> is written, so every one of them has the same shape on every machine.</summary>
public static class PublishedJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static string Render<T>(T report) => JsonSerializer.Serialize(report, Options) + "\n";
}
