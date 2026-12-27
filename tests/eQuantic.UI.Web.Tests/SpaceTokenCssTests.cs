using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// <see cref="TokenCss.Space"/>, the one writer of a distance on the web (#2448): a step is the variable the nearest scale
/// declares, a literal its px. The runtime's <c>spaceValue</c> writes the same text, since an atomic class is a hash of it.
/// </summary>
public class SpaceTokenCssTests
{
    [Theory]
    [InlineData(SpaceStep.S1, "var(--eq-space-s1)")]
    [InlineData(SpaceStep.S4, "var(--eq-space-s4)")]
    [InlineData(SpaceStep.S10, "var(--eq-space-s10)")]
    [InlineData(SpaceStep.S16, "var(--eq-space-s16)")]
    public void AStep_IsTheVariableOfItsRung(SpaceStep step, string css) =>
        TokenCss.Space(new Space(step, 1)).Should().Be(css);

    [Fact]
    public void ARepeatedStep_IsACalcOfTheVariable()
    {
        TokenCss.Space(2 * new Space(SpaceStep.S2, 1)).Should().Be("calc(var(--eq-space-s2) * 2)");
        TokenCss.Space(new Space(SpaceStep.S3, 1.5f)).Should().Be("calc(var(--eq-space-s3) * 1.5)");
    }

    [Fact]
    public void ANegatedStep_IsACalcByMinusOne()
    {
        TokenCss.Space(-new Space(SpaceStep.S2, 1)).Should().Be("calc(var(--eq-space-s2) * -1)");
    }

    [Fact]
    public void ALiteral_IsItsPx_OnEveryScale()
    {
        TokenCss.Space(12).Should().Be("12px");
        TokenCss.Space(12.5f).Should().Be("12.5px");
        TokenCss.Space(0).Should().Be("0");
        TokenCss.Space(default).Should().Be("0");
    }

    [Fact]
    public void AStepOfNoDistance_IsZero_AsALiteralOfNoneIs()
    {
        TokenCss.Space(new Space(SpaceStep.S4, 0)).Should().Be("0");
    }

    [Fact]
    public void EveryRungsVariable_IsTheOneTheThemeStylesheetDeclares()
    {
        var css = ThemeStylesheet.Generate(eQuantic.UI.Primitives.PhotonTheme.Instance);

        foreach (var step in Enum.GetValues<SpaceStep>().Where(step => step != SpaceStep.None))
            css.Should().Contain($"{TokenCss.SpaceVariable(step)}: ");
    }
}
