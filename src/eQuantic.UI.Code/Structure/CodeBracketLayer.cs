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

    // The innermost bracket open at the end of each line in the language it is written in, or null where none is.
    private readonly List<CodeOpenBracket?> _open = [];

    // The language each line is written in, and the innermost bracket open there in the document's own, which goes on after what
    // it holds: the brace a page of PHP opens before its markup and closes after it.
    private readonly List<ICodeLanguage> _languages = [];
    private readonly List<CodeOpenBracket?> _outer = [];

    /// <summary>Drops what is known of <paramref name="line"/> and of every one after it.</summary>
    internal void TrimTo(int line)
    {
        if (line >= _brackets.Count) return;
        _brackets.RemoveRange(line, _brackets.Count - line);
        _open.RemoveRange(line, _open.Count - line);
        _languages.RemoveRange(line, _languages.Count - line);
        _outer.RemoveRange(line, _outer.Count - line);
    }

    /// <summary>The brackets of <paramref name="line"/>, each in the colour of its depth, by the lines above it.</summary>
    internal IReadOnlyList<CodeToken> Of(CodeHighlighter highlighter, CodeDocument document, int line)
    {
        if (line < 0 || line >= document.LineCount) return [];
        while (_brackets.Count <= line)
        {
            var index = _brackets.Count;
            var language = highlighter.LanguageOf(document, index);
            var own = language == highlighter.Language;
            var outer = index == 0 ? null : _outer[index - 1];
            // A language that is held starts with nothing open, whatever the last one that was held left so.
            var open = own ? outer : index > 0 && _languages[index - 1] == language ? _open[index - 1] : null;
            var pairs = language.Rules.ColoredBrackets ?? language.Rules.Brackets;
            var found = new List<CodeToken>();
            if (pairs.Count > 0)
            {
                // A language that is none of the family says nothing of its strings, and what its attributes hold is read as C#'s.
                var literals = language as CurlyBraceLanguage ?? (CurlyBraceLanguage)CodeLanguages.CSharp;
                open = Read(document.Line(index), highlighter.GrammarFor(document, index), literals, pairs, open, found);
            }
            _brackets.Add(found);
            _open.Add(open);
            _languages.Add(language);
            _outer.Add(own ? open : outer);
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
