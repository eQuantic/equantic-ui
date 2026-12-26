using System.Text.Json;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server.Json;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// A type style a browser sends back through a Server Action comes back as it went (#343, the preship review): a scaling's
/// members have no accessor that sets them, so it was deserialized as the platform's curve with nothing said, where on
/// main the ceiling came back. Each of the three forms round-trips through <see cref="EqJson"/>, and the wire is the one the
/// browser's hydration reads.
/// </summary>
public class TypeStyleRoundTripTests
{
    public static TheoryData<string, TypeScaling> Forms => new()
    {
        { "the platform's curve", TypeScaling.Platform },
        { "a growth with a ceiling", TypeScaling.Linear(0.3f, 1.15f) },
        { "a growth with no ceiling", TypeScaling.Linear(0.8f) },
        { "no growth", TypeScaling.Fixed },
        { "a table", TypeScaling.Stops(new TypeStop(14f / 17, 13.6f, 16.4f), new TypeStop(1, 17, 22), new TypeStop(53f / 17, 53, 62)) },
    };

    [Theory]
    [MemberData(nameof(Forms))]
    public void ATypeStyle_ComesBackWithItsScaling(string form, TypeScaling scaling)
    {
        var style = new TypeStyle(17, 22, FontWeight.Regular, 0.1f, scaling) { Mono = true };

        var json = JsonSerializer.Serialize(style, EqJson.Options);
        var back = JsonSerializer.Deserialize<TypeStyle>(json, EqJson.Options);

        back.Scaling.Should().Be(scaling, form);
        back.Should().Be(style, form);
    }

    [Theory]
    [InlineData("{\"kind\":99}", "A type scaling's kind is platform, linear or stops.")]
    [InlineData("{\"kind\":\"99\"}", "A type scaling's kind is platform, linear or stops.")]
    [InlineData("{\"kind\":\"curve\"}", "A type scaling's kind is platform, linear or stops.")]
    [InlineData("{\"kind\":null}", "A type scaling's kind is platform, linear or stops.")]
    [InlineData("{\"kind\":\"stops\",\"table\":[null]}", "A stop is an object.")]
    [InlineData("{\"kind\":\"stops\",\"table\":[17]}", "A stop is an object.")]
    [InlineData("{\"kind\":256}", "A type scaling's kind is platform, linear or stops.")]
    [InlineData("{\"kind\":-255}", "A type scaling's kind is platform, linear or stops.")]
    [InlineData("{}", "A type scaling states its kind.")]
    [InlineData("{\"growth\":1,\"ceiling\":1.3}", "A type scaling states its kind.")]
    [InlineData("{\"kind\":\"linear\",\"ceiling\":2}", "A linear type scaling states its growth.")]
    [InlineData("{\"kind\":\"linear\",\"growth\":\"fast\"}", "A growth, a ceiling and each member of a stop is a number.")]
    [InlineData("{\"kind\":\"linear\",\"growth\":null}", "A growth, a ceiling and each member of a stop is a number.")]
    [InlineData("{\"kind\":\"linear\",\"growth\":1,\"ceiling\":{}}", "A growth, a ceiling and each member of a stop is a number.")]
    [InlineData("{\"kind\":\"stops\",\"table\":[{\"scale\":true}]}", "A growth, a ceiling and each member of a stop is a number.")]
    public void AScalingThisVocabularyDoesNotHave_IsRefused_NeverReadAsThePlatforms(string json, string says)
    {
        var read = () => JsonSerializer.Deserialize<TypeScaling>(json, EqJson.Options);

        read.Should().Throw<JsonException>().WithMessage(says + "*");
    }

    [Fact]
    public void AScalingIsWrittenAsItsFourMembers_AndAnInfiniteCeilingIsNull()
    {
        JsonSerializer.Serialize(TypeScaling.Linear(0.8f), EqJson.Options)
            .Should().Be("{\"kind\":\"linear\",\"growth\":0.8,\"ceiling\":null,\"table\":null}");
        JsonSerializer.Serialize(TypeScaling.Linear(1, 1.3f), EqJson.Options)
            .Should().Be("{\"kind\":\"linear\",\"growth\":1,\"ceiling\":1.3,\"table\":null}");
    }
}
