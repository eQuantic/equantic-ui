using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>The same as <see cref="CrossingOpenEntries"/> over a dictionary of objects (#2990).</summary>
public sealed record CrossingOpenValues(int Qty)
{
    [JsonExtensionData]
    public IDictionary<string, object>? More { get; init; }

    public string Told() => $"{Qty} {More?.Count} {More?["x"]}";
}
