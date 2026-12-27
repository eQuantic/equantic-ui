namespace eQuantic.UI.Code;

/// <summary>
/// The places of a name as the text alone knows them (#1121): the same word, whole and in the same case, VS Code's
/// textual highlights. The editor asks it after every provider of its own, so an editor with no language service
/// still shows where a word stands. It looks with the find's own search, so the two agree on what a word is.
/// </summary>
public sealed class CodeWordOccurrenceProvider : ICodeOccurrenceProvider
{
    /// <inheritdoc />
    public Task<IReadOnlyList<CodeOccurrence>?> OccurrencesAsync(CodeDocument document, CodePosition position,
        CancellationToken cancellation) => Task.FromResult<IReadOnlyList<CodeOccurrence>?>(Of(document, position));

    /// <summary>Every place of the word at <paramref name="position"/>, in document order. None when no word is
    /// there.</summary>
    public static IReadOnlyList<CodeOccurrence> Of(CodeDocument document, CodePosition position)
    {
        var found = new List<CodeOccurrence>();
        if (document.NameAt(position) is not { } name) return found;
        var search = new CodeSearch(document.TextIn(name), MatchCase: true, WholeWord: true);
        foreach (var range in new CodeSearchPattern(search).In(document)) found.Add(new CodeOccurrence(range));
        return found;
    }
}
