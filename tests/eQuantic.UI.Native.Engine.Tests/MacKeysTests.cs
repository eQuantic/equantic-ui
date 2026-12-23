using System.Runtime.Versioning;
using eQuantic.UI.Native.Shell.MacOS;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The macOS shell's key names, the DOM's own, so a chord is authored once for every host. A
/// function key types a character in the private use area (F7 types U+F70A), and before the key
/// code named it, that character WAS its name: no chord written <c>F7</c> could match it, and the
/// code diff's F7 did nothing on the Mac. Pure, but the shell's assembly is the Mac's alone, so it
/// runs where the shell does, as the Windows shell's key names do on Windows.
/// </summary>
[SupportedOSPlatform("macos")]
public class MacKeysTests
{
    [MacTheory]
    [InlineData((ushort)36, "\r", "Enter")]
    [InlineData((ushort)48, "\t", "Tab")]
    [InlineData((ushort)53, "\u001B", "Escape")]
    [InlineData((ushort)123, "\uF702", "ArrowLeft")]
    [InlineData((ushort)116, "\uF72C", "PageUp")]
    [InlineData((ushort)121, "\uF72D", "PageDown")]
    [InlineData((ushort)122, "\uF704", "F1")]
    [InlineData((ushort)98, "\uF70A", "F7")]
    [InlineData((ushort)111, "\uF70F", "F12")]
    [InlineData((ushort)90, "\uF717", "F20")]
    [InlineData((ushort)40, "k", "k")]
    [InlineData((ushort)12, "a", "a")]
    public void KeysSpeakTheDomsNames(ushort keyCode, string characters, string expected) =>
        MacKeys.NameOf(keyCode, characters).Should().Be(expected);

    [MacFact]
    public void EveryFunctionKey_IsNamedInOrder_AndIsAFunctionKey()
    {
        ushort[] codes = [122, 120, 99, 118, 96, 97, 98, 100, 101, 109, 103, 111, 105, 107, 113, 106, 64, 79, 80, 90];

        codes.Select(code => MacKeys.NameOf(code, "")).Should().Equal(Enumerable.Range(1, 20).Select(n => "F" + n));
        codes.Should().OnlyContain(code => MacKeys.IsFunctionKey(code));
        MacKeys.IsFunctionKey(40).Should().BeFalse("k types, and goes through the input method");
    }

    /// <summary>
    /// All four modifiers of an event's <c>modifierFlags</c>, apart, for a key, a press, a move and
    /// <c>flagsChanged</c> alike (#1084): the press read only ⇧ and ⌘, so ⌥ and a press never added a caret in a
    /// macOS window, and ⌃ and ⌘ could not be told apart on a pointer.
    /// </summary>
    [MacTheory]
    [InlineData(1UL << 17, eQuantic.UI.Primitives.KeyModifiers.Shift)]
    [InlineData(1UL << 18, eQuantic.UI.Primitives.KeyModifiers.Control)]
    [InlineData(1UL << 19, eQuantic.UI.Primitives.KeyModifiers.Alt)]
    [InlineData(1UL << 20, eQuantic.UI.Primitives.KeyModifiers.Command)]
    [InlineData((1UL << 19) | (1UL << 20) | (1UL << 8), eQuantic.UI.Primitives.KeyModifiers.Alt | eQuantic.UI.Primitives.KeyModifiers.Command)]
    [InlineData(0UL, eQuantic.UI.Primitives.KeyModifiers.None)]
    public void TheModifierFlags_AreReadApart(ulong flags, eQuantic.UI.Primitives.KeyModifiers expected) =>
        MacKeys.ModifiersOf(flags).Should().Be(expected);

    /// <summary>What names a press whose key has no name of its own, as AppKit reports it on several layouts (#2629): the
    /// character it types, the letter where ⌃ made that a control character, and beside it the key ⌥ changed the
    /// character of. The characters are the layouts' own, read with UCKeyTranslate.</summary>
    [MacTheory]
    [InlineData((ushort)8, KeyModifiers.Alt | KeyModifiers.Command, "ç", "c", "c", "c", "ç", "c")]
    [InlineData((ushort)33, KeyModifiers.Alt | KeyModifiers.Command, "“", "[", "[", "[", "“", "[")]
    [InlineData((ushort)33, KeyModifiers.Alt | KeyModifiers.Shift | KeyModifiers.Command, "”", "{", "[", "[", "”", "[")]
    [InlineData((ushort)23, KeyModifiers.Alt | KeyModifiers.Command, "[", "5", "5", "5", "[", "5")] // German
    [InlineData((ushort)33, KeyModifiers.Alt | KeyModifiers.Command, "•", "ü", "ü", "ü", "•", "ü")]
    [InlineData((ushort)19, KeyModifiers.Alt | KeyModifiers.Command, "ë", "é", "é", "é", "ë", "2")] // French
    [InlineData((ushort)0, KeyModifiers.Alt | KeyModifiers.Command, "‡", "q", "q", "q", "‡", "q")]
    [InlineData((ushort)8, KeyModifiers.Alt | KeyModifiers.Command, "c", "с", "с", "c", "c", null)] // Russian
    [InlineData((ushort)8, KeyModifiers.Alt | KeyModifiers.Control, "\u0003", "с", "с", "c", "с", "c")]
    [InlineData((ushort)8, KeyModifiers.Alt, "≠", "с", "с", "c", "≠", "c")]
    [InlineData((ushort)8, KeyModifiers.Alt | KeyModifiers.Command, "c", "j", "j", "c", "c", null)] // Dvorak, QWERTY under ⌘
    [InlineData((ushort)8, KeyModifiers.Alt, "∆", "j", "j", "c", "∆", "j")]
    [InlineData((ushort)5, KeyModifiers.Control, "\u0007", "g", "g", "g", "g", null)]
    [InlineData((ushort)27, KeyModifiers.Control | KeyModifiers.Shift, "\u001F", "_", "-", "-", "_", null)]
    [InlineData((ushort)8, KeyModifiers.Alt | KeyModifiers.Control, "\u0003", "c", "c", "c", "c", null)]
    [InlineData((ushort)40, KeyModifiers.Command, "k", "k", "k", "k", "k", null)]
    [InlineData((ushort)28, KeyModifiers.Shift, "*", "*", "8", "8", "*", null)]
    [InlineData((ushort)123, KeyModifiers.Alt, "\uF702", "\uF702", "\u001C", "\u001C", "ArrowLeft", null)]
    [InlineData((ushort)98, KeyModifiers.Alt, "\uF70A", "\uF70A", "\u0010", "\u0010", "F7", null)]
    public void APressIsNamedByWhatItTypes_AndByTheKeyOptionChanged(ushort keyCode, KeyModifiers modifiers,
        string characters, string ignoringModifiers, string unmodified, string commanded, string name, string? key)
    {
        var named = MacKeys.NameOf(keyCode, MacKeys.CharacterOf(characters, ignoringModifiers));

        named.Should().Be(name);
        MacKeys.UnmodifiedOf(keyCode, modifiers, named, unmodified, commanded).Should().Be(key);
    }
}
