using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine;

/// <summary>
/// The stops a gradient of any number of them draws with (#2528), and the data texture that carries them to every
/// backend: the NORMATIVE lookup, which <c>tableColor</c> in <c>Sdf.slang</c> transliterates, laid out as
/// <see cref="MaskStops"/> lays a mask's.
/// <para>
/// The texture is <see cref="TextureFormat.R32Float"/>, <see cref="TextureWidth"/> wide (or as wide as the stops
/// are, below it) and five blocks of rows tall: each stop's offset, then its red, green, blue and alpha, stop
/// <c>i</c> at column <c>i % width</c> of row <c>block × rows + i / width</c>. The cells past the last stop repeat
/// it, which changes no colour anywhere, so the cell count is the texture's own <c>width × rows</c>.
/// </para>
/// <para>
/// The bound is the texture any device holds, 4096 texels on each axis, not a limit on the vocabulary: a longer list
/// is resampled by index, keeping the first and the last stop, and never refused. A class, as
/// <see cref="MaskStops"/> is, whose texture is made once and uploaded once, so a paint holding it costs no upload a
/// frame.
/// </para>
/// </summary>
public sealed class ColorStops
{
    /// <summary>The widest row of a stop texture, and the most rows it has: 4096, a dimension every device
    /// holds.</summary>
    public const int TextureWidth = 4096;

    /// <summary>The blocks of rows: the offsets, then red, green, blue and alpha.</summary>
    internal const int Blocks = 5;

    /// <summary>The most stops a texture holds: 4096 columns × 819 rows of each block. A longer list is resampled to
    /// this many.</summary>
    public const int MaxCount = TextureWidth * (TextureWidth / Blocks);

    private readonly IReadOnlyList<ColorStop> _stops;
    private TextureData? _texture;

    /// <summary>The stops of <paramref name="stops"/>, a list whose offsets never decrease, as a gradient's resolved
    /// stops are.</summary>
    /// <exception cref="ArgumentOutOfRangeException">An empty list, which has no colour to give.</exception>
    public ColorStops(IReadOnlyList<ColorStop> stops)
    {
        ArgumentNullException.ThrowIfNull(stops);
        if (stops.Count == 0)
            throw new ArgumentOutOfRangeException(nameof(stops), "A gradient has at least one stop.");
        _stops = stops;
        Count = Math.Min(stops.Count, MaxCount);
    }

    /// <summary>How many stops are drawn: the list's count, or <see cref="MaxCount"/> for a longer list.</summary>
    public int Count { get; }

    /// <summary>The <paramref name="index"/>th stop drawn: the list's own, or, past the bound, the one the
    /// resampling keeps.</summary>
    public ColorStop this[int index] => _stops[Count == _stops.Count
        ? index
        : (int)((long)index * (_stops.Count - 1) / (Count - 1))];

    /// <summary>The texture these stops are read from on every backend, made at the first read and kept.</summary>
    public TextureData Texture => _texture ??= Build();

    private TextureData Build()
    {
        var width = Math.Min(Count, TextureWidth);
        var rows = (Count + width - 1) / width;
        var cells = width * rows;
        var values = new float[cells * Blocks];
        for (var i = 0; i < cells; i++)
        {
            var stop = this[Math.Min(i, Count - 1)];
            values[i] = stop.Offset;
            values[cells + i] = stop.Color.R / 255f;
            values[cells * 2 + i] = stop.Color.G / 255f;
            values[cells * 3 + i] = stop.Color.B / 255f;
            values[cells * 4 + i] = stop.Color.A / 255f;
        }
        return TextureData.Floats(width, rows * Blocks, values);
    }

    /// <summary>
    /// The two colours a position falls between and how far it is from the first to the second, read from the texture
    /// the shader reads. Before the first stop it is the first colour, past the last the last one, and at a hard step
    /// the later stop's holds from the step on; a position that is not a number is past the end. The stop is found by a
    /// binary search for the first offset past the position.
    /// </summary>
    internal (Color From, Color To, float T) SpanAt(float position)
    {
        var texture = Texture;
        var width = texture.Width;
        var rows = texture.Height / Blocks;
        var count = width * rows;
        float Value(int index, int block) => texture.FloatAt(index % width, block * rows + index / width);
        Color At(int index) => new(Byte(Value(index, 1)), Byte(Value(index, 2)), Byte(Value(index, 3)), Byte(Value(index, 4)));
        static byte Byte(float value) => (byte)(value * 255f + 0.5f);

        var low = 0;
        var high = count;
        while (low < high)
        {
            var middle = (low + high) >>> 1;
            if (Value(middle, 0) <= position) low = middle + 1;
            else high = middle;
        }
        var at = float.IsNaN(position) ? count - 1 : low - 1;
        if (at < 0) return (At(0), At(0), 0);
        if (at == count - 1) return (At(at), At(at), 0);
        var from = Value(at, 0);
        var to = Value(at + 1, 0);
        return (At(at), At(at + 1), Math.Clamp((position - from) / (to - from), 0f, 1f));
    }
}
