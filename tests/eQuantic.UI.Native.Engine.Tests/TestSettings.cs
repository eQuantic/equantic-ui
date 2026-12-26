using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The person's settings this project draws at, named (#499): light and dark, as designed, with motion
/// as written and the type at its own size. A test that passed a mode passes one of these, and states a
/// setting of its own with <c>with</c>. They live here, never in the vocabulary or a shipped package,
/// where a default record would be the way around the members every shell must state.
/// </summary>
internal static class TestSettings
{
    public static readonly SystemSettings Light = new()
    {
        Mode = ThemeMode.Light, Contrast = ContrastLevel.Standard, ReducedMotion = false, TypeScale = TypeScale.None,
    };

    public static readonly SystemSettings Dark = Light with { Mode = ThemeMode.Dark };

    /// <summary>The named record of <paramref name="mode"/>, for a test that draws in either.</summary>
    public static SystemSettings In(ThemeMode mode) => Light with { Mode = mode };
}
