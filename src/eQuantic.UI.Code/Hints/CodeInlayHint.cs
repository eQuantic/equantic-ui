namespace eQuantic.UI.Code;

/// <summary>
/// Something said inside a line that is no text of it (#1124): <c>amount:</c> before an argument, <c>: int</c> after a
/// name. It stands at <paramref name="Position"/>, between the character before it and the one after, and is drawn on cells
/// of its own. A <paramref name="Label"/> is drawn on one line of at most <see cref="LongestLabel"/> characters.
/// </summary>
public sealed record CodeInlayHint(CodePosition Position, string Label, CodeInlayHintKind Kind = CodeInlayHintKind.Type)
{
    /// <summary>How many characters of a label are drawn, the ellipsis that says it was cut among them. VS Code's own
    /// limit.</summary>
    public const int LongestLabel = 43;

    /// <summary>The size a label is drawn in, as a part of the code's.</summary>
    public const float TextScale = 0.9f;

    /// <summary>Whether a cell is left empty before it, LSP's <c>paddingLeft</c>.</summary>
    public bool SpaceBefore { get; init; }

    /// <summary>Whether a cell is left empty after it, LSP's <c>paddingRight</c>.</summary>
    public bool SpaceAfter { get; init; }

    /// <summary>How many cells it takes in its line: its label's at the size it is drawn in, one of room inside its wash,
    /// and the ones it leaves empty beside it.</summary>
    public int Cells =>
        (int)MathF.Ceiling(CodeLineCells.WidthOf(Label, 1) * TextScale) + 1 + (SpaceBefore ? 1 : 0) + (SpaceAfter ? 1 : 0);

    /// <summary>
    /// Whether it is about the text after it, given the characters on either side, white space at an end of the line. A
    /// parameter's name always is. Anything else is about the text it stands against: the name or the bracket it follows,
    /// and the name it precedes when only white space or a bracket is before it, as C# writes a type.
    /// </summary>
    internal bool IsAboutWhatFollows(char before, char after) =>
        Kind == CodeInlayHintKind.Parameter || char.IsWhiteSpace(before)
        || (!CodeDocument.IsWordChar(before) && CodeDocument.IsWordChar(after));
}
