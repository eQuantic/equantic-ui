using eQuantic.Samples;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Engine.Tests.Golden;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The borders design languages state (#712), drawn through the Reference backend from the same <see cref="BorderScenes"/>
/// the web dashboard serves at <c>/borders</c>, at a scale of 2, into the goldens BOTH targets are compared with:
/// <c>scripts/check-cross-target-goldens.cs</c> photographs each scene in a browser and holds it to these PNGs.
/// <para>
/// Beside each golden, what it must show, read from the pixels: a golden alone would hold whatever was drawn the day it
/// was recorded.
/// </para>
/// </summary>
public class BorderSceneGoldenTests
{
    private const float Scale = 2;

    private static (byte[] Pixels, int Width) Draw(VisualNode scene, float width, float height, string golden)
    {
        var (w, h) = ((int)(width * Scale), (int)(height * Scale));
        var host = new PhotonHost(scene, PhotonTheme.Instance, TestSettings.Light, width, height)
        {
            RenderScale = Scale,
            SmoothScroll = false,
        };
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(w, h);
        backend.Render(builder.Build(), surface);
        var pixels = new byte[w * h * 4];
        surface.ReadPixelsSrgb(pixels);
        GoldenImage.Match(w, h, pixels, golden);
        return (pixels, w);
    }

    private static Color At((byte[] Pixels, int Width) drawn, float xDp, float yDp)
    {
        var i = ((int)(yDp * Scale) * drawn.Width + (int)(xDp * Scale)) * 4;
        return Color.FromRgb(drawn.Pixels[i], drawn.Pixels[i + 1], drawn.Pixels[i + 2]);
    }

    private static void ShouldBeNear(Color actual, uint rgb, string because)
    {
        var expected = Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
        Math.Abs(actual.R - expected.R).Should().BeLessThanOrEqualTo(2, $"red: {because}, read {actual}");
        Math.Abs(actual.G - expected.G).Should().BeLessThanOrEqualTo(2, $"green: {because}, read {actual}");
        Math.Abs(actual.B - expected.B).Should().BeLessThanOrEqualTo(2, $"blue: {because}, read {actual}");
    }

    [Fact]
    public void FluentsInput_HasADarkerBottom_InEveryState()
    {
        var drawn = Draw(BorderScenes.FluentInput(), 240, 136, "border-fluent-input");

        foreach (var (top, stroke, accessible) in new[] { (8f, 0xD1D1D1u, 0x616161u), (52f, 0xC7C7C7u, 0x575757u), (96f, 0xB3B3B3u, 0x4D4D4Du) })
        {
            ShouldBeNear(At(drawn, 120, top + 0.25f), stroke, "the top side");
            ShouldBeNear(At(drawn, 20.25f, top + 16), stroke, "the start side");
            ShouldBeNear(At(drawn, 219.75f, top + 16), stroke, "the end side");
            ShouldBeNear(At(drawn, 120, top + 31.75f), accessible, "the bottom side");
            ShouldBeNear(At(drawn, 120, top + 30.5f), 0xFFFFFF, "1dp of it and no more");
        }

        // Where the darker bottom meets a side, on the line from the box's corner to the inner one, a pixel is a mix of both.
        At(drawn, 21.5f, 38).R.Should().BeInRange(0x61 + 40, 0xD1 - 20, "the seam of the first field's bottom start corner");
    }

    [Fact]
    public void MaterialsField_IsOutlinedByOne_AndByThreeUnderFocus()
    {
        var drawn = Draw(BorderScenes.MaterialOutlinedField(), 240, 144, "border-material-field");

        ShouldBeNear(At(drawn, 120, 8.25f), 0x79747E, "1dp of the outline role at rest");
        ShouldBeNear(At(drawn, 120, 9.25f), 0xFFFFFF, "and no more");
        ShouldBeNear(At(drawn, 120, 82.25f), 0x6750A4, "3dp of primary under focus");
        ShouldBeNear(At(drawn, 120, 83.25f), 0xFFFFFF, "and no more");
        ShouldBeNear(At(drawn, 20.25f, 36), 0x79747E, "its start side");
    }

    [Fact]
    public void ADashAndAGap_AndADotAndAGap_RunAlongASide()
    {
        var drawn = Draw(BorderScenes.DashedAndDotted(), 320, 128, "border-dashes");

        // The share of the pixels along a side that the line paints, and how often it starts again.
        (double Painted, int Runs) Along(float x0, float x1, float y)
        {
            var (painted, runs, before) = (0, 0, false);
            var from = (int)(x0 * Scale);
            var to = (int)(x1 * Scale);
            for (var x = from; x < to; x++)
            {
                var on = At(drawn, x / Scale, y).R < 160;
                if (on) painted++;
                if (on && !before) runs++;
                before = on;
            }
            return (painted / (double)(to - from), runs);
        }

        // Carbon's 1px dashes are 3 and 2: three fifths of the side, a run every 5.
        var carbon = Along(16, 144, 16.25f);
        carbon.Painted.Should().BeInRange(0.55, 0.65, "a dash of three widths and a gap of two");
        carbon.Runs.Should().BeInRange(24, 27, "128 / 5");

        // The straight part of the top side of the 2dp dashed box, 4 pixels at this scale: two widths and one, 4 and 2.
        var dashed = Along(172, 212, 16.5f);
        dashed.Painted.Should().BeInRange(0.45, 0.75);
        dashed.Runs.Should().BeInRange(6, 7, "40 / 6");

        // And the dotted one: 2 and 2.
        var dotted = Along(252, 292, 16.5f);
        dotted.Painted.Should().BeInRange(0.4, 0.6, "a dot one width across and a gap one width");
        dotted.Runs.Should().BeInRange(9, 11, "40 / 4");
    }

    [Fact]
    public void AnAccentBarTapers_AndARuleRunsUnderTheHeader()
    {
        var drawn = Draw(BorderScenes.Accents(), 320, 128, "border-accents");

        ShouldBeNear(At(drawn, 17, 64), 0x0F6CBD, "the bar at its middle");
        ShouldBeNear(At(drawn, 21, 64), 0xF3F3F3, "4dp of it and no more");
        ShouldBeNear(At(drawn, 16.25f, 16.25f), 0xFFFFFF, "outside the card's corner");
        ShouldBeNear(At(drawn, 80, 17), 0xF3F3F3, "no top side: the bar tapers to nothing before the middle");
        ShouldBeNear(At(drawn, 240, 47.75f), 0x616161, "the rule along the header's bottom");
        ShouldBeNear(At(drawn, 240, 48.25f), 0xF3F3F3, "1dp of it");
    }
}
