using System.Text.Json.Serialization;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A plain class named the way <see cref="CrossingArticle"/> is, whose code the browser runs (#2988).</summary>
public sealed class CrossingBill : CrossingPaper
{
    public long ID { get; set; }

    [JsonPropertyName("legacy_id")]
    public int Id { get; set; }

    public override string Note { get; set; } = "";

    [JsonPropertyName("total_price")]
    public decimal Total { get; set; }

    /// <summary>Worked out on each side from what crosses, and never sent.</summary>
    [JsonIgnore]
    public override string Kind => Total > 1 ? "large" : "small";

    public CrossingArticle? URL { get; set; }

    public string Told() => $"{ID + 1} {Id} {Total + 1} {URL?.SKU} {Note}";
}
