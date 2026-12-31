using System.Text.Encodings.Web;
using System.Text.Json;
using eQuantic.UI.Server.Json;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Server.Tests;

/// <summary>JSON in a script is an object literal, where one name is no member (#3331).</summary>
public class JsonInScriptTests
{
    [Fact]
    public void AMemberJavaScriptTakesForThePrototype_IsWrittenAsAMember()
    {
        const string json = """{"__proto__":{"__proto__":7},"proto":1}""";

        JsonInScript.Of(json).Should().Be("""{["__proto__"]:{["__proto__"]:7},"proto":1}""");
    }

    /// <summary>A text that spells such a member is a text: its quotes are escaped, whichever way the encoder writes one.</summary>
    [Fact]
    public void ATextThatSpellsOne_StaysAsItIs()
    {
        foreach (var encoder in new[] { JavaScriptEncoder.Default, JavaScriptEncoder.UnsafeRelaxedJsonEscaping })
        {
            var json = JsonSerializer.Serialize(new[] { "{\"__proto__\":7}", "__proto__", "\"__proto__\":" }, new JsonSerializerOptions { Encoder = encoder });

            JsonInScript.Of(json).Should().Be(json);
        }
    }
}
