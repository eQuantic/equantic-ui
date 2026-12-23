namespace eQuantic.UI.Native.Shell.MacOS;

/// <summary>
/// What a macOS key press MEANS to the host, in the DOM's spelling: the vocabulary every shell speaks
/// so a chord like <c>F7</c> or <c>⌘K</c> is authored once (the Windows twin is <c>WindowsKeys</c>).
/// Pure functions over the event's own numbers, so the mapping is testable without a window.
/// </summary>
public static class MacKeys
{
    /// <summary>
    /// The modifiers an event's <c>modifierFlags</c> carry, as the engine reads them on a Mac: ⇧ Shift, ⌃
    /// Control, ⌥ Alt and ⌘ Command, apart. One reading for a key, a press, a move and <c>flagsChanged</c>: a
    /// press that read only ⇧ and ⌘ never handed a code surface the ⌥ that adds a caret (#1084).
    /// </summary>
    public static Primitives.KeyModifiers ModifiersOf(ulong flags)
    {
        var modifiers = Primitives.KeyModifiers.None;
        if ((flags & (1UL << 17)) != 0) modifiers |= Primitives.KeyModifiers.Shift;
        if ((flags & (1UL << 18)) != 0) modifiers |= Primitives.KeyModifiers.Control;
        if ((flags & (1UL << 19)) != 0) modifiers |= Primitives.KeyModifiers.Alt;
        if ((flags & (1UL << 20)) != 0) modifiers |= Primitives.KeyModifiers.Command;
        return modifiers;
    }

    /// <summary>
    /// The key's DOM name, taken from the KEY CODE rather than the character it produced. A layout
    /// decides what a key types; it does not decide which key is Return, and a French keyboard's
    /// arrows have to work as arrows. A function key types a character of its own in the private use
    /// area (F7 types U+F70A), which reached the host as the key's name, so no chord written
    /// <c>F7</c> could ever match it.
    /// </summary>
    public static string NameOf(ushort keyCode, string characters) => keyCode switch
    {
        48 => "Tab",
        36 or 76 => "Enter",
        51 => "Backspace",
        117 => "Delete",
        53 => "Escape",
        49 => " ",
        123 => "ArrowLeft",
        124 => "ArrowRight",
        125 => "ArrowDown",
        126 => "ArrowUp",
        115 => "Home",
        119 => "End",
        116 => "PageUp",
        121 => "PageDown",
        _ when FunctionKeyNumber(keyCode) is > 0 and var number => "F" + number,
        // Everything else IS what it typed: that is the DOM's rule too, and it is what a chord
        // like ⌘K is written against.
        _ => characters,
    };

    /// <summary>
    /// The character <see cref="NameOf"/> names a press by. With ⌃ held AppKit answers the control character the key
    /// makes (⌃G is U+0007), where a browser answers the letter, so no chord written ⌃G could match (#2629): it is
    /// the character the key types with ⇧ alone then, the event's <c>charactersIgnoringModifiers</c>.
    /// </summary>
    public static string CharacterOf(string characters, string ignoringModifiers) =>
        characters.Length > 0 && char.IsControl(characters[0]) && ignoringModifiers.Length > 0
            ? ignoringModifiers
            : characters;

    /// <summary>
    /// The key a press with ⌥ stands on, where ⌥ changed the character it types, or null where <paramref name="name"/>
    /// already says it: ⌥⌘C types "ç" on a US keyboard, and it is C (#2629). The layout answers both characters, so the A
    /// of an AZERTY keyboard is A. <paramref name="unmodified"/> is what the key types with no modifier at all, and
    /// <paramref name="commanded"/> what it types under ⌘, which is what the system names a menu's chord by: a layout with
    /// no Latin letters answers them there, and one that moves its letters under ⌘ says where. The digit row is named by
    /// its digits, which an AZERTY keyboard types with ⇧ alone, as a browser names it.
    /// </summary>
    public static string? UnmodifiedOf(ushort keyCode, Primitives.KeyModifiers modifiers, string name, string unmodified,
        string commanded)
    {
        if ((modifiers & Primitives.KeyModifiers.Alt) == 0 || NameOf(keyCode, "").Length > 0) return null;
        var latin = unmodified.Length > 0 && char.IsAscii(unmodified[0]);
        var key = DigitOf(keyCode)
            ?? (commanded.Length > 0 && (!latin || (modifiers & Primitives.KeyModifiers.Command) != 0) ? commanded : unmodified);
        return key.Length == 0 || char.IsControl(key[0]) || string.Equals(name, key, StringComparison.OrdinalIgnoreCase)
            ? null
            : key;
    }

    /// <summary>The digit of a key of the digit row, from its key code (<c>kVK_ANSI_1</c>… <c>kVK_ANSI_0</c>, which the
    /// keyboard does not lay out in order), or null for any other key.</summary>
    private static string? DigitOf(ushort keyCode) => keyCode switch
    {
        18 => "1",
        19 => "2",
        20 => "3",
        21 => "4",
        23 => "5",
        22 => "6",
        26 => "7",
        28 => "8",
        25 => "9",
        29 => "0",
        _ => null,
    };

    /// <summary>
    /// Whether the key is one of F1 to F20. Such a key composes nothing, so it never goes through the
    /// input method: it is a command, and the input context would take it and answer for it.
    /// </summary>
    public static bool IsFunctionKey(ushort keyCode) => FunctionKeyNumber(keyCode) > 0;

    /// <summary>The number of a function key, 1 to 20, from its key code (<c>kVK_F1</c>…
    /// <c>kVK_F20</c>, which the keyboard does not lay out in order); 0 for any other key.</summary>
    private static int FunctionKeyNumber(ushort keyCode) => keyCode switch
    {
        122 => 1,
        120 => 2,
        99 => 3,
        118 => 4,
        96 => 5,
        97 => 6,
        98 => 7,
        100 => 8,
        101 => 9,
        109 => 10,
        103 => 11,
        111 => 12,
        105 => 13,
        107 => 14,
        113 => 15,
        106 => 16,
        64 => 17,
        79 => 18,
        80 => 19,
        90 => 20,
        _ => 0,
    };
}
