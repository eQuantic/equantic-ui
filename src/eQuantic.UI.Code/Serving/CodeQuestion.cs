namespace eQuantic.UI.Code;

/// <summary>
/// One question of a page's editor to its server, as it crosses: declared once, written by the page's half and read by the server's.
/// </summary>
/// <param name="Served">The name the app serves the object under.</param>
/// <param name="Path">Which of its files, or nothing.</param>
/// <param name="Editor">The editor that asks, by an id of its own.</param>
/// <param name="Ask">What it asks.</param>
internal sealed record CodeQuestion(string Served, string Path, Guid Editor, CodeAsk Ask)
{
    /// <summary>Whether the editor does not know yet what the object answers, and is told with this one.</summary>
    public bool Introduce { get; init; }

    /// <summary>The text it asks about, when it asks about one.</summary>
    public CodeTextAsked? Text { get; init; }

    /// <summary>Where in the text.</summary>
    public CodePosition Position { get; init; }

    /// <summary>What asked for a list.</summary>
    public CodeCompletionTrigger Trigger { get; init; }

    /// <summary>The character that asked for a list.</summary>
    public char? Character { get; init; }

    /// <summary>The name of the language the text is in, for a list.</summary>
    public string? Language { get; init; }

    /// <summary>What asked for a call's signatures.</summary>
    public CodeSignatureContext? Signature { get; init; }

    /// <summary>Which of a name's definitions.</summary>
    public CodeDefinitionKind Definition { get; init; }

    /// <summary>The number of the list asked for, or of the one an entry is of. The page gives it, as it gives a text's: each instance of
    /// a server would count its own, and answer an entry from another list of that number.</summary>
    public int List { get; init; }

    /// <summary>The entry's place in it.</summary>
    public int Entry { get; init; }
}
