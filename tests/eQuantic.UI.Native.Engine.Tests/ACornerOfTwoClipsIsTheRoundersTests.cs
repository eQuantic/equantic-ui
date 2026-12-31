using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A clip inside another leaves what both leave (#3422). The corners of the innermost were the only ones kept, so a picture
/// that filled a round box, and clips itself to its own square corners, showed the box square.
/// </summary>
public class ACornerOfTwoClipsIsTheRoundersTests
{
    private static readonly RRect Round = new(new Rect(100, 100, 200, 100), new CornerRadii(12));

    /// <summary>The clip of what is drawn inside <paramref name="inner"/>, inside <paramref name="outer"/>.</summary>
    private static RRect Both(RRect outer, RRect inner)
    {
        var builder = new DisplayListBuilder();
        builder.PushClip(outer);
        builder.PushClip(inner);
        builder.FillRect(new Rect(0, 0, 500, 500), Paint.Solid(Color.Black));
        builder.PopClip();
        builder.PopClip();
        return builder.Build().Commands[0].Clip!.Value;
    }

    [Fact]
    public void AClipThatFillsARoundOne_KeepsItsCorners() => Both(Round, new RRect(Round.Rect)).Should().Be(Round);

    [Fact]
    public void WhereBothAreRound_TheCornerIsTheRounderOfTheTwo()
    {
        var inner = new CornerRadii(TopLeft: 20, TopRight: 4, BottomRight: 12, BottomLeft: 0);

        Both(Round, new RRect(Round.Rect, inner)).Radii.Should().Be(new CornerRadii(20, 12, 12, 12));
    }

    [Theory]
    [InlineData(0, 0, 12, 0, 0, 0)]
    [InlineData(100, 0, 0, 12, 0, 0)]
    [InlineData(100, 50, 0, 0, 12, 0)]
    [InlineData(0, 50, 0, 0, 0, 12)]
    public void AQuarterOfARoundBox_IsRoundAtTheCornerItStandsIn(float x, float y, float topLeft, float topRight,
        float bottomRight, float bottomLeft) =>
        Both(Round, new RRect(new Rect(100 + x, 100 + y, 100, 50))).Should().Be(
            new RRect(new Rect(100 + x, 100 + y, 100, 50), new CornerRadii(topLeft, topRight, bottomRight, bottomLeft)));

    [Fact]
    public void AClipInTheMiddleOfAnother_KeepsItsOwnCorners()
    {
        var viewport = new RRect(new Rect(130, 120, 100, 50), new CornerRadii(6));

        Both(Round, viewport).Should().Be(viewport);
        Both(viewport, new RRect(new Rect(0, 130, 500, 500))).Should().Be(
            new RRect(new Rect(130, 130, 100, 40), new CornerRadii(0, 0, 6, 6)),
            "the corner that is cut off is gone, and the edge that cuts it is straight");
    }

    /// <summary>A corner a little inside the curve is still cut by it, as deep as the curve cuts there: the curve of 12
    /// passes 12·(√2 - 1) from the corner of its box, and √18 of that lies outside a corner 3 inside it on each side.</summary>
    [Fact]
    public void ACornerInsideTheCurveOfAnother_IsCutAsDeepAsTheCurveIs()
    {
        var cut = Both(Round, new RRect(new Rect(103, 103, 194, 94))).Radii.TopLeft;

        (cut * (MathF.Sqrt(2) - 1)).Should().BeApproximately(12 * (MathF.Sqrt(2) - 1) - MathF.Sqrt(18), 0.001f);
        Both(Round, new RRect(new Rect(104, 104, 192, 92))).Radii.Should().Be(CornerRadii.Zero, "the curve passes outside it");
    }
}
