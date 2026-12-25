using System.Runtime.CompilerServices;
using eQuantic.UI.Web.Build;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Pins the runtime's <c>record-text.generated.ts</c> byte-for-byte to the C# generator, so a member added to a
/// vocabulary record is in the text its twin writes (#2838). Refresh with <c>EQ_UPDATE_RECORD_TEXT_TS=1</c>. That the
/// text is .NET's is <c>VocabularyZeroAndTextConformanceTests</c>' to hold, over every record.
/// </summary>
public class RecordTextTsGeneratorTests
{
    private static string Committed([CallerFilePath] string sourcePath = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", "..", "src", "eQuantic.UI.Runtime", "src", "shared",
            "record-text.generated.ts"));

    [Fact]
    public void GeneratedModule_MatchesCommittedFile()
    {
        var generated = RecordTextTsGenerator.Generate();
        if (Environment.GetEnvironmentVariable("EQ_UPDATE_RECORD_TEXT_TS") == "1")
        {
            File.WriteAllText(Committed(), generated);
            return;
        }

        File.Exists(Committed()).Should().BeTrue("the runtime's twins read their text from it: run once with EQ_UPDATE_RECORD_TEXT_TS=1");
        File.ReadAllText(Committed()).Should().Be(generated,
            "the texts mirror the C# records and are regenerated, never edited (EQ_UPDATE_RECORD_TEXT_TS=1 dotnet test eQuantic.UI.Web.Tests)");
    }

    /// <summary>What is written out is what a twin cannot say: a member it derives, and a type its value does not show.</summary>
    [Fact]
    public void ARecord_IsWrittenOutOnlyWhereItsTwinCannotSayIt()
    {
        var generated = RecordTextTsGenerator.Generate();

        generated.Should().Contain("Rect: 'X Y Width Height Left Top Right Bottom Center Size IsEmpty',")
            .And.Contain("KeyChord: { Key: 'text', Modifiers: keyModifiers },")
            .And.NotContain("Point:", "a point's members are its twin's own, and a number is a float")
            .And.NotContain("SizeLadder:", "nor does a theme's ladder say anything its values do not");
    }
}
