using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>Lays what is known of a line's names or brackets over the colours it has.</summary>
internal static class CodeTokenLayer
{
    /// <summary>Adds a token, and joins it to the last one when they are one run of one kind: fewer spans are fewer nodes on
    /// screen.</summary>
    internal static void Add(List<CodeToken> into, int start, int length, CodeTokenKind kind)
    {
        if (length <= 0) return;
        if (into.Count > 0 && into[^1].Kind == kind && into[^1].End == start)
        {
            into[^1] = into[^1] with { Length = into[^1].Length + length };
            return;
        }
        into.Add(new CodeToken(start, length, kind));
    }

    /// <summary>
    /// <paramref name="colours"/>, and over them <paramref name="known"/>, whose tokens are in order and none over
    /// another. A plain one takes the colour under it away and leaves none.
    /// </summary>
    internal static IReadOnlyList<CodeToken> Over(IReadOnlyList<CodeToken> colours, IReadOnlyList<CodeToken> known)
    {
        if (known.Count == 0) return colours;
        var laid = new List<CodeToken>();
        var at = 0;
        var next = 0;
        foreach (var token in known)
        {
            next = Between(colours, next, at, token.Start, laid);
            if (token.Kind != CodeTokenKind.Plain) laid.Add(token);
            at = token.End;
        }
        Between(colours, next, at, int.MaxValue, laid);
        return laid;
    }

    /// <summary>Adds what <paramref name="colours"/> says from column <paramref name="from"/> to <paramref name="to"/>, its
    /// tokens cut there, and answers the first token that may go on past it. Tokens before <paramref name="next"/> end
    /// before <paramref name="from"/>.</summary>
    private static int Between(IReadOnlyList<CodeToken> colours, int next, int from, int to, List<CodeToken> laid)
    {
        while (next < colours.Count && colours[next].End <= from) next++;
        for (var i = next; i < colours.Count && colours[i].Start < to; i++)
        {
            var start = Math.Max(colours[i].Start, from);
            var end = Math.Min(colours[i].End, to);
            if (end > start) laid.Add(new CodeToken(start, end - start, colours[i].Kind));
        }
        return next;
    }
}
