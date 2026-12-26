using System.Text.Json.Serialization;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A record whose members start with more than one capital, or are named for JSON of the app's own (#2988).</summary>
public sealed record CrossingArticle(long ID, string SKU, decimal URLPrice, [property: JsonPropertyName("sku_code")] string Code);
