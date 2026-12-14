using System.Globalization;
using System.Text.Json;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The list separator a culture's format data carries to the browser (#2208) is the culture's own
/// <see cref="TextInfo.ListSeparator"/>, as .NET answers it, and not one derived from the number format's
/// separators: de-CH writes a decimal point and lists with a semicolon, and fa-IR lists with the Arabic one.
/// The conformance suite reads it in the browser against .NET; this holds the wire it travels on.
/// </summary>
public class TextInfoBridgeTests
{
    public static TheoryData<string> Cultures() => new() { "", "en-US", "pt-BR", "de-DE", "de-CH", "fr-FR", "fa-IR" };

    [Theory]
    [MemberData(nameof(Cultures))]
    public void TheListSeparator_TravelsAsDotNetAnswersIt(string name)
    {
        var culture = CultureInfo.GetCultureInfo(name);

        var wire = JsonDocument.Parse(CultureFormatBridge.SerializeJson(culture)).RootElement
            .GetProperty("textInfo").GetProperty("listSeparator").GetString();

        wire.Should().Be(culture.TextInfo.ListSeparator);
    }
}
