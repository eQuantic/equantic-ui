namespace eQuantic.UI.Code;

/// <summary>The answer to a <see cref="CodeQuestion"/>, as it crosses: what became of the question, and the member of what was
/// asked.</summary>
/// <param name="Kind">What became of it.</param>
internal sealed record CodeReply(CodeReplyKind Kind = CodeReplyKind.Answered)
{
    /// <summary>For a text that was lost, the number of the newest one the server has.</summary>
    public int Holds { get; init; }

    /// <summary>What the object answers, when the question asked to be told.</summary>
    public CodeServes? Serves { get; init; }

    /// <summary>The list asked for.</summary>
    public CodeListing? List { get; init; }

    /// <summary>The entry, with what the list left out.</summary>
    public CodeCompletionItem? Entry { get; init; }

    /// <summary>What a name is.</summary>
    public CodeHover? Hover { get; init; }

    /// <summary>A call's signatures.</summary>
    public CodeSignatureHelp? Signature { get; init; }

    /// <summary>A name's definitions, or its references.</summary>
    public IReadOnlyList<CodeLocation>? Places { get; init; }

    /// <summary>What the text declares.</summary>
    public IReadOnlyList<CodeSymbol>? Symbols { get; init; }

    /// <summary>What of the text folds.</summary>
    public IReadOnlyList<CodeFold>? Folds { get; init; }

    /// <summary>The answer a server gives with a status alone, or null when the status is a failure of its own. An app that serves no
    /// code has no such endpoint, and says 405 to a question, since its pages take a GET at every address.</summary>
    internal static CodeReply? OfStatus(int status) => status switch
    {
        401 or 403 or 404 or 405 => new CodeReply(CodeReplyKind.Refused),
        413 => new CodeReply(CodeReplyKind.TooLong),
        429 or 503 => new CodeReply(CodeReplyKind.Busy),
        _ => null,
    };
}
