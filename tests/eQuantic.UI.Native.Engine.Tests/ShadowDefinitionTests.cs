using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A box's shadows on Photon, held to the one definition every target draws (#2482, design D1): the order of the list, the
/// cut under the box, the corner of a spread, the Gaussian of the blur and the inner shadow inside the border. Each scene is
/// drawn by the Reference backend and read pixel by pixel, as a browser reads the web's <c>box-shadow</c>.
/// </summary>
public class ShadowDefinitionTests
{
    private const int Width = 200;
    private const int Height = 160;

    private static readonly Color White = Color.FromRgb(0xFF, 0xFF, 0xFF);
    private static readonly Color Black = Color.FromRgb(0, 0, 0);
    private static readonly Color Red = Color.FromRgb(0xFF, 0, 0);
    private static readonly Color Blue = Color.FromRgb(0, 0, 0xFF);

    /// <summary>A box at (60, 50) of 80 by 48 over a page.</summary>
    private static byte[] Render(BoxStyle style, Color? page = null, TextDirection direction = TextDirection.LeftToRight)
    {
        var stack = new Stack();
        stack.Add(new Box(new BoxStyle { Width = Width, Height = Height, Background = new ColorToken(page ?? White) }));
        stack.Add(new Positioned(new Box(style with { Width = 80, Height = 48 }), top: 50, start: 60));
        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(Width, Height);
        var host = new PhotonHost(new Directionality(direction, stack), PhotonTheme.Instance, TestSettings.Light, Width, Height);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        backend.Render(builder.Build(), surface);
        var pixels = new byte[Width * Height * 4];
        surface.ReadPixelsSrgb(pixels);
        return pixels;
    }

    private static Color At(byte[] pixels, int x, int y)
    {
        var at = (y * Width + x) * 4;
        return Color.FromRgb(pixels[at], pixels[at + 1], pixels[at + 2]);
    }

    private static void ShouldBeNear(Color actual, Color expected, string because)
    {
        Math.Abs(actual.R - expected.R).Should().BeLessThanOrEqualTo(2, $"red: {because}, read {actual}");
        Math.Abs(actual.G - expected.G).Should().BeLessThanOrEqualTo(2, $"green: {because}, read {actual}");
        Math.Abs(actual.B - expected.B).Should().BeLessThanOrEqualTo(2, $"blue: {because}, read {actual}");
    }

    private static ShadowSpec Ring(float spread, Color color) => new(0, 0, 0, spread, new ColorToken(color));

    [Fact]
    public void TheFirstOfTheList_IsOnTop()
    {
        var pixels = Render(new BoxStyle { Shadows = [Ring(10, Red), Ring(20, Blue)] });

        ShouldBeNear(At(pixels, 55, 74), Red, "5 out of the edge the first ring, red, is on top");
        ShouldBeNear(At(pixels, 45, 74), Blue, "15 out only the second reaches");
    }

    [Fact]
    public void AnOuterShadow_IsNeverUnderItsBox()
    {
        ShouldBeNear(At(Render(new BoxStyle { Shadows = [Ring(10, Black)] }), 100, 74), White,
            "a box with no fill shows the page, not its own shadow");

        var translucent = Render(new BoxStyle
        {
            Background = new ColorToken(Color.FromRgba(255, 255, 255, 128)),
            Shadows = [new ShadowSpec(0, 8, 16, 0, new ColorToken(Black))],
        }, page: Blue);
        ShouldBeNear(At(translucent, 100, 74), Color.FromRgb(128, 128, 255),
            "white at half over blue, with nothing of the shadow in it");
    }

    [Fact]
    public void ASpread_KeepsASquareCornerSquare()
    {
        var pixels = Render(new BoxStyle { Shadows = [Ring(10, Black)] });

        ShouldBeNear(At(pixels, 60 + 80 + 9, 50 + 48 + 9), Black, "9 along the diagonal out of the corner");
    }

    /// <summary>A corner tighter than the spread takes the spread times 1 + (r − 1)³: 10 under 20 is 27.5.</summary>
    [Fact]
    public void ASpreadWiderThanACorner_TakesTheCubicRule()
    {
        var builder = new DisplayListBuilder();
        builder.ShadowRRect(new RRect(new Rect(0, 0, 80, 48), new CornerRadii(10)), 0, 0, 0, 20, Black);

        var shape = builder.Build().Commands.ToArray().Single().Shadow!.Value.Shape;

        shape.Radii.Should().Be(new CornerRadii(27.5f));
        shape.Rect.Should().Be(new Rect(-20, -20, 120, 88));
    }

    [Theory]
    [InlineData(TextDirection.LeftToRight)]
    [InlineData(TextDirection.RightToLeft)]
    public void AShadowCastSideways_FallsWhereItsOffsetSays_InEitherDirection(TextDirection direction)
    {
        var pixels = Render(new BoxStyle { Shadows = [new ShadowSpec(-6, 0, 16, 0, new ColorToken(Black))] }, direction: direction);

        At(pixels, 60 - 4, 74).R.Should().BeLessThan(At(pixels, 140 + 3, 74).R, "the offset is to the left of the screen");
    }

    [Fact]
    public void ARingOverALevel_IsTheRingAlone()
    {
        var pixels = Render(new BoxStyle { Elevation = 3, Shadows = [Ring(1, Red)] });

        ShouldBeNear(At(pixels, 59, 74), Red, "the box's own shadows are on top of its elevation's");
    }

    [Fact]
    public void AnInnerShadow_IsInsideTheBorder()
    {
        var pixels = Render(new BoxStyle
        {
            Background = new ColorToken(Blue),
            BorderWidth = 3,
            BorderColor = new ColorToken(Red),
            Shadows = [new ShadowSpec(0, 0, 0, 4, new ColorToken(Black)) { Inner = true }],
        });

        for (var x = 60; x < 63; x++) ShouldBeNear(At(pixels, x, 74), Red, "the border");
        for (var x = 63; x < 67; x++) ShouldBeNear(At(pixels, x, 74), Black, "the inner ring starts inside it");
        ShouldBeNear(At(pixels, 67, 74), Blue, "then the fill");
    }

    [Fact]
    public void TheCornerOfABlurredSquare_IsTheGaussians()
    {
        var pixels = Render(new BoxStyle { Shadows = [new ShadowSpec(0, 0, 16, 0, new ColorToken(Black))] });

        var alpha = 1 - At(pixels, 60 + 80, 50 + 48).R / 255f;

        alpha.Should().BeInRange(0.20f, 0.25f, "half of a half, where a function of the distance gives near a half");
    }

    /// <summary>A shadow rides the slots its kind already had: the command did not grow for it.</summary>
    [Fact]
    public void ADrawCommand_DidNotGrow()
    {
        System.Runtime.CompilerServices.Unsafe.SizeOf<DrawCommand>().Should().Be(152);
    }

    // ---- the Gaussian -----------------------------------------------------------------------------

    public static TheoryData<float, float> Grid()
    {
        var data = new TheoryData<float, float>();
        foreach (var radius in new[] { 0f, 4f, 12f, 24f })
            foreach (var blur in new[] { 2f, 4f, 8f, 16f, 32f })
                data.Add(radius, blur);
        return data;
    }

    /// <summary>Photon's shadow of a box of 80 by 48 against the box's coverage blurred numerically by a Gaussian of
    /// σ = blur/2, at every pixel.</summary>
    [Theory]
    [MemberData(nameof(Grid))]
    public void TheShadow_IsWithinTwoPercentOfTheGaussian(float radius, float blur)
    {
        var sigma = blur / 2.0;
        var margin = (int)Math.Ceiling(3 * sigma) + 1;
        var (xs, ys) = (Centres(40 + margin), Centres(24 + margin));
        var reference = Blurred(40, 24, radius, sigma, xs, ys);

        var worst = 0.0;
        for (var j = 0; j < ys.Length; j++)
            for (var i = 0; i < xs.Length; i++)
            {
                var drawn = Sdf.ShadowCoverage(new Point((float)xs[i], (float)ys[j]), new Size(40, 24),
                    new CornerRadii(radius), blur, 1);
                worst = Math.Max(worst, Math.Abs(drawn - reference[j, i]));
            }

        worst.Should().BeLessThanOrEqualTo(0.02, $"radius {radius}, blur {blur}");
    }

    /// <summary>The centres of the pixels from -<paramref name="half"/> to +<paramref name="half"/>.</summary>
    private static double[] Centres(int half) => Enumerable.Range(0, 2 * half).Select(i => -half + i + 0.5).ToArray();

    /// <summary>The rounded rectangle's coverage, sampled four times across a pixel each way, convolved with a Gaussian along
    /// each axis: the mass of the Gaussian over each sample's cell, so the sum is exact for the samples' mask.</summary>
    private static double[,] Blurred(int halfWidth, int halfHeight, double radius, double sigma, double[] xs, double[] ys)
    {
        const int Samples = 4;
        var (columns, rows) = (2 * halfWidth * Samples, 2 * halfHeight * Samples);
        var mask = new bool[rows, columns];
        for (var j = 0; j < rows; j++)
            for (var i = 0; i < columns; i++)
            {
                var x = Math.Abs(-halfWidth + (i + 0.5) / Samples);
                var y = Math.Abs(-halfHeight + (j + 0.5) / Samples);
                var (qx, qy) = (x - (halfWidth - radius), y - (halfHeight - radius));
                mask[j, i] = qx <= 0 || qy <= 0 || qx * qx + qy * qy <= radius * radius;
            }

        double[,] Weights(double[] at, int cells, int half)
        {
            var weights = new double[at.Length, cells];
            for (var a = 0; a < at.Length; a++)
                for (var c = 0; c < cells; c++)
                {
                    var from = -half + (double)c / Samples;
                    weights[a, c] = Phi((from + 1.0 / Samples - at[a]) / sigma) - Phi((from - at[a]) / sigma);
                }
            return weights;
        }

        var across = Weights(xs, columns, halfWidth);
        var down = Weights(ys, rows, halfHeight);
        var along = new double[rows, xs.Length];
        for (var j = 0; j < rows; j++)
            for (var a = 0; a < xs.Length; a++)
            {
                var sum = 0.0;
                for (var i = 0; i < columns; i++)
                    if (mask[j, i]) sum += across[a, i];
                along[j, a] = sum;
            }

        var blurred = new double[ys.Length, xs.Length];
        for (var b = 0; b < ys.Length; b++)
            for (var a = 0; a < xs.Length; a++)
            {
                var sum = 0.0;
                for (var j = 0; j < rows; j++) sum += along[j, a] * down[b, j];
                blurred[b, a] = sum;
            }
        return blurred;
    }

    /// <summary>The normal distribution's cumulative, from the complementary error function to about 1e-7 (Numerical
    /// Recipes' Chebyshev fit).</summary>
    private static double Phi(double z)
    {
        var x = Math.Abs(z) / Math.Sqrt(2);
        var t = 1 / (1 + 0.5 * x);
        var erfc = t * Math.Exp(-x * x - 1.26551223 + t * (1.00002368 + t * (0.37409196 + t * (0.09678418
            + t * (-0.18628806 + t * (0.27886807 + t * (-1.13520398 + t * (1.48851587 + t * (-0.82215223
            + t * 0.17087277)))))))));
        return z >= 0 ? 1 - erfc / 2 : erfc / 2;
    }
}
