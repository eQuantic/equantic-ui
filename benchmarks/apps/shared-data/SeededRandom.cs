namespace BenchBoard.Data;

/// <summary>
/// A small deterministic generator (SplitMix64). It is written here and not taken from the framework
/// because the framework only promises a seed's sequence within one version, and a benchmark's data
/// must be the same bytes on every machine and every .NET release.
/// </summary>
public sealed class SeededRandom(ulong seed)
{
    private ulong _state = seed;

    /// <summary>The next value in [0, <paramref name="bound"/>).</summary>
    public int Next(int bound)
    {
        _state += 0x9E3779B97F4A7C15UL;
        var z = _state;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        z ^= z >> 31;
        return (int)(z % (ulong)bound);
    }
}
