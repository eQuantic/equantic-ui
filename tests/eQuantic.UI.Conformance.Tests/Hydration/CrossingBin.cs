using System.Text.Json.Serialization;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A struct named the way <see cref="CrossingArticle"/> is (#2988).</summary>
public struct CrossingBin
{
    public long ID { get; set; }

    [JsonPropertyName("shelf_code")]
    public string Shelf { get; set; }

    public readonly string Told() => $"{ID + 1} {Shelf}";
}
