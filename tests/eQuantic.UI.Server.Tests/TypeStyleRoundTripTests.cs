using System.Text.Json;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server.Json;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// A type style a browser sends back through a Server Action comes back as it went (#343, the preship review): a scaling holds
/// its members with an accessor no serializer reads, so it was deserialized as the platform's curve with nothing said, where on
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

    [Fact]
    public void AScalingIsWrittenAsItsFourMembers_AndAnInfiniteCeilingIsNull()
    {
        JsonSerializer.Serialize(TypeScaling.Linear(0.8f), EqJson.Options)
            .Should().Be("{\"kind\":\"linear\",\"growth\":0.8,\"ceiling\":null,\"table\":[]}");
        JsonSerializer.Serialize(TypeScaling.Linear(1, 1.3f), EqJson.Options)
            .Should().Be("{\"kind\":\"linear\",\"growth\":1,\"ceiling\":1.3,\"table\":[]}");
    }
}
