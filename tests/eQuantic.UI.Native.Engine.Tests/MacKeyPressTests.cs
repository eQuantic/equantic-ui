using System.Globalization;
using System.Runtime.Versioning;
using eQuantic.UI.Primitives;
using eQuantic.UI.Tests;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A key press as AppKit reports it, delivered to the shell's own view, and the chord it answers (#2629). The first
/// test lets the MACHINE's layout type: it asks Quartz for the press of a key with its modifiers, so what the shell
/// reads is what a keyboard would have sent. A layout this machine does not have is stated, with the characters
/// UCKeyTranslate answers for it. Each press is delivered on the main thread of a process of its own,
/// <see cref="MacKeyPressHost"/>, which says why.
/// </summary>
[SupportedOSPlatform("macos")]
public class MacKeyPressTests
{
    private const KeyModifiers OptionCommand = KeyModifiers.Alt | KeyModifiers.Command;

    /// <summary>The keys of the chords that ran, what the key types with no modifier, and all the program said.</summary>
    private static (string[] Heard, string Key, string Said) Press(ushort keyCode, KeyModifiers modifiers,
        string typed, string ignoring, params string[] chords)
    {
        var (exitCode, output, error) = ChildProcess.Run("dotnet",
            [typeof(MacKeyPressHost).Assembly.Location, MacKeyPressHost.Flag, keyCode.ToString(CultureInfo.InvariantCulture),
                modifiers.ToString(), typed, ignoring, .. chords],
            TimeSpan.FromSeconds(60));

        var said = $"exit code {exitCode}; stdout: {output}; stderr: {error}";
        exitCode.Should().Be(0, said);
        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        lines.Should().Contain("delivered", said);
        string[] After(string label) => [.. lines.Where(line => line.StartsWith(label)).Select(line => line[label.Length..])];
        return (After("heard: "), After("key: ").Single(), said);
    }

    [MacTheory]
    [InlineData((ushort)8, "c", OptionCommand)]
    [InlineData((ushort)15, "r", OptionCommand)]
    [InlineData((ushort)3, "f", OptionCommand)]
    [InlineData((ushort)8, "c", OptionCommand | KeyModifiers.Shift)]
    [InlineData((ushort)5, "g", KeyModifiers.Control)]
    [InlineData((ushort)38, "j", KeyModifiers.Control)]
    [InlineData((ushort)40, "k", KeyModifiers.Command)]
    public void AKeyPressedOnThisMachinesLayout_AnswersItsLettersChord(ushort keyCode, string letter, KeyModifiers modifiers)
    {
        var (heard, key, said) = Press(keyCode, modifiers, "", "", letter);

        key.Should().Be(letter, "the letters pressed here stand on the same keys of the QWERTY and QWERTZ layouts");
        heard.Should().Equal([letter], said);
    }

    /// <summary>A German Mac types the brackets with ⌥ on its 5 and its 6: the character typed keeps its chord, and the
    /// key it stands on answers where nothing is bound to that character.</summary>
    [MacFact]
    public void AKeyTheLayoutTypesWithOption_KeepsItsChord()
    {
        var both = Press(23, OptionCommand, "[", "5", "[", "5");
        both.Heard.Should().Equal(["["], both.Said);

        var digit = Press(23, OptionCommand, "[", "5", "5");
        digit.Heard.Should().Equal(["5"], digit.Said);
    }
}
