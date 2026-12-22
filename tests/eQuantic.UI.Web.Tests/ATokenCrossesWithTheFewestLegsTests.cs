using System.Text.Json;
using System.Text.RegularExpressions;
using eQuantic.UI.Primitives;
using eQuantic.UI.Tests;
using eQuantic.UI.Web.Build;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A token written for another process crosses with the fewest legs that say it (#2480, decision 5): its More pair
/// when it differs from Standard at either level, its Medium pair when that is not its More pair. Each of the six
/// shapes of <see cref="TokenShapes"/> goes through the theme's JSON and the runtime's generated design system, is
/// read back by the rule the browser's twin reads it by, and equals what was written. The serializer's half is
/// <c>EqJsonTests</c>, and a PhotonTheme whose tokens state no Medium pair is written as it was (<c>ThemeBridgeTests</c>,
/// <c>DesignSystemTsGeneratorTests</c>, byte for byte).
/// </summary>
public class ATokenCrossesWithTheFewestLegsTests
{
    private static Color Leg(JsonElement color) =>
        Color.FromRgba((byte)color[0].GetInt32(), (byte)color[1].GetInt32(), (byte)color[2].GetInt32(), (byte)color[3].GetInt32());

    public static IEnumerable<object[]> Shapes() => TokenShapes.Rows();

    [Theory]
    [MemberData(nameof(Shapes))]
    public void TheThemesJson_WritesTwoFourOrSixColours_AndReadsBackEqual(TokenShapes.Shape shape)
    {
        using var json = JsonDocument.Parse(ThemeBridge.SerializeJson(new BorderTokenTheme(PhotonTheme.Instance, shape.Token)));

        var written = json.RootElement.GetProperty("surfaces").GetProperty("border");
        var legs = written.EnumerateArray().Select(Leg).ToArray();
        legs.Length.Should().Be(shape.WritesMedium ? 6 : shape.WritesMore ? 4 : 2, shape.Name);

        // The twin's reading (theme-bridge.ts): two, four or six colours, each pair stated as it is found.
        var read = new ColorToken(legs[0], legs[1]);
        if (legs.Length >= 4) read = read.WithMore(legs[2], legs[3]);
        if (legs.Length == 6) read = read.WithMedium(legs[4], legs[5]);
        read.Should().Be(shape.Token, shape.Name);
    }

    [Theory]
    [MemberData(nameof(Shapes))]
    public void TheGeneratedDesignSystem_WritesWithMoreAndWithMediumWhereTheyAreOwed_AndReadsBackEqual(TokenShapes.Shape shape)
    {
        var ts = DesignSystemTsGenerator.Generate(new BorderTokenTheme(PhotonTheme.Instance, shape.Token));

        var line = ts.Split('\n').Single(row => row.TrimStart().StartsWith("border: ", StringComparison.Ordinal));
        line.Contains(".withMore(", StringComparison.Ordinal).Should().Be(shape.WritesMore, shape.Name);
        line.Contains(".withMedium(", StringComparison.Ordinal).Should().Be(shape.WritesMedium, shape.Name);
        if (shape.WritesMedium)
            line.IndexOf(".withMore(", StringComparison.Ordinal).Should().BeLessThan(line.IndexOf(".withMedium(", StringComparison.Ordinal),
                "the Medium pair is written after the More pair");

        var legs = Regex.Matches(line, @"c\((\d+), (\d+), (\d+), (\d+)\)")
            .Select(match => Color.FromRgba(byte.Parse(match.Groups[1].Value), byte.Parse(match.Groups[2].Value),
                byte.Parse(match.Groups[3].Value), byte.Parse(match.Groups[4].Value))).ToArray();
        var read = new ColorToken(legs[0], legs[1]);
        if (shape.WritesMore) read = read.WithMore(legs[2], legs[3]);
        if (shape.WritesMedium) read = read.WithMedium(legs[4], legs[5]);
        read.Should().Be(shape.Token, shape.Name);
    }

    [Fact]
    public void APhotonThemeWhoseTokensStateNoMediumPair_IsWrittenWithNoSixColourToken()
    {
        var json = ThemeBridge.SerializeJson(PhotonTheme.Instance);
        var ts = DesignSystemTsGenerator.Generate(PhotonTheme.Instance);

        using var document = JsonDocument.Parse(json);
        document.RootElement.GetProperty("surfaces").EnumerateObject()
            .Should().OnlyContain(member => member.Value.GetArrayLength() <= 4, "the handoff defines no middle level");
        ts.Should().NotContain(".withMedium(");
    }
}
