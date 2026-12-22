using eQuantic.UI.Native.Engine;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// What a stop texture is (#1938, #2528), and so what <see cref="OpacityStopCache"/> and <see cref="ColorStopCache"/>
/// keep it by: the VALUE of the stops it draws (<see cref="MaskStops"/>, <see cref="ColorStops"/>), every offset's
/// bits and its opacity's or colour in order, with a hash computed once. The hash only finds the entry: two keys are
/// equal when every word is, so two lists whose stops differ in one float's last bit never share a texture, however
/// their hashes fall.
/// </summary>
internal readonly struct StopsKey : IEquatable<StopsKey>
{
    private readonly int[] _bits;
    private readonly int _hash;

    private StopsKey(int[] bits, int hash)
    {
        _bits = bits;
        _hash = hash;
    }

    /// <summary>The key of the stops a gradient draws, each offset beside its colour.</summary>
    public static StopsKey Of(ColorStops stops)
    {
        var bits = new int[stops.Count * 2];
        for (var i = 0; i < stops.Count; i++)
        {
            var stop = stops[i];
            var color = stop.Color;
            bits[2 * i] = BitConverter.SingleToInt32Bits(stop.Offset);
            bits[2 * i + 1] = color.R << 24 | color.G << 16 | color.B << 8 | color.A;
        }
        return new StopsKey(bits, Hash(bits));
    }

    /// <summary>The key of the stops a mask draws, offsets and opacities interleaved as they are in a stop list.</summary>
    public static StopsKey Of(MaskStops stops) => Of(stops, null);

    /// <summary>The key with a hash chosen by the caller, so a test can make two different stop lists collide.</summary>
    internal static StopsKey Of(MaskStops stops, int? hash)
    {
        var bits = new int[stops.Count * 2];
        for (var i = 0; i < stops.Count; i++)
        {
            var stop = stops[i];
            bits[2 * i] = BitConverter.SingleToInt32Bits(stop.Offset);
            bits[2 * i + 1] = BitConverter.SingleToInt32Bits(stop.Opacity);
        }
        return new StopsKey(bits, hash ?? Hash(bits));
    }

    private static int Hash(int[] bits)
    {
        var combined = new HashCode();
        foreach (var word in bits) combined.Add(word);
        return combined.ToHashCode();
    }

    public bool Equals(StopsKey other) => _hash == other._hash && _bits.AsSpan().SequenceEqual(other._bits);

    public override bool Equals(object? obj) => obj is StopsKey other && Equals(other);

    public override int GetHashCode() => _hash;
}
