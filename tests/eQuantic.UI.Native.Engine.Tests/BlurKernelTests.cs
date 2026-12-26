using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The kernel a radius gets is the Gaussian CSS names by it (#2914): the pyramid's four depths drew every radius past 16
/// device pixels alike, and a radius within a depth changed nothing.
/// </summary>
public class BlurKernelTests(ITestOutputHelper output)
{
    /// <summary>The integral of a Gaussian, to a tenth of a millionth (Abramowitz and Stegun 7.1.26 on each side).</summary>
    private static double Below(double x)
    {
        var t = 1 / (1 + 0.3275911 * Math.Abs(x) / Math.Sqrt(2));
        var tail = t * (0.254829592 + t * (-0.284496736 + t * (1.421413741 + t * (-1.453152027 + t * 1.061405429)))) * Math.Exp(-x * x / 2) / 2;
        return x >= 0 ? 1 - tail : tail;
    }

    /// <summary>An edge between nothing and white, blurred, against the Gaussian's, at every place an edge can have in
    /// the coarsest texel.</summary>
    [Theory]
    [InlineData(1f)]
    [InlineData(2f)]
    [InlineData(3.3f)]
    [InlineData(4f)]
    [InlineData(5.9f)]
    [InlineData(8f)]
    [InlineData(12f)]
    [InlineData(16f)]
    [InlineData(24f)]
    [InlineData(37f)]
    public void AnEdge_IsTheGaussiansEdge(float deviation)
    {
        var kernel = BlurKernel.Gaussian(deviation, deviation);
        const int width = 512;
        var worst = 0.0;
        for (var place = 0; place < 1 << kernel.Levels; place += Math.Max(1, (1 << kernel.Levels) / 8))
        {
            var edge = width / 2 + place;
            var image = new BlurImage(width, 1 << Math.Max(1, kernel.Levels));
            for (var y = 0; y < image.Height; y++)
                for (var x = edge; x < width; x++)
                    Array.Fill(image.PremultipliedSrgb, (byte)255, (y * width + x) * 4, 4);

            var blurred = Blur.Apply(image, kernel);

            for (var x = 0; x < width; x++)
                worst = Math.Max(worst, Math.Abs(blurred.PremultipliedSrgb[x * 4] / 255.0 - Below((x + 0.5 - edge) / deviation)));
        }
        output.WriteLine($"{deviation} px: {kernel}, {worst:P2} at most");
        worst.Should().BeLessThan(0.025, "a level stores eight bits, and what is left is under six steps of them");
    }

    /// <summary>Along each axis its own: a box stretched on one is blurred further on it.</summary>
    [Fact]
    public void EachAxis_HasItsOwnDeviation()
    {
        var kernel = BlurKernel.Gaussian(18, 13);
        var image = new BlurImage(256, 256);
        for (var y = 128; y < 256; y++)
            for (var x = 128; x < 256; x++)
                Array.Fill(image.PremultipliedSrgb, (byte)255, (y * 256 + x) * 4, 4);

        var blurred = Blur.Apply(image, kernel).PremultipliedSrgb;

        // Far down the block only the edge across counts, and far across it only the edge down.
        for (var at = 100; at < 156; at += 4)
        {
            (blurred[(250 * 256 + at) * 4] / 255.0).Should().BeApproximately(Below((at + 0.5 - 128) / 18), 0.02, $"across, at {at}");
            (blurred[(at * 256 + 250) * 4] / 255.0).Should().BeApproximately(Below((at + 0.5 - 128) / 13), 0.02, $"down, at {at}");
        }
    }

    /// <summary>A backdrop's kernel is the one it always had.</summary>
    [Fact]
    public void ABackdropsKernel_IsItsDepthAtThePublishedReach() =>
        BlurKernel.Backdrop(12).Should().Be(new BlurKernel(3, 1, 1));

    private static DisplayListBuilder ABlurred(Rect box, float blur, RRect? clip = null)
    {
        var builder = new DisplayListBuilder();
        if (clip is { } cut) builder.PushClip(cut);
        builder.PushLayer(1, blur);
        builder.FillRect(box, Paint.Solid(Color.Black));
        builder.PopLayer();
        if (clip is not null) builder.PopClip();
        return builder;
    }

    /// <summary>The target is the box and its spread, never the surface, and every level halves it exactly.</summary>
    [Fact]
    public void ABlurredLayersTarget_IsAsLargeAsItsGlow()
    {
        var layer = ABlurred(new Rect(1000, 800, 40, 40), 10).Build().BlurredLayerAt(0, 2880, 1800)!;

        layer.X.Should().BeInRange(966, 970);
        layer.Y.Should().BeInRange(766, 770);
        layer.Width.Should().BeInRange(100, 128);
        (layer.Width % (1 << layer.Kernel.Levels)).Should().Be(0);
        layer.Content.Commands[0].Transform.M31.Should().Be(-layer.X);
    }

    /// <summary>A layer counts as reaching the surface when its glow does, alone or inside another, and through its clip.</summary>
    [Fact]
    public void AGlowThatReachesTheSurface_IsDrawn()
    {
        ABlurred(new Rect(110, 0, 50, 50), 4).Build().LayerMeetsSurface(0, 100, 100).Should().BeTrue();
        ABlurred(new Rect(120, 0, 50, 50), 4).Build().LayerMeetsSurface(0, 100, 100).Should().BeFalse("its glow ends twelve pixels from it");
        ABlurred(new Rect(110, 0, 50, 50), 4, new RRect(new Rect(105, 0, 80, 80))).Build()
            .LayerMeetsSurface(0, 100, 100).Should().BeFalse("what is around it cuts the glow off the surface");

        DisplayList Within(float left)
        {
            var builder = new DisplayListBuilder();
            builder.PushLayer(0.5f);
            builder.DrawPicture(ABlurred(new Rect(left, 0, 50, 50), 4).PictureFrom(0), Matrix2D.Identity);
            builder.PopLayer();
            return builder.Build();
        }
        Within(110).LayerMeetsSurface(0, 100, 100).Should().BeTrue("the layer inside it casts there");
        Within(120).LayerMeetsSurface(0, 100, 100).Should().BeFalse();
    }

    /// <summary>A picture drawn again somewhere else is as blurred there: an exit replays what left.</summary>
    [Fact]
    public void APictureOfABlurredLayer_MovesWithItsBlur()
    {
        static byte[] Pixels(DisplayList list)
        {
            using var backend = new ReferenceBackend();
            using var surface = backend.CreateSurface(160, 160);
            backend.Render(list, surface);
            var bytes = new byte[160 * 160 * 4];
            surface.ReadPixelsSrgb(bytes);
            return bytes;
        }
        var moved = new DisplayListBuilder();
        moved.DrawPicture(ABlurred(new Rect(10, 20, 40, 40), 6).PictureFrom(0), Matrix2D.Translation(50, 40));

        Pixels(moved.Build()).Should().Equal(Pixels(ABlurred(new Rect(60, 60, 40, 40), 6).Build()));
    }

    /// <summary>A backdrop inside a blurred layer has nothing behind it to blur, as in any layer, on every renderer.</summary>
    [Fact]
    public void ABackdropInsideABlurredLayer_DrawsNothing()
    {
        var builder = new DisplayListBuilder();
        builder.PushLayer(1, 4);
        builder.FillRect(new Rect(20, 20, 40, 40), Paint.Solid(Color.Black));
        builder.BackdropBlur(new RRect(new Rect(30, 30, 40, 40)), 8);
        builder.PopLayer();

        builder.Build().BlurredLayerAt(0, 100, 100)!.Content.Commands.ToArray()
            .Should().ContainSingle().Which.Kind.Should().Be(DrawCommandKind.FillRRect);
    }

    /// <summary>The clip around a blurred layer is its composite's, and the clip again after it.</summary>
    [Fact]
    public void TheClipAroundABlurredLayer_IsTheLayers()
    {
        var builder = new DisplayListBuilder();
        builder.PushClip(new RRect(new Rect(0, 0, 50, 50)));
        builder.PushLayer(1, 4);
        builder.FillRect(new Rect(0, 0, 80, 80), Paint.Solid(Color.Black));
        builder.PopLayer();
        builder.FillRect(new Rect(0, 0, 80, 80), Paint.Solid(Color.Black));
        builder.PopClip();

        var commands = builder.Build().Commands;
        commands[0].Clip!.Value.Rect.Should().Be(new Rect(0, 0, 50, 50));
        commands[1].Clip.Should().BeNull();
        commands[3].Clip!.Value.Rect.Should().Be(new Rect(0, 0, 50, 50));
    }
}
