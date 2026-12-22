using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine;

/// <summary>
/// The stops an <see cref="OpacityMask"/> layer draws with (#1938), and the data texture that carries them to every
/// backend: the vocabulary's <see cref="OpacityGradient.Resolved"/> list, which takes ANY number of stops, laid out
/// in rows of at most <see cref="TextureWidth"/> texels.
/// <para>
/// The texture is <see cref="TextureFormat.R32Float"/>, <see cref="TextureWidth"/> wide (or as wide as the stops
/// are, below it) and <c>2 × rows</c> tall: stop <c>i</c>'s offset at column <c>i % width</c> of row
/// <c>i / width</c>, and its opacity at the same column of row <c>rows + i / width</c>. The cells past the last
/// stop repeat the last stop, which changes no opacity anywhere: the lookup finds the last stop at or before a
/// position, and a copy of the last stop at its own offset answers what the last stop answers. So the stop count
/// is the texture's own <c>width × rows</c>, and nothing else has to carry it.
/// </para>
/// <para>
/// THE BOUND IS THE TEXTURE ANY DEVICE CAN HOLD, NOT A LIMIT ON THE VOCABULARY. A display list is recorded once and
/// drawn by whichever backend the host has, and the Reference backend is the normative one, so the bound is the
/// same on every backend: 4096 texels on each axis, the 2D dimension every Vulkan device must support
/// (<c>maxImageDimension2D</c>) and half of the least any Metal device supports. That holds
/// <see cref="MaxCount"/> stops, 4096 × 2048 = 8,388,608, more than any mask drawn from data reaches. Past it the
/// list is RESAMPLED by index, never refused: stop <c>j</c> of the <see cref="MaxCount"/> drawn is the given
/// stop <c>⌊j·(N−1)/(MaxCount−1)⌋</c>, so the first and the last are kept, every drawn stop is one of the given
/// ones at its own offset and opacity, and the mask is exact at each of them and linear between them. Nothing is
/// allocated for a list before its count is set against the bound, and nothing throws during a frame.
/// </para>
/// <para>
/// A class, as <see cref="TextureData"/> and <see cref="Picture"/> are: it holds a list it has checked, and a struct's
/// <c>default</c> held none, with a count of nothing that <see cref="Texture"/> divided by.
/// </para>
/// </summary>
public sealed class MaskStops
{
    /// <summary>The widest row of a stop texture, and the most rows it has: 4096, a dimension every device
    /// holds.</summary>
    public const int TextureWidth = 4096;

    /// <summary>The most stops a texture holds: 4096 columns × 2048 rows of offsets (and as many of opacities).
    /// A longer list is resampled to this many.</summary>
    public const int MaxCount = TextureWidth * (TextureWidth / 2);

    private readonly IReadOnlyList<OpacityStop> _resolved;

    /// <summary>The stops of <paramref name="resolved"/>, a list whose offsets never decrease: pass
    /// <see cref="OpacityGradient.Resolved"/>, the one list every target draws.</summary>
    /// <exception cref="ArgumentOutOfRangeException">An empty list, which has no opacity to give.</exception>
    public MaskStops(IReadOnlyList<OpacityStop> resolved)
    {
        ArgumentNullException.ThrowIfNull(resolved);
        if (resolved.Count == 0)
            throw new ArgumentOutOfRangeException(nameof(resolved), "A mask has at least one stop.");
        _resolved = resolved;
        Count = Math.Min(resolved.Count, MaxCount);
    }

    /// <summary>How many stops are drawn: the list's count, or <see cref="MaxCount"/> for a longer list.</summary>
    public int Count { get; }

    /// <summary>The <paramref name="index"/>th stop drawn: the list's own, or, past the bound, the one the
    /// resampling keeps.</summary>
    public OpacityStop this[int index] => _resolved[SourceIndex(index)];

    /// <summary>Which stop of the list the <paramref name="index"/>th drawn one is: itself, or, past the bound,
    /// <c>⌊index·(N−1)/(Count−1)⌋</c>, which keeps the first and the last.</summary>
    private int SourceIndex(int index) => Count == _resolved.Count
        ? index
        : (int)((long)index * (_resolved.Count - 1) / (Count - 1));

    /// <summary>The texture these stops are read from on every backend, laid out as the type says.</summary>
    public TextureData Texture()
    {
        var width = Math.Min(Count, TextureWidth);
        var rows = (Count + width - 1) / width;
        var cells = width * rows;
        var values = new float[cells * 2];
        for (var i = 0; i < cells; i++)
        {
            var stop = this[Math.Min(i, Count - 1)];
            values[i] = stop.Offset;
            values[cells + i] = stop.Opacity;
        }
        return TextureData.Floats(width, rows * 2, values);
    }
}
