namespace eQuantic.UI.Primitives;

/// <summary>
/// Control size tiers — Photon's heights are 24 · 32 · 40 · 48 · 56 dp (spec §09). Named <c>SizeVariant</c> (not the
/// design sketch's <c>Size</c>) for parity with the web SDK and because <c>Size</c> is the engine's
/// geometry struct.
/// <para>
/// A value NAMES a rung and is never compared as a number: the enum is append-only (<c>EnumValueAbiTests</c>), so
/// <see cref="XSmall"/>, the smallest tier, is the last value (#2570). Every lookup by size names each value and refuses
/// one outside the enum.
/// </para>
/// </summary>
public enum SizeVariant : byte
{
    Small = 0,
    Medium = 1,
    Large = 2,
    XLarge = 3,
    XSmall = 4,
}
