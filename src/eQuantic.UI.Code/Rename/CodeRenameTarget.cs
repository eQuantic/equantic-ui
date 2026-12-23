namespace eQuantic.UI.Code;

/// <summary>What a rename of the name at the caret is about (#1121), LSP's answer to <c>textDocument/prepareRename</c>:
/// where the name stands and what the person edits, or why it cannot be renamed.</summary>
/// <param name="Range">Where the name stands. The field opens there, and a caret that leaves it ends the rename.</param>
public sealed record CodeRenameTarget(CodeRange Range)
{
    /// <summary>The name the field opens with, or null for the text at <see cref="Range"/>: a language that writes a
    /// name otherwise than it is (<c>@class</c>) says the name.</summary>
    public string? Name { get; init; }

    /// <summary>Why it cannot be renamed, in the person's language, or null when it can.</summary>
    public string? Refusal { get; init; }

    /// <summary>The answer that what stands there cannot be renamed, and why.</summary>
    public static CodeRenameTarget Refused(string reason) => new(new CodeRange(CodePosition.Start)) { Refusal = reason };
}
