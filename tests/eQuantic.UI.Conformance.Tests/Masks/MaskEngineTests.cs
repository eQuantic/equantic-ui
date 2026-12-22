using System.Text.Json.Nodes;
using eQuantic.UI.Masking;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests.Masks;

/// <summary>
/// The SDK's mask engine answers what .NET's <c>MaskedTextProvider</c> answers (#1971), and edits as winforms'
/// <c>MaskedTextBox</c> edits over it (#1972): every case of the pinned corpus asked again of <see cref="MaskEngine"/>
/// and <see cref="MaskEditor"/>, on .NET, and compared with what .NET answered, case by case. The corpus is the oracle,
/// regenerated from the real class by <see cref="MaskCorpusTests"/>; its browser half is <c>MaskTwinTests</c>.
/// </summary>
public class MaskEngineTests
{
    private static readonly Lazy<Dictionary<string, JsonNode>> Pinned = new(() =>
        MaskCorpusFile.Pinned().Read()["cases"]!.AsArray().ToDictionary(c => c!["name"]!.GetValue<string>(), c => c!));

    public static IEnumerable<object[]> ProviderCases() => MaskCorpusCases.Provider.Select(c => new object[] { c.Name });

    public static IEnumerable<object[]> EditingCases() => MaskCorpusCases.Editing.Select(c => new object[] { c.Name });

    /// <summary>Every position, and the one past the end, is an edit position or not, and finds the next edit, assigned
    /// and unassigned position in both directions, as .NET does: before any operation and after the last.</summary>
    [Theory]
    [MemberData(nameof(ProviderCases))]
    public void EveryPosition_FindsAsDotNet(string name)
    {
        var expected = Pinned.Value[name];
        var actual = MaskCorpusMeasurement.OfEngine().Measure(MaskCorpusCases.Provider.Single(c => c.Name == name));
        foreach (var part in new[] { "positions", "positionsAfter", "construct" })
            Same(actual[part], expected[part], $"'{name}' answers its {part} as .NET does");
    }

    [Theory]
    [MemberData(nameof(ProviderCases))]
    public void EveryProviderCase_AnswersAsDotNet(string name)
    {
        var actual = MaskCorpusMeasurement.OfEngine().Measure(MaskCorpusCases.Provider.Single(c => c.Name == name));
        Same(actual, Pinned.Value[name], $"'{name}' answers every operation as .NET's provider does");
    }

    [Theory]
    [MemberData(nameof(EditingCases))]
    public void EveryEditingCase_AnswersAsMaskedTextBox(string name)
    {
        var actual = MaskCorpusMeasurement.OfEngine().Measure(MaskCorpusCases.Editing.Single(c => c.Name == name));
        Same(actual, Pinned.Value[name], $"'{name}' edits, caret included, as MaskedTextBox does");
    }

    private static void Same(JsonNode? actual, JsonNode? expected, string because)
    {
        if (JsonNode.DeepEquals(actual, expected)) return;
        (actual?.ToJsonString() ?? "null").Should().Be(expected?.ToJsonString() ?? "null", because);
    }
}
