using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>The same as <see cref="CrossingOpenEntries"/> over a <see cref="JsonObject"/>, which the browser reads nothing of (#2990).</summary>
public sealed record CrossingOpenNodes(int Qty)
{
    [JsonExtensionData]
    public JsonObject? More { get; init; }
}
