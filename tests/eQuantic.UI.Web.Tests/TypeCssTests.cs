using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// What a type style is written as in CSS (#343): every size a function of <c>var(--eq-rem)</c>, in the form each scaling
/// lowers to. The strings are held to the runtime's twin by the same literals in <c>type-css.spec.ts</c>, so the server's
/// role class and the browser's override are one text, and the browser's answer to each is held to
/// <see cref="TypeStyle.ScaledSize(TypeScale)"/> by the goldens' browser.
/// </summary>
public class TypeCssTests
{
    private static readonly float[] AppleFactors = [14f / 17, 15f / 17, 16f / 17, 1f, 19f / 17, 21f / 17, 23f / 17, 28f / 17, 33f / 17, 40f / 17, 47f / 17, 53f / 17];

    private static TypeStyle AppleBody() => new(17, 22, FontWeight.Regular, 0, TypeScaling.Stops(
        AppleFactors.Zip(new float[] { 14, 15, 16, 17, 19, 21, 23, 28, 33, 40, 47, 53 }, (factor, size) => (factor, size))
            .Zip(new float[] { 19, 20, 21, 22, 24, 26, 29, 34, 40, 48, 56, 62 }, (a, line) => new TypeStop(a.factor, a.size, line)).ToArray()));

    public static TheoryData<string, TypeStyle, string, string, string> Forms => new()
    {
        { "the platform's curve", TypeStyle.OfSize(17, FontWeight.Regular, 0.34f, TypeScaling.Platform), "calc(1.0625 * var(--eq-rem))", "1.235295", "0.02em" },
        { "a growth with a ceiling", new TypeStyle(34, 40, FontWeight.ExtraBold, -0.4f, TypeScaling.Linear(0.3f, 1.15f)), "clamp(28.9px, calc(23.8px + 0.6375 * var(--eq-rem)), 39.1px)", "1.176471", "-0.4px" },
        { "a growth with no ceiling", new TypeStyle(17, 24, FontWeight.Regular, 0, TypeScaling.Linear(0.8f)), "max(10.2px, calc(3.4px + 0.85 * var(--eq-rem)))", "1.411765", "0" },
        { "a growth of one", new TypeStyle(15, 20, FontWeight.Regular, 0, TypeScaling.Linear(1, 2)), "clamp(7.5px, calc(0.9375 * var(--eq-rem)), 30px)", "1.333334", "0" },
        { "no growth", new TypeStyle(12, 16, FontWeight.Regular, 0.2f, TypeScaling.Fixed), "12px", "16px", "0.2px" },
        { "Apple's Body by stops", AppleBody(), "calc(14px + clamp(0px, calc((var(--eq-rem) - 13.17647px) * 1.0625), 39px))", "calc(19px + clamp(0px, calc((var(--eq-rem) - 13.17647px) * 1.0625), 7px) + clamp(0px, calc((var(--eq-rem) - 19.76471px) * 1.59375), 3px) + clamp(0px, calc((var(--eq-rem) - 21.64706px) * 1.0625), 5px) + clamp(0px, calc((var(--eq-rem) - 26.35294px) * 1.275), 6px) + clamp(0px, calc((var(--eq-rem) - 31.05882px) * 1.214286), 16px) + clamp(0px, calc((var(--eq-rem) - 44.23529px) * 1.0625), 6px))", "0" },
        { "a fluid heading", TypeStyle.OfSize(40, FontWeight.Bold, 0f, TypeScaling.Platform).WithFluidSize(34, 4.2f, 54), "clamp(calc(2.125 * var(--eq-rem)), 4.2vw, calc(3.375 * var(--eq-rem)))", "1.25", "0em" },
    };

    [Theory]
    [MemberData(nameof(Forms))]
    public void EachForm_IsWrittenAsTheRuntimesTwinWritesIt(string form, TypeStyle style, string size, string line, string tracking)
    {
        TokenCss.FontSize(style).Should().Be(size, form);
        TokenCss.LineHeight(style).Should().Be(line, form);
        TokenCss.LetterSpacing(style).Should().Be(tracking, form);
    }

    /// <summary>How far past its box a text cut at its last line draws (#3139), by the line's ratio to the size: the
    /// literals <c>type-css.spec.ts</c> holds the twin to.</summary>
    [Theory]
    [InlineData(40, 38, "0em")]
    [InlineData(40, 40, "0.025em")]
    [InlineData(56, 59.4f, "0.0554em")]
    [InlineData(34, 40, "0.1132em")]
    [InlineData(15, 20, "0.15em")]
    [InlineData(0, 20, "0em")]
    public void ACutTextsMargin_FollowsItsLine(float size, float line, string margin) =>
        TokenCss.ClipMargin(new TypeStyle(size, line, FontWeight.Regular, 0f, TypeScaling.Fixed)).Should().Be(margin);

    [Fact]
    public void ACutTextsMargin_IsTheTightestLines_OfATableOfStops() => TokenCss.ClipMargin(AppleBody()).Should().Be("0.1099em");

    /// <summary>
    /// A host that states a text size writes the unit on the tree's root as an atomic class, as a section's faces are: the
    /// runtime replays what a parent did to a child's root as an attribute difference, and an inline tail there would be
    /// replayed whole. The twin's half is <c>visual-node-component.spec.ts</c>'s.
    /// </summary>
    [Fact]
    public void ATreeAtAStatedTextSize_HoldsTheUnitOnItsRoot_AsAClass()
    {
        var sink = new StyleSink();
        var root = WebRealizer.Lower(new Text("body"), PhotonTheme.Instance, TypeScale.Proportional(1.3f), sink).Render();

        var unit = StyleAtomizer.AtomicClass(StyleAtomizer.HashState("--eq-rem:20.8px"), probe: 0);
        root.Attributes["class"]!.Split(' ').Should().Contain(unit);
        root.Attributes.GetValueOrDefault("style").Should().BeNull("a style attribute is replayed whole");
        sink.Css.Should().Contain($".{unit}{{--eq-rem:20.8px}}");

        var platform = new StyleSink();
        WebRealizer.Lower(new Text("body"), PhotonTheme.Instance, TypeScale.None, platform).Render()
            .Attributes["class"].Should().NotContain(unit);
        platform.Css.Should().NotContain("{--eq-rem:", "the theme's stylesheet declares it as 1rem");
    }
}
