using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Material's elevation as Google publishes it for a target with no light of its own (#2482): Material Web's
/// <c>elevation/internal/_elevation.scss</c>, read 2026-12-24, whose key shadow is its <c>::before</c> at opacity 0.3 and
/// whose ambient shadow its <c>::after</c> at 0.15, painted after and so on top.
/// </summary>
public class MaterialElevationTests
{
    // level: (ambient y, blur, spread), (key y, blur, spread), as the file's table states them.
    [Theory]
    [InlineData(1, 1, 3, 1, 1, 2, 0)]
    [InlineData(2, 2, 6, 2, 1, 2, 0)]
    [InlineData(3, 4, 8, 3, 1, 3, 0)]
    [InlineData(4, 6, 10, 4, 2, 3, 0)]
    [InlineData(5, 8, 12, 6, 4, 4, 0)]
    public void ALevel_IsTheAmbientShadowOverTheKeyOne(int level, float ambientY, float ambientBlur, float ambientSpread,
        float keyY, float keyBlur, float keySpread)
    {
        var shadows = MaterialTheme.Instance.Elevation(level);

        var ambient = Black(0.15f);
        var key = Black(0.3f);
        shadows.Should().Equal(
            new ShadowSpec(0, ambientY, ambientBlur, ambientSpread, ambient),
            new ShadowSpec(0, keyY, keyBlur, keySpread, key));
    }

    [Fact]
    public void LevelZero_CastsNothing_AndALevelIsTheSameListEveryTime()
    {
        MaterialTheme.Instance.Elevation(0).Should().BeEmpty();
        MaterialTheme.Instance.Elevation(3).Should().BeSameAs(MaterialTheme.Instance.Elevation(3));
        PhotonTheme.Instance.Elevation(3).Should().BeSameAs(PhotonTheme.Instance.Elevation(3));
    }

    /// <summary>The shadow role, black in both schemes, at an opacity.</summary>
    private static ColorToken Black(float opacity)
    {
        var black = Color.FromRgba(0, 0, 0, (byte)MathF.Round(opacity * 255));
        return new ColorToken(black, black);
    }
}
