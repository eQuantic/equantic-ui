namespace eQuantic.UI.Primitives;

/// <summary>
/// How much contrast the person looking at the screen asked their system for: the second axis a
/// <see cref="ColorToken"/> resolves on, beside <see cref="ThemeMode"/> (Foundations §01, "Contrast
/// levels"). The input is the operating system's own setting, read by the target the way the mode
/// is: Increase Contrast on iOS and macOS, the contrast level on Android, a high-contrast theme on
/// Windows, and <c>prefers-contrast: more</c> on the web. An app states nothing to get it.
/// <para>
/// A target selects the levels its platform reports, and a token states a pair at the levels its design
/// language defines. <see cref="Standard"/> is every target's default. <see cref="More"/> is Increase
/// Contrast on iOS and macOS, a contrast theme on Windows, <c>prefers-contrast: more</c> on the web and,
/// on Android 14 and later, a contrast setting from 2/3 of the way to its maximum.
/// <see cref="Medium"/> is Android's alone, from 1/3: no other platform reports a middle level, so a
/// browser paints Standard or More and a page writes nothing for Medium. The numbers are the order the
/// levels arrived in, never an order of contrast, so nothing compares one level with another by
/// order.
/// </para>
/// <para>
/// Flutter carries the same fact as <c>MediaQueryData.highContrast</c>, and its
/// <c>CupertinoDynamicColor</c> holds a high-contrast color beside each brightness, the way a
/// <see cref="ColorToken"/> holds <see cref="ColorToken.MoreLight"/> and
/// <see cref="ColorToken.MoreDark"/> beside <see cref="ColorToken.Light"/> and
/// <see cref="ColorToken.Dark"/>.
/// </para>
/// </summary>
public enum ContrastLevel : byte
{
    /// <summary>The palette as designed.</summary>
    Standard = 0,

    /// <summary>Every pair one APCA level up: borders and muted text step up, never below the WCAG 2
    /// targets.</summary>
    More = 1,

    /// <summary>The middle level Material's contrast scale names (its medium contrast, between the design
    /// as specified and its maximum): a pair a token states with <see cref="ColorToken.WithMedium"/>, and
    /// the More pair, then the Standard one, where it states none. Its number is the order it arrived in,
    /// after <see cref="More"/>, and never a rank.</summary>
    Medium = 2,
}
