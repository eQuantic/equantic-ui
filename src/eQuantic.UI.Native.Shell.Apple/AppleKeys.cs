using System.Globalization;

namespace eQuantic.UI.Native.Shell.Apple;

/// <summary>
/// Which key a press stands on, from its USB HID usage, which is the key's place, and what UIKit says the key types with
/// no modifier but ⇧. The iPhone's shell reads both from a <c>UIKey</c>, which nothing outside a phone can make, so what they
/// mean is written here, where a test reads it.
/// </summary>
internal static class AppleKeys
{
    private const long A = 0x04, Z = 0x1D, One = 0x1E, Zero = 0x27;

    /// <summary>
    /// The key a chord names: a key of the digit row is its digit, whatever the layout types on it, a key that types a
    /// letter of another script is the letter a US keyboard has there, as a Russian layout's own ⌘ answers it, and any other is
    /// <paramref name="character"/>. UIKit does not tell what a key types under ⌘, where AppKit does.
    /// </summary>
    public static string KeyOf(long usage, string character) =>
        usage is >= One and <= Zero ? ((usage - One + 1) % 10).ToString(CultureInfo.InvariantCulture)
        : usage is >= A and <= Z && character.Length > 0 && !IsLatin(character[0]) ? ((char)('a' + (usage - A))).ToString()
        : character;

    /// <summary>Whether a character is in one of the blocks the Latin script's letters are typed from: up to the IPA's, where
    /// ɛ and ɔ are, and the one of ẹ and ṣ.</summary>
    private static bool IsLatin(char character) => character is <= '\u02AF' or >= '\u1E00' and <= '\u1EFF';
}
