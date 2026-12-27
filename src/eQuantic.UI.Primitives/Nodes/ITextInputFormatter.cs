namespace eQuantic.UI.Primitives;

/// <summary>
/// A rule a text entry's edits pass through before they land (#1966): it may move the caret, refuse a character,
/// rewrite what was pasted, type over what follows, say which characters are its own, and keep its own history. Every
/// host hands it the edit it knows (<see cref="TextEdit"/>) and the commands its keys and gestures make
/// (<see cref="TextCommand"/>), and shows what it answers, so a rule is written once and every target follows it.
/// Flutter's <c>TextInputFormatter</c>, handed the edit rather than a second value. A mask
/// (<c>eQuantic.UI.Masking.MaskFormatter</c>) is one; an app may write its own.
/// </summary>
[NotAService]
public interface ITextInputFormatter
{
    /// <summary>The field's state after <paramref name="edit"/>, or <paramref name="current"/> itself when the edit is
    /// refused.</summary>
    TextEditingValue Format(TextEditingValue current, TextEdit edit);

    /// <summary>
    /// The field's state after <paramref name="command"/>, or null when the formatter does not handle the command at
    /// all: the host then does what it does without a formatter. A command the formatter handles and refuses (an undo
    /// with nothing to undo, a mode it holds) answers <paramref name="current"/>, never null, so the host's own
    /// behaviour never runs past the formatter.
    /// </summary>
    TextEditingValue? Command(TextEditingValue current, TextCommand command);

    /// <summary>Whether what the field takes is prose, which a target spell-checks, autocorrects and capitalizes.</summary>
    bool Prose { get; }

    /// <summary>Whether a typed character replaces the one after the caret, which a target draws as a block where it
    /// can.</summary>
    bool Overwriting { get; }

    /// <summary>Whether the character at <paramref name="index"/> of <paramref name="text"/> is the formatter's own
    /// rather than one that was entered: an obscured field draws it as it is.</summary>
    bool IsLiteral(string text, int index);
}
