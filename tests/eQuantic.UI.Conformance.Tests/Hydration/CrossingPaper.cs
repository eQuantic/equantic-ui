using System.Text.Json.Serialization;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>What <see cref="CrossingBill"/> stands on: a member it overrides has a name of its own in the app's JSON (#2988).</summary>
public abstract class CrossingPaper
{
    [JsonPropertyName("note_text")]
    public virtual string Note { get; set; } = "";

    public virtual string Kind { get; set; } = "paper";
}
