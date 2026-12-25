using eQuantic.UI.Native.Shell.Apple;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>The key a chord with ⌥ names on an iPhone's hardware keyboard, from the key's place and what it types (#2629), as
/// <see cref="MacKeysTests"/> reads the Mac's.</summary>
public class AppleKeysTests
{
    [Theory]
    [InlineData(0x06, "c", "c")]
    [InlineData(0x04, "q", "q")] // French: the place of a US A
    [InlineData(0x1F, "é", "2")] // French
    [InlineData(0x1E, "1", "1")]
    [InlineData(0x26, "9", "9")]
    [InlineData(0x27, "à", "0")]
    [InlineData(0x22, "%", "5")] // UIKit's character keeps ⇧
    [InlineData(0x2F, "[", "[")]
    [InlineData(0x2F, "ü", "ü")] // German
    [InlineData(0x1A, "é", "é")] // French BÉPO: a Latin letter at the place of a US W is itself
    [InlineData(0x1A, "ł", "ł")] // a letter of the Latin script past the first blocks is itself too
    [InlineData(0x08, "ɛ", "ɛ")]
    [InlineData(0x14, "ẹ", "ẹ")]
    [InlineData(0x14, "/", "/")] // Hebrew: the punctuation it types at the place of a US Q
    [InlineData(0x06, "с", "c")] // Russian
    [InlineData(0x1D, "я", "z")]
    [InlineData(0x04, "α", "a")] // Greek
    [InlineData(0x2F, "х", "х")] // Russian: a letter where a US keyboard has none
    [InlineData(0x06, "", "")]
    public void AChordNamesTheKey_ByItsPlaceWhereItsCharacterDoesNot(long usage, string character, string key) =>
        AppleKeys.KeyOf(usage, character).Should().Be(key);
}
