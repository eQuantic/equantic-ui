using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Framework;

/// <summary>
/// A type style's tracking in the unit a platform's text engine takes it in (#2584). CoreText and DirectWrite take
/// points at the drawn size (<see cref="TypeStyle.ScaledTracking"/>); Android's paint takes ems, the ratio the web writes
/// as letter-spacing, which no scale changes.
/// </summary>
public static class TextTracking
{
    /// <summary>The style's tracking as a fraction of its size, in ems: 1.5dp at a 15dp size is 0.1. A style with no size
    /// has no ems to speak of, and is drawn with none.</summary>
    public static float Ems(TypeStyle style) => style.Size > 0 ? style.Tracking / style.Size : 0;
}
