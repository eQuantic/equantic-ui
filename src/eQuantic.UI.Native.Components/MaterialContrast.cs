using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// Material's contrast, the number from -1 to 1 the system holds the person's contrast setting as (Android 14's
/// <c>UiModeManager.getContrast()</c>): -1 the minimum, 0 the design as specified, 1 the maximum. A shell reads it, and
/// <see cref="Level"/> is the <see cref="ContrastLevel"/> the host is built at.
/// <para>
/// The mapping transcribes Material Components for Android, <c>ColorContrast</c>, which applies a theme's high contrast
/// overlay from 2/3 and its medium one from 1/3: <see cref="ContrastLevel.More"/> from 2/3,
/// <see cref="ContrastLevel.Medium"/> from 1/3, and <see cref="ContrastLevel.Standard"/> below, a negative number
/// included, since nothing selects a reduced level. Android's own settings code takes the nearest of the three values
/// its interface writes instead (boundaries at 0.25 and 0.75), so the two differ between those values (0.3 is medium for
/// Android and standard here, 0.7 high for Android and medium here) and agree at 0, 0.5 and 1, the only numbers the
/// system's own interface writes. This is the library's rule for exactly this choice, among the palettes an app states.
/// </para>
/// <para>
/// A number that is not one (NaN) is <see cref="ContrastLevel.Standard"/>. A shell on a version before Android 14, where
/// the system has no such setting, states <see cref="ContrastLevel.Standard"/> itself and reads nothing.
/// </para>
/// </summary>
/// <param name="Value">The system's contrast, from -1 to 1.</param>
public readonly record struct MaterialContrast(float Value)
{
    /// <summary>The contrast from which <see cref="ContrastLevel.Medium"/> is selected: a third of the way up.</summary>
    public const float MediumFrom = 1f / 3f;

    /// <summary>The contrast from which <see cref="ContrastLevel.More"/> is selected: two thirds of the way up.</summary>
    public const float MoreFrom = 2f / 3f;

    /// <summary>The level this contrast selects.</summary>
    public ContrastLevel Level => Value >= MoreFrom ? ContrastLevel.More
        : Value >= MediumFrom ? ContrastLevel.Medium
        : ContrastLevel.Standard;
}
