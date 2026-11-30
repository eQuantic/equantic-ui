using eQuantic.UI.Native.Engine;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// What a stop texture is (#1938), and so what <see cref="OpacityStopCache"/> keeps it by: the VALUE of the stops it
/// draws (<see cref="MaskStops"/>), every offset's and opacity's bits in order, with a hash computed once. The hash
/// only finds the entry: two keys are equal when every float's bits are, so two masks whose stops differ in one
/// float's last bit never share a texture, however their hashes fall.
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

    /// <summary>The key of the stops a mask draws, offsets and opacities interleaved as they are in a stop list.</summary>
    public static StopsKey Of(MaskStops stops) => Of(stops, null);

    /// <summary>The key with a hash chosen by the caller, so a test can make two different stop lists collide.</summary>
    internal static StopsKey Of(MaskStops stops, int? hash)
    {
        var bits = new int[stops.Count * 2];
        var combined = new HashCode();
        for (var i = 0; i < stops.Count; i++)
        {
            var stop = stops[i];
            bits[2 * i] = BitConverter.SingleToInt32Bits(stop.Offset);
            bits[2 * i + 1] = BitConverter.SingleToInt32Bits(stop.Opacity);
            combined.Add(bits[2 * i]);
            combined.Add(bits[2 * i + 1]);
        }
        return new StopsKey(bits, hash ?? combined.ToHashCode());
    }

    public bool Equals(StopsKey other) => _hash == other._hash && _bits.AsSpan().SequenceEqual(other._bits);

    public override bool Equals(object? obj) => obj is StopsKey other && Equals(other);

    public override int GetHashCode() => _hash;
}
