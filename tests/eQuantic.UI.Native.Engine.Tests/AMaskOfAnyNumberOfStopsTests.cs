using System.Collections;
using System.Diagnostics;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A mask takes ANY number of stops on Photon as it does on the web (#1938, the gate's D1, M1 and L1): the stop
/// texture is 2D (<see cref="MaskStops"/>), the stop at a position is found by a binary search, nothing is allocated
/// for a list before its count is set against what a texture holds, and a list past that bound is resampled, never
/// refused, so no frame throws. The opacities expected here come from the vocabulary's own
/// <see cref="OpacityGradient.OpacityAt"/>, a linear scan over the resolved list, or from the ramp's formula, never
/// from the lookup under test.
/// </summary>
public class AMaskOfAnyNumberOfStopsTests
{
    private const int HundredThousand = 100_000;

    /// <summary>A sawtooth of <paramref name="count"/> stops: ten teeth along the ray, each rising from 0 to 1, so
    /// every pixel sits between two stops of the list and a wrong one shows as a wrong opacity.</summary>
    private static OpacityStop[] Sawtooth(int count) => Enumerable.Range(0, count)
        .Select(i => new OpacityStop(i / (float)(count - 1), (i * 10L % count) / (float)count))
        .ToArray();

    private static byte[] Render(Action<DisplayListBuilder> compose, int width, int height)
    {
        var builder = new DisplayListBuilder();
        builder.Clear(Color.Transparent);
        compose(builder);
        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(width, height);
        backend.Render(builder.Build(), surface);
        var pixels = new byte[width * height * 4];
        surface.ReadPixelsSrgb(pixels);
        return pixels;
    }

    private static void WhiteBoxUnder(DisplayListBuilder builder, OpacityGradient mask, Rect box, TextureData stops)
    {
        builder.PushOpacityMaskLayer(box, mask.Accept(OpacityMaskGeometry.Shared, box), stops);
        builder.FillRect(box, Paint.Solid(Color.White));
        builder.PopLayer();
    }

    // ---- the layout ----------------------------------------------------------------------------

    [Fact]
    public void AListPastOneRow_IsLaidOutInRowsOf4096_TheOffsetsFirst_TheLastStopRepeatedToTheRowsEnd()
    {
        var stops = Sawtooth(5000);

        var texture = new MaskStops(stops).Texture();

        (texture.Width, texture.Height).Should().Be((4096, 4), "two rows of offsets, then two of opacities");
        texture.FloatAt(4095, 0).Should().Be(stops[4095].Offset);
        texture.FloatAt(903, 1).Should().Be(stops[4999].Offset, "stop 4999 is column 903 of the second row");
        texture.FloatAt(903, 3).Should().Be(stops[4999].Opacity, "and its opacity two rows further down");
        texture.FloatAt(4095, 1).Should().Be(stops[4999].Offset, "the cells past the last stop repeat it");
        texture.FloatAt(4095, 3).Should().Be(stops[4999].Opacity);
    }

    [Fact]
    public void TheLookup_OverEveryRow_AnswersWhatTheVocabularyAnswers_HardStepsAcrossARowsEndIncluded()
    {
        // A hard step whose two stops straddle the end of the first row (stops 4095 and 4096 share an offset).
        var stops = Sawtooth(9000);
        stops[4096] = stops[4096] with { Offset = stops[4095].Offset };
        var mask = new LinearOpacityGradient(90, stops);
        var texture = new MaskStops(mask.Resolved).Texture();
        var random = new Random(1938);

        var positions = new List<float> { -1f, 0f, 1f, 2f, float.NaN, LayerOpacityMask.Beyond, -LayerOpacityMask.Beyond,
            stops[4095].Offset, MathF.BitDecrement(stops[4095].Offset), MathF.BitIncrement(stops[4095].Offset) };
        positions.AddRange(mask.Resolved.Select(stop => stop.Offset).Where((_, i) => i % 97 == 0));
        for (var i = 0; i < 2000; i++) positions.Add((float)random.NextDouble() * 1.2f - 0.1f);

        foreach (var t in positions)
            LayerOpacityMask.OpacityAt(texture, t).Should().Be(mask.OpacityAt(t), $"at t = {t}");
    }

    // ---- a hundred thousand stops, drawn ------------------------------------------------------------

    [Fact]
    public void AHundredThousandStops_AreDrawn_TheirOpacityAtEveryPixelCentre_Within1Of255()
    {
        var mask = new LinearOpacityGradient(90, Sawtooth(HundredThousand));
        var box = new Rect(4, 4, 200, 24);

        var pixels = Render(b => WhiteBoxUnder(b, mask, box, new MaskStops(mask.Resolved).Texture()), 208, 32);

        var worst = 0f;
        for (var x = (int)box.Left; x < (int)box.Right; x++)
        {
            var expected = mask.OpacityAt((x + 0.5f - box.X) / box.Width) * 255f;
            for (var y = (int)box.Top; y < (int)box.Bottom; y++)
                worst = MathF.Max(worst, MathF.Abs(pixels[(y * 208 + x) * 4 + 3] - expected));
        }
        worst.Should().BeLessThanOrEqualTo(1f, "every pixel finds its own two stops among a hundred thousand");
    }

    /// <summary>
    /// A hundred thousand stops over a million device pixels: a linear scan reads fifty thousand texels a pixel, fifty
    /// billion in the frame, and stalls it for minutes; the binary search reads seventeen. The deadline is generous,
    /// thousands of times what the search takes, so a slow runner does not fail it and a scan cannot pass it.
    /// </summary>
    [Fact]
    public async Task AHundredThousandStops_OverAMillionPixels_DoNotStallTheFrame()
    {
        var mask = new LinearOpacityGradient(90, Sawtooth(HundredThousand));
        var box = new Rect(0, 0, 1024, 1024);
        var stops = new MaskStops(mask.Resolved).Texture();
        var clock = Stopwatch.StartNew();

        var drawing = Task.Run(() => Render(b => WhiteBoxUnder(b, mask, box, stops), 1024, 1024));
        var finished = await Task.WhenAny(drawing, Task.Delay(TimeSpan.FromSeconds(10))) == drawing;

        finished.Should().BeTrue($"a frame of a hundred thousand stops is drawn in seconds, not stalled ({clock.Elapsed})");
        (await drawing)[(512 * 1024 + 512) * 4 + 3].Should().BeCloseTo(
            (byte)MathF.Round(mask.OpacityAt(512.5f / 1024) * 255), 1, "and drawn right");
    }

    // ---- past what a texture holds --------------------------------------------------------------

    /// <summary>A list as long as asked for, whose stops are computed when read and never stored: offset i/(N−1) and
    /// the opacity of a ramp from 1 to 0 there, so the expected opacity anywhere is the ramp's.</summary>
    private sealed class Ramp(int count) : IReadOnlyList<OpacityStop>
    {
        public int Count => count;

        public OpacityStop this[int index] => new((float)((double)index / (count - 1)), (float)(1 - (double)index / (count - 1)));

        public IEnumerator<OpacityStop> GetEnumerator()
        {
            for (var i = 0; i < count; i++) yield return this[i];
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    [Fact]
    public void AListOfTwoBillionStops_IsResampledToWhatATextureHolds_WithoutAllocatingTheList()
    {
        var list = new Ramp(int.MaxValue);
        var before = GC.GetAllocatedBytesForCurrentThread();

        var stops = new MaskStops(list);
        var texture = stops.Texture();

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        stops.Count.Should().Be(MaskStops.MaxCount);
        (texture.Width, texture.Height).Should().Be((MaskStops.TextureWidth, MaskStops.TextureWidth));
        allocated.Should().BeLessThan(160L * 1024 * 1024,
            "the texture of the stops drawn, 64 MB of floats and their 64 MB of bytes, and nothing for the two billion given");
        stops[0].Should().Be(list[0], "the first stop is kept");
        stops[MaskStops.MaxCount - 1].Should().Be(list[int.MaxValue - 1], "and the last");
        foreach (var j in new[] { 1, 4095, 4096, 1_000_000, MaskStops.MaxCount - 2 })
            stops[j].Should().Be(list[(int)((long)j * (int.MaxValue - 1) / (MaskStops.MaxCount - 1))],
                "every stop drawn is one of the given ones, chosen by index");
    }

    /// <summary>
    /// A mask of more stops than a texture holds, through the host's own cache and onto a frame: nothing throws, and the
    /// mask is exact at every stop it keeps and linear between them, which on a ramp is the ramp itself.
    /// </summary>
    [Fact]
    public void AMaskPastTheBound_IsDrawnByTheFrame_ResampledAndExact_NeverRefused()
    {
        var mask = new LinearOpacityGradient(90, new Ramp(MaskStops.MaxCount + 5_000));
        var box = new Rect(0, 0, 256, 4);
        var cache = new OpacityStopCache();

        var pixels = Render(b => WhiteBoxUnder(b, mask, box, cache.For(mask)), 256, 4);

        var worst = 0f;
        for (var x = 0; x < 256; x++)
            worst = MathF.Max(worst, MathF.Abs(pixels[(1 * 256 + x) * 4 + 3] - (1 - (x + 0.5f) / 256) * 255f));
        worst.Should().BeLessThanOrEqualTo(1f, "the resampled ramp is the ramp");
    }

    // ---- a masked layer with no stops to read (the gate's H1) -----------------------------------

    /// <summary>A frame whose masked layer names no stop texture: no builder makes one, but the normative Reference
    /// must draw it as the GPU does, which has no unmasked composite to fall back to and draws nothing.</summary>
    private static DisplayList MaskWithoutStops()
    {
        var builder = new DisplayListBuilder();
        builder.Clear(Color.Transparent);
        var box = new Rect(0, 0, 16, 16);
        var mask = new LinearOpacityGradient(90, [new(0, 1), new(1, 1)]);
        WhiteBoxUnder(builder, mask, box, new MaskStops(mask.Resolved).Texture());
        var built = builder.Build();
        var commands = built.Commands.ToArray();
        var begin = Array.FindIndex(commands, command => command.Kind == DrawCommandKind.BeginLayer);
        commands[begin] = commands[begin] with { TextureId = -1 };
        return new DisplayList(commands, built.Textures.ToArray());
    }

    [Fact]
    public void AMaskedLayerWithNoStops_DrawsNothing_OnTheReference_AsOnTheGpu()
    {
        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(16, 16);
        backend.Render(MaskWithoutStops(), surface);
        var pixels = new byte[16 * 16 * 4];
        surface.ReadPixelsSrgb(pixels);

        pixels.Where((_, i) => i % 4 == 3).Should().OnlyContain(alpha => alpha == 0,
            "a masked layer is never composited unmasked: the GPU draws nothing of it, and so does the Reference");
    }

    /// <summary>
    /// There is no stop list that holds no stops: <see cref="MaskStops"/> is a class, built only by its constructor,
    /// which refuses an empty list. As a struct, its <c>default</c> held a count of nothing and no list, and its
    /// <see cref="MaskStops.Texture"/> divided by zero.
    /// </summary>
    [Fact]
    public void AStopListWithNoStops_CannotExist_SoNoTextureDividesByItsCount()
    {
        typeof(MaskStops).IsValueType.Should().BeFalse("a value type has a default nobody built, with no stops in it");
        var empty = () => new MaskStops([]);
        empty.Should().Throw<ArgumentOutOfRangeException>("and the one way to build it refuses an empty list");
    }
}
