using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A record with a member for what it has no property for, one entry of which is named as another member (#2990).</summary>
public sealed record CrossingOpenEntries(int Qty)
{
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? More { get; init; }

    public string Told() => $"{Qty} {More?.Count} {More?.ContainsKey("qty")}";
}
