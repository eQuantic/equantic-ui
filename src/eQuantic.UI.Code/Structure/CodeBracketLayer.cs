using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// The colours of a document's brackets by how deep each pair is (#1125), kept beside the grammar's: per line, what its
/// brackets are and which ones are still open where it ends. An edit drops the lines from the one it touched on, and they
/// are read again as they are asked for.
/// </summary>
internal sealed class CodeBracketLayer
{
    private readonly List<List<CodeToken>> _brackets = [];

    // The innermost bracket open at the end of each line, or null where none is.
    private readonly List<CodeOpenBracket?> _open = [];

    /// <summary>Drops what is known of <paramref name="line"/> and of every one after it.</summary>
    internal void TrimTo(int line)
    {
        if (line >= _brackets.Count) return;
        _brackets.RemoveRange(line, _brackets.Count - line);
        _open.RemoveRange(line, _open.Count - line);
    }

    /// <summary>The brackets of <paramref name="line"/>, each in the colour of its depth, by the lines above it.</summary>
    internal IReadOnlyList<CodeToken> Of(CodeHighlighter highlighter, CodeDocument document, int line)
    {
        if (line < 0 || line >= document.LineCount) return [];
        var pairs = highlighter.Language.Rules.ColoredBrackets ?? highlighter.Language.Rules.Brackets;
        if (pairs.Count == 0) return [];
        // A language that is none of the family says nothing of its strings, and what its attributes hold is read as C#'s.
        var literals = highlighter.Language as CurlyBraceLanguage ?? (CurlyBraceLanguage)CodeLanguages.CSharp;
        while (_brackets.Count <= line)
        {
            var index = _brackets.Count;
            var found = new List<CodeToken>();
            _open.Add(Read(document.Line(index), highlighter.GrammarFor(document, index), literals, pairs,
                index == 0 ? null : _open[index - 1], found));
            _brackets.Add(found);
        }
        return _brackets[line];
    }

    /// <summary>Reads the brackets of <paramref name="text"/> into <paramref name="found"/>, <paramref name="open"/> being
    /// the innermost open before it, and answers the innermost open after it. What the grammar calls a string, a comment or plain
    /// has none: a name holds no bracket, and a page's own text is plain where code stands in it (PHP).</summary>
    private static CodeOpenBracket? Read(string text, IReadOnlyList<CodeToken> grammar, CurlyBraceLanguage literals,
        IReadOnlyList<(char Open, char Close)> pairs, CodeOpenBracket? open, List<CodeToken> found)
    {
        var next = 0;
        for (var column = 0; column < text.Length; column++)
        {
            while (next < grammar.Count && grammar[next].End <= column) next++;
            if (next < grammar.Count && grammar[next].Start <= column)
            {
                // A quoted key is a string, whatever colour a key has.
                if (grammar[next].Kind is CodeTokenKind.String or CodeTokenKind.Comment or CodeTokenKind.Plain
                    || text[grammar[next].Start] == '"')
                {
                    column = grammar[next].End - 1;
                    continue;
                }
                // An attribute is one token, the strings and the characters it is given included.
                if (grammar[next].Kind == CodeTokenKind.Attribute)
                {
                    var end = Math.Min(literals.LiteralEnd(text, column), grammar[next].End);
                    if (end > column)
                    {
                        column = end - 1;
                        continue;
                    }
                }
            }
            foreach (var (opens, closes) in pairs)
            {
                if (text[column] == opens)
                {
                    open = new CodeOpenBracket(opens, open);
                    found.Add(new CodeToken(column, 1, KindAt(open.Depth)));
                    break;
                }
                if (text[column] != closes) continue;
                // It closes the last of its own that is open, and what was opened inside that one was never closed.
                var pair = open?.Last(opens);
                found.Add(new CodeToken(column, 1, pair is null ? CodeTokenKind.BracketUnpaired : KindAt(pair.Depth)));
                if (pair is not null) open = pair.Around;
                break;
            }
        }
        return open;
    }

    /// <summary>The kind of a pair with <paramref name="depth"/> around it: three, then the first again.</summary>
    private static CodeTokenKind KindAt(int depth) => (depth % 3) switch
    {
        0 => CodeTokenKind.BracketFirst,
        1 => CodeTokenKind.BracketSecond,
        _ => CodeTokenKind.BracketThird,
    };
}
