using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The stop textures an opacity mask draws with are kept by the resolved stops' VALUE (#1938): one texture for
/// any number of masks that write the same stops, a texture of its own for stops that differ by one float's last
/// bit, and nothing made again while the masks do not change.
/// </summary>
public class OpacityStopCacheTests
{
    private static OpacityGradient Fade(float last = 0f) =>
        new LinearOpacityGradient(90, [new(0.2f, 1), new(0.8f, last)]);

    [Fact]
    public void TwoMasks_WithEqualResolvedStops_ShareOneTexture()
    {
        var cache = new OpacityStopCache();
        var first = Fade();
        var second = new RadialOpacityGradient(new(0.5f, 0.5f), RadialExtent.ClosestSide, [new(0.2f, 1), new(0.8f, 0)]);

        var one = cache.For(first);
        var two = cache.For(second);

        two.Should().BeSameAs(one, "the stops are the same, whatever shape they fade along");
        cache.Created.Should().Be(1);
    }

    [Fact]
    public void StopsWrittenOutOfOrder_AndTheirResolvedForm_ShareOneTexture()
    {
        var cache = new OpacityStopCache();
        var written = new LinearOpacityGradient(90, [new(0.6f, 1), new(0.3f, 0)]);
        var resolved = new LinearOpacityGradient(90, [new(0.6f, 1), new(0.6f, 0)]);

        cache.For(written).Should().BeSameAs(cache.For(resolved), "the key is what is drawn, which is the resolved list");
    }

    [Fact]
    public void StopsThatDifferInOneFloatsLastBit_GetATextureOfTheirOwn()
    {
        var cache = new OpacityStopCache();
        var other = Fade(MathF.BitIncrement(0f));
        var one = cache.For(Fade());
        var two = cache.For(other);

        two.Should().NotBeSameAs(one);
        cache.Created.Should().Be(2);
        two.FloatAt(1, 1).Should().Be(MathF.BitIncrement(0f));
    }

    [Fact]
    public void TwoDifferentListsWithTheSameHash_NeverShareATexture()
    {
        var cache = new OpacityStopCache();
        var a = new LinearOpacityGradient(90, [new(0.25f, 1), new(0.75f, 0)]);
        var b = new LinearOpacityGradient(90, [new(0.25f, 1), new(0.75f, 0.5f)]);

        var one = cache.For(a, hash: 7);
        var two = cache.For(b, hash: 7);

        two.Should().NotBeSameAs(one, "an equal hash only finds the entry: the floats decide");
        two.FloatAt(1, 1).Should().Be(0.5f);
        cache.For(a, hash: 7).Should().BeSameAs(one, "and each is found again by its own value");
    }

    [Fact]
    public void AHundredUnchangedFrames_MakeNothingAgain()
    {
        var cache = new OpacityStopCache();
        var mask = Fade();
        var first = cache.For(mask);

        for (var frame = 0; frame < 100; frame++)
        {
            cache.For(mask).Should().BeSameAs(first);
            // A tree built again each frame holds a new but equal mask, as a component's build does.
            cache.For(Fade()).Should().BeSameAs(first);
        }

        cache.Created.Should().Be(1, "one texture, made once");
    }

    [Fact]
    public void TheTexture_HoldsTheResolvedOffsetsInRowZero_AndTheOpacitiesInRowOne()
    {
        var cache = new OpacityStopCache();
        var texture = cache.For(new LinearOpacityGradient(90, [new(0.6f, 1), new(0.3f, 0.25f), new(-1f, 0.5f)]));

        texture.Format.Should().Be(TextureFormat.R32Float);
        (texture.Width, texture.Height).Should().Be((3, 2));
        new[] { texture.FloatAt(0, 0), texture.FloatAt(1, 0), texture.FloatAt(2, 0) }
            .Should().Equal(new[] { 0.6f, 0.6f, 0.6f }, "an offset below an earlier one moves up to it, as CSS resolves");
        new[] { texture.FloatAt(0, 1), texture.FloatAt(1, 1), texture.FloatAt(2, 1) }
            .Should().Equal(new[] { 1f, 0.25f, 0.5f });
    }

    [Fact]
    public void PastTheBudget_TheLeastRecentlyUsedLeaves_AndTheOthersStay()
    {
        var cache = new OpacityStopCache();
        var first = new LinearOpacityGradient(90, [new(0, 0.001f)]);
        var kept = cache.For(first);
        var recent = new LinearOpacityGradient(90, [new(0, 0.002f)]);
        var recentTexture = cache.For(recent);
        for (var i = 3; i <= OpacityStopCache.MaxEntries; i++)
            cache.For(new LinearOpacityGradient(90, [new(0, i / 1000f)]));
        cache.Count.Should().Be(OpacityStopCache.MaxEntries);

        cache.For(recent).Should().BeSameAs(recentTexture, "touched, so it is now the most recently used");
        cache.For(new LinearOpacityGradient(90, [new(0, 0.9f)]));

        cache.Count.Should().Be(OpacityStopCache.MaxEntries, "one in, one out");
        cache.For(recent).Should().BeSameAs(recentTexture, "the one used last survives");
        cache.For(first).Should().NotBeSameAs(kept, "the one not used since the first is made again");
    }

    /// <summary>
    /// <see cref="OpacityStopCache.Shared"/> is process-wide and every hit moves its entry, so renders on several threads
    /// share one recency list: unguarded, they corrupted it, a hit touching a node an eviction had just removed. Eight
    /// threads hitting and evicting at once leave the cache whole: every answer is a texture of the stops asked for, and
    /// what is kept is within the budget and found again.
    /// </summary>
    [Fact]
    public void ManyThreads_HittingAndEvicting_LeaveTheCacheWhole()
    {
        var cache = new OpacityStopCache();
        var masks = Enumerable.Range(0, OpacityStopCache.MaxEntries * 2)
            .Select(i => (OpacityGradient)new LinearOpacityGradient(90, [new(0, i / 1000f)]))
            .ToArray();

        var act = () => Parallel.For(0, 8, new ParallelOptions { MaxDegreeOfParallelism = 8 }, thread =>
        {
            for (var round = 0; round < 4000; round++)
            {
                var mask = masks[(round * 7 + thread * 131) % masks.Length];
                var texture = cache.For(mask);
                if (texture.FloatAt(0, 1) != mask.Resolved[0].Opacity)
                    throw new InvalidOperationException($"A mask of opacity {mask.Resolved[0].Opacity} was handed {texture.FloatAt(0, 1)}.");
            }
        });

        act.Should().NotThrow("one lock guards the entries, the recency list and the instances");
        cache.Count.Should().BeLessThanOrEqualTo(OpacityStopCache.MaxEntries);
        var last = masks[^1];
        cache.For(last).Should().BeSameAs(cache.For(last), "and what it keeps is found again");
    }

    /// <summary>The same for slice 1's <see cref="PatternTileCache.Shared"/>, which had the same hole (#1950).</summary>
    [Fact]
    public void ManyThreads_KeepingAndFindingTiles_LeaveThePatternCacheWhole()
    {
        var cache = new PatternTileCache();
        // A tile of a quarter of the budget, so every fifth one evicts.
        const int side = 2048;
        var tile = TextureData.Rgba(side, side, new byte[side * side * 4]);

        var act = () => Parallel.For(0, 8, new ParallelOptions { MaxDegreeOfParallelism = 8 }, thread =>
        {
            for (var round = 0; round < 4000; round++)
            {
                var key = new PatternTileKey((UInt128)((round + thread) % 12), null, side, side, default);
                if (!cache.TryGet(key, out _)) cache.Add(key, tile);
            }
        });

        act.Should().NotThrow("one lock guards the tiles, the recency list and the bytes");
        cache.Bytes.Should().BeLessThanOrEqualTo(PatternTileCache.BudgetBytes);
        cache.Bytes.Should().Be(cache.Bytes / ((long)side * side * 4) * side * side * 4, "the bytes count whole tiles");
    }
}
