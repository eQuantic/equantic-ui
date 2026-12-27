using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// PHP, and the page it is written in: what stands outside <c>&lt;?php … ?&gt;</c> is <see cref="CodeLanguages.Html"/>, its scripts
/// and its styles included.
/// <para>
/// A file starts outside, and a snippet in an article starts inside, with no tag. The first line says which: code never starts
/// a line with a tag, so one that does is a page's.
/// </para>
/// </summary>
public sealed class PhpLanguage : CurlyBraceLanguage
{
    public override string Name => "PHP";

    public override CodeState Tokenize(string line, CodeState state, List<CodeToken> into)
    {
        var outside = state.Inside is not null || (state == CodeState.Start && StartsWithATag(line));
        if (!outside && state.Inner is null) return base.Tokenize(line, state, into);

        var page = state.Inner ?? CodeState.Start;
        var code = outside ? CodeState.Start : state with { Inner = null };
        // The page is read whole, with a space for each character of the code, so what the code stands in goes on after it: a script,
        // an attribute, a string of either.
        var text = new List<string>();
        var known = new List<CodeToken>();
        var written = new List<CodeToken>();
        var shown = outside;
        var looks = true;
        var at = 0;
        while (at < line.Length)
        {
            var from = at;
            if (outside)
            {
                var open = OpenTag(line, at);
                at = open < 0 ? line.Length : open;
                text.Add(line[from..at]);
                if (open < 0) break;
                at += line[open + 2] == '=' ? 3 : 5;
                Add(known, open, at - open, CodeTokenKind.Attribute);
                text.Add(new string(' ', at - open));
                code = CodeState.Start;
            }
            else
            {
                (at, code, looks) = Scan(line, at, code, looks, known);
                Add(written, from, at - from, CodeTokenKind.Plain);
                if (at < line.Length)
                {
                    Add(known, at, 2, CodeTokenKind.Attribute);
                    at += 2;
                    shown = true;
                    text.Add(new string(' ', at - from));
                    outside = true;
                    continue;
                }
                text.Add(new string(' ', at - from));
                break;
            }
            outside = false;
        }

        if (shown)
        {
            var markup = new List<CodeToken>();
            page = CodeLanguages.Html.Tokenize(string.Concat(text), page, markup);
            // Nothing the page is in, a comment or a string, colours the space between two words of the code.
            into.AddRange(CodeTokenLayer.Over(CodeTokenLayer.Over(markup, written), known));
        }
        else into.AddRange(known);
        return outside
            ? new CodeState(StateNormal) { Inside = CodeLanguages.Html, Inner = page }
            : AfterLine(line, code) with { Inner = page };
    }

    private static bool StartsWithATag(string line)
    {
        var text = line.TrimStart();
        return text.Length > 0 && text[0] == '<' && (text.Length == 1 || char.IsLetter(text[1]) || text[1] is '!' or '?' or '/');
    }

    /// <summary>Where the next <c>&lt;?php</c> or <c>&lt;?=</c> opens, or -1.</summary>
    private static int OpenTag(string line, int from)
    {
        for (var i = line.IndexOf("<?", from, StringComparison.Ordinal); i >= 0; i = line.IndexOf("<?", i + 2, StringComparison.Ordinal))
        {
            if (i + 2 < line.Length && line[i + 2] == '=') return i;
            if (i + 5 <= line.Length && line[(i + 2)..(i + 5)].Equals("php", StringComparison.OrdinalIgnoreCase)) return i;
        }
        return -1;
    }

    /// <summary>A closing tag ends the code, in a line comment too, and not in a string or a block comment.</summary>
    protected override bool LeavesAt(string line, int index) =>
        line[index] == '?' && index + 1 < line.Length && line[index + 1] == '>';

    /// <summary>A hash opens a comment too, unless it opens an attribute.</summary>
    protected override bool OpensLineComment(string line, int index) =>
        base.OpensLineComment(line, index) || (line[index] == '#' && (index + 1 >= line.Length || line[index + 1] != '['));

    protected override int LineCommentEnd(string line, int index)
    {
        var close = line.IndexOf("?>", index, StringComparison.Ordinal);
        return close < 0 ? line.Length : close;
    }

    /// <summary>A here-document runs to a line that starts with its word: <c>&lt;&lt;&lt;HTML</c>, and <c>&lt;&lt;&lt;'SQL'</c>
    /// for one nothing is read in.</summary>
    protected override CodeStringStart? StringAt(string line, int index)
    {
        if (!Repeats(line, index, '<', 3)) return base.StringAt(line, index);
        var quote = PastSpace(line, index + 3);
        var start = PastQuote(line, quote);
        var end = WordCharsEnd(line, start);
        if (end == start || PastSpace(line, PastQuote(line, end)) < line.Length) return null;
        return new CodeStringStart(line.Length, HereDocument(line[start..end], line[quote] == '\''));
    }

    /// <summary>The state of a here-document closed by <paramref name="word"/>: the word's key, and whether nothing is read in it.</summary>
    private static int HereDocument(string word, bool plain) => StateRawString + CodeDelimiter.KeyOf(word) * 2 + (plain ? 1 : 0);

    private static int PastQuote(string line, int index) =>
        index < line.Length && line[index] is '"' or '\'' ? index + 1 : index;

    protected override CodeStringStop? StringStop(string line, int from, int state, bool expressions)
    {
        if (state < StateRawString) return base.StringStop(line, from, state, expressions);
        if (from == 0)
        {
            var start = PastSpace(line, 0);
            var end = WordCharsEnd(line, start);
            if (end > start && HereDocument(line[start..end], (state - StateRawString) % 2 == 1) == state) return new CodeStringStop(start, end, CodeStringStopKind.Closes);
        }
        for (var i = from; expressions && i < line.Length; i++)
        {
            if (HeldAt(line, i, state) is { } held) return held;
            if (line[i] == '\\') i++;
        }
        return null;
    }

    /// <summary>A string between double quotes and a here-document hold expressions, each from the brace before a variable:
    /// <c>"{$row["name"]}"</c>.</summary>
    protected override int ExpressionStart(string line, int index, int state) =>
        IsRead(state) && line[index] == '{' && index + 2 < line.Length && line[index + 1] == '$'
            && (line[index + 2] is '$' or '{' || WordCharsEnd(line, index + 2) > index + 2) ? index + 1 : index;

    /// <summary>And variables on their own: <c>"$name"</c>.</summary>
    protected override int NameEnd(string line, int index, int state) => IsRead(state) && line[index] == '$' ? WordEnd(line, index) : index;

    /// <summary>Whether something is read in a string: not between single quotes, nor in a here-document whose word has them.</summary>
    private static bool IsRead(int state) => state == StateQuoted || (state >= StateRawString && (state - StateRawString) % 2 == 0);

    /// <summary>Every string goes on over its lines.</summary>
    protected override bool SpansLines(string line, int state) => true;

    /// <summary>A variable is a word, its mark included.</summary>
    protected override int WordEnd(string line, int index)
    {
        if (line[index] != '$') return base.WordEnd(line, index);
        var end = WordCharsEnd(line, index + 1);
        return end > index + 1 ? end : index;
    }

    protected override int AttributeEnd(string line, int index) =>
        line[index] == '#' && index + 1 < line.Length && line[index + 1] == '[' ? BracketsEnd(line, index + 1) : index;

    /// <summary>PHP reads its own words in any case (<c>TRUE</c>, <c>Function</c>). A variable is none of them, and neither is
    /// the member of an object, which may be called like one: <c>$list->print()</c>.</summary>
    protected override CodeTokenKind WordKind(string word, string line, int afterIndex)
    {
        var start = afterIndex - word.Length;
        if (word[0] != '$' && start > 1 && line[start - 1] == '>' && line[start - 2] == '-')
            return NextNonSpace(line, afterIndex) == '(' ? CodeTokenKind.Function : CodeTokenKind.Plain;
        var lower = word.ToLowerInvariant();
        var own = ReservedWords.Contains(lower) || ConstantWords.Contains(lower) || SoftWords.Contains(lower) || TypeWords.Contains(lower);
        return base.WordKind(own ? lower : word, line, afterIndex);
    }

    protected override IReadOnlySet<string> ReservedWords { get; } = new HashSet<string>
    {
        "abstract", "and", "array", "as", "break", "callable", "case", "catch", "class", "clone", "const", "continue",
        "declare", "default", "die", "do", "echo", "else", "elseif", "empty", "enddeclare", "endfor", "endforeach",
        "endif", "endswitch", "endwhile", "exit", "extends", "final", "finally", "fn", "for", "foreach", "from",
        "function", "global", "goto", "if", "implements", "include", "include_once", "instanceof", "insteadof",
        "interface", "isset", "list", "match", "namespace", "new", "or", "parent", "print", "private", "protected",
        "public", "readonly", "require", "require_once", "return", "self", "static", "switch", "throw", "trait", "try",
        "unset", "use", "var", "while", "xor", "yield",
    };

    protected override IReadOnlySet<string> SoftWords { get; } = new HashSet<string>
    {
        "enum",
    };

    protected override IReadOnlySet<string> TypeWords { get; } = new HashSet<string>
    {
        "bool", "float", "int", "iterable", "mixed", "never", "object", "string", "void",
    };
}
