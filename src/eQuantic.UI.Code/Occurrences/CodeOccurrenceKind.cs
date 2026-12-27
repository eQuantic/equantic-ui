namespace eQuantic.UI.Code;

/// <summary>What the code does with a name where it stands, LSP's <c>DocumentHighlightKind</c>. Append-only, as every
/// enum an app compiles against is.</summary>
public enum CodeOccurrenceKind
{
    /// <summary>The name is there, and nothing says what is done with it: the same word in the text.</summary>
    Text,
    /// <summary>The name is read: a variable's value, a call.</summary>
    Read,
    /// <summary>The name is written: its declaration, an assignment.</summary>
    Write,
}
