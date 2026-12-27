using System.Globalization;
using System.Text.RegularExpressions;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A Button's label and a code row grow with the person's text size up to the ceiling every control states (#343, the preship
/// review): <c>OfSize</c> once defaulted to a ceiling of 1.3 and now takes none, and two call sites that left it out grew without
/// one, so a 13dp label set near 40dp inside a fixed 36dp button at a factor of 3. The label's clamp holds its ceiling at 1.3
/// times its size, and the code row is the code's own line box at the frame's text size.
/// </summary>
public class ButtonLabelScalingTests
{
    private static readonly Regex LabelClamp = new(@"font-size: clamp\(([\d.]+)px, calc\([\d.]+ \* var\(--eq-rem\)\), ([\d.]+)px\)");

    [Fact]
    public void AButtonsLabel_StopsGrowingAtAThirdMoreThanItsSize()
    {
        var html = HtmlRenderer.RenderNode(WebRealizer.Lower(new Button("Save"), PhotonTheme.Instance).Render());

        var clamp = LabelClamp.Match(html);
        clamp.Success.Should().BeTrue("the label's size is a clamp: it grows with the text size and has a ceiling");
        var floor = float.Parse(clamp.Groups[1].Value, CultureInfo.InvariantCulture);
        var ceiling = float.Parse(clamp.Groups[2].Value, CultureInfo.InvariantCulture);
        (ceiling / floor).Should().BeApproximately(2.6f, 0.02f, "the floor is half its size and the ceiling 1.3 times it: at a factor of 3 it is 1.3, not 3");
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(2f)]
    [InlineData(3f)]
    public void ACodeRow_IsItsOwnLineBoxAtTheFramesTextSize_TimesOnePointOneFive(float factor)
    {
        var scale = TypeScale.Proportional(factor);
        var context = new ComponentContext(PhotonTheme.Instance, scale);

        var metrics = CodeBlock.MetricsFor(context, SizeVariant.Medium, showLineNumbers: false, lastLineNumber: 0);

        metrics.LineHeight.Should().Be(MathF.Round(metrics.Style.ScaledLineHeight(scale) * 1.15f));
        metrics.Style.Scaling.Should().Be(TypeScaling.Linear(1, 1.3f));
        if (factor >= 1.3f)
            metrics.LineHeight.Should().BeApproximately(metrics.Style.LineHeight * 1.3f * 1.15f, 1f, "it holds at the style's ceiling");
        if (factor == 3f)
            metrics.LineHeight.Should().BeGreaterThan(CodeBlock.MetricsFor(new ComponentContext(PhotonTheme.Instance), SizeVariant.Medium, false, 0).LineHeight);
    }
}
