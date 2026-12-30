namespace eQuantic.UI.Code;

/// <summary>How entries are matched and ordered: by the session that shows them, and by a server that sends the best of them, which must
/// be the ones the session would show first.</summary>
internal static class CodeCompletionRank
{
    /// <summary>What an entry is sorted by among equal matches, case aside: its sort text, or its label.</summary>
    internal static string KeyOf(CodeCompletionItem item) => (item.SortText ?? item.Label).ToLowerInvariant();

    /// <summary>What is typed over an entry on <paramref name="line"/>: the word from <paramref name="start"/> to
    /// <paramref name="caret"/>, or from where <paramref name="replacing"/>, the entry's own range, starts on that line.</summary>
    internal static string TypedOver(string line, CodePosition start, CodePosition caret, CodeRange? replacing)
    {
        var from = replacing is { } own && own.Start.Line == caret.Line && own.Start.Column <= caret.Column ? own.Start.Column : start.Column;
        return caret.Line == start.Line && from <= caret.Column ? line.Substring(from, caret.Column - from) : "";
    }

    /// <summary>The better match first, then the sort key, then the label. Zero for two only their providers' order tells
    /// apart.</summary>
    internal static int Compare(int score, string key, string label, int otherScore, string otherKey, string otherLabel)
    {
        if (score != otherScore) return otherScore - score;
        var byKey = string.CompareOrdinal(key, otherKey);
        return byKey != 0 ? byKey : string.CompareOrdinal(label, otherLabel);
    }
}
