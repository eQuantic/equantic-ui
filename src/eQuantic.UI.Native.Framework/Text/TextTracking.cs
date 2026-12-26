using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Framework;

/// <summary>
/// A type style's tracking in the unit a platform's text engine takes it in (#2584). CoreText and DirectWrite take
/// points at the drawn size (<see cref="TypeStyle.ScaledTracking"/>); Android's paint takes ems, that same length
/// over the drawn size. The person's text size changes the ratio of a style whose tracking stays in dp while it grows
/// (<see cref="TypeScaling.Linear"/>), and of no other.
/// </summary>
public static class TextTracking
{
    /// <summary>The tracking as a fraction of the size the style is drawn at under the person's text size, in ems: 1.5dp
    /// at 15dp is 0.1. A style with no size has no ems to speak of, and is drawn with none.</summary>
    public static float Ems(TypeStyle style, TypeScale scale) =>
        style.Size > 0 ? style.ScaledTracking(scale) / style.ScaledSize(scale) : 0;
}
