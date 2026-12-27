using System.Text.Json.Serialization;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>Members an attribute leaves out of a payload by their value, on <see cref="CrossingGivenPage"/>.</summary>
public sealed class CrossingNote
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Text { get; set; } = "none";

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int Count { get; set; } = 1;

    [JsonInclude]
    public long Id;

    public string Said() => $"{Text ?? "-"} {Count} {Id + 1}";
}
