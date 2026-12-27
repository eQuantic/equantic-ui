using System.Globalization;
using System.Runtime.Versioning;
using eQuantic.UI.Primitives;
using eQuantic.UI.Tests;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A key pressed in a code editor on a Mac, as AppKit reports it to the shell's own view (#1122). While the code holds the
/// caret the platform's text input takes a press with no ⌘ or ⌃ first, and with ⌥ a key types a character of its own there:
/// ⇧⌥F would write "Ï" and format nothing, and ⌥↓ would move no line. Each press is delivered in a process of its own, <see cref="MacCodeKeyPressHost"/>.
/// </summary>
[SupportedOSPlatform("macos")]
public class MacCodeKeyPressTests
{
    private const string Text = "total=1;|next;";

    /// <summary>The code after the press, whether the code took the key before the text input, and all the program
    /// said.</summary>
    private static (string Text, bool Taken, string Said) Press(ushort keyCode, KeyModifiers modifiers)
    {
        var (exitCode, output, error) = ChildProcess.Run("dotnet",
            [typeof(MacCodeKeyPressHost).Assembly.Location, MacCodeKeyPressHost.Flag,
                keyCode.ToString(CultureInfo.InvariantCulture), modifiers.ToString()],
            TimeSpan.FromSeconds(60));

        var said = $"exit code {exitCode}; stdout: {output}; stderr: {error}";
        exitCode.Should().Be(0, said);
        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        lines.Should().Contain("focus: True", said);
        lines.Should().Contain(line => line.StartsWith("taken: "), said);
        return (lines.Single(line => line.StartsWith("text: "))["text: ".Length..], lines.Contains("taken: True"), said);
    }

    [MacTheory]
    [InlineData((ushort)3, KeyModifiers.Shift | KeyModifiers.Alt, "total = 1;|next;")]
    [InlineData((ushort)125, KeyModifiers.Alt, "next;|total=1;")]
    [InlineData((ushort)125, KeyModifiers.Shift | KeyModifiers.Alt, "total=1;|total=1;|next;")]
    [InlineData((ushort)124, KeyModifiers.Alt, Text)]
    public void AKeyTheKeymapNames_IsTheCodes(ushort keyCode, KeyModifiers modifiers, string expected)
    {
        var (text, taken, said) = Press(keyCode, modifiers);
        text.Should().Be(expected, said);
        taken.Should().BeTrue(said);
    }

    [MacTheory]
    [InlineData((ushort)0, KeyModifiers.Alt)]
    [InlineData((ushort)3, KeyModifiers.None)]
    public void AKeyItDoesNotName_IsLeftToTheTextInput(ushort keyCode, KeyModifiers modifiers)
    {
        var (text, taken, said) = Press(keyCode, modifiers);
        text.Should().Be(Text, said);
        taken.Should().BeFalse(said);
    }
}
