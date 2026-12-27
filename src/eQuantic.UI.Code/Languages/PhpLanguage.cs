using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// PHP, and the page it is written in: what stands outside <c>&lt;?php … ?&gt;</c> is markup, coloured as
/// <see cref="CodeLanguages.Xml"/> is.
/// <para>
/// A file starts outside, and a snippet in an article starts inside, with no tag. The first line says which: code never starts
/// a line with a tag, so one that does is a page's.
/// </para>
/// </summary>
public sealed class PhpLanguage : CurlyBraceLanguage
{
    public override string Name => "PHP";

    /// <summary>Outside the code: this plus the state of the markup.</summary>
    private const int StateMarkup = 8;

    /// <summary>The bits a state of the code takes. Above them goes the state of the markup around it, which goes on after the
    /// closing tag: a comment of the page may hold code.</summary>
    private const int CodeBits = 29;

    public override int Tokenize(string line, int state, List<CodeToken> into)
    {
        var code = state & ((1 << CodeBits) - 1);
        var outside = code is >= StateMarkup and < StateRawString || (state == StateNormal && StartsWithATag(line));
        var markup = outside && state != StateNormal ? code - StateMarkup : state >> CodeBits;
        var at = 0;
        var depth = 0;
        while (true)
        {
            if (outside)
            {
                var open = OpenTag(line, at);
                var end = open < 0 ? line.Length : open;
                markup = Markup(line, at, end, markup, into);
                if (open < 0) return StateMarkup + markup;
                at = open + (line[open + 2] == '=' ? 3 : 5);
                Add(into, open, at - open, CodeTokenKind.Attribute);
                code = StateNormal;
            }
            else
            {
                (at, code, depth) = Scan(line, at, code, depth, into);
                if (at >= line.Length) return code | (markup << CodeBits);
                Add(into, at, 2, CodeTokenKind.Attribute);
                at += 2;
            }
            outside = !outside;
        }
    }

    /// <summary>Colours the markup from <paramref name="from"/> to <paramref name="to"/>, and answers the state after it.</summary>
    private static int Markup(string line, int from, int to, int state, List<CodeToken> into)
    {
        var tokens = new List<CodeToken>();
        var after = CodeLanguages.Xml.Tokenize(line[from..to], state, tokens);
        foreach (var token in tokens) Add(into, from + token.Start, token.Length, token.Kind);
        return after;
    }

    private static bool StartsWithATag(string line)
    {
        var text = line.TrimStart();
        return text.Length > 1 && text[0] == '<' && (char.IsLetter(text[1]) || text[1] is '!' or '?' or '/');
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
        var start = PastQuote(line, PastSpace(line, index + 3));
        var end = WordCharsEnd(line, start);
        if (end == start || PastSpace(line, PastQuote(line, end)) < line.Length) return null;
        return new CodeStringStart(line.Length, StateRawString + CodeDelimiter.KeyOf(line[start..end]));
    }

    private static int PastQuote(string line, int index) =>
        index < line.Length && line[index] is '"' or '\'' ? index + 1 : index;

    protected override int StringEnd(string line, int from, int state, int depth)
    {
        if (state < StateRawString) return base.StringEnd(line, from, state, depth);
        // The line that opens one holds nothing of it.
        if (from > 0) return -1;
        var start = PastSpace(line, 0);
        var end = WordCharsEnd(line, start);
        return end > start && StateRawString + CodeDelimiter.KeyOf(line[start..end]) == state ? end : -1;
    }

    /// <summary>A string between double quotes holds expressions: <c>"{$row["name"]}"</c>.</summary>
    protected override int ExpressionEnd(string line, int index, char quote, int depth) =>
        quote == '"' && line[index] == '{' && index + 1 < line.Length && line[index + 1] == '$'
            ? BalancedEnd(line, index + 1, '{', '}', depth) : index;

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
        if (word[0] == '$') return CodeTokenKind.Plain;
        var start = afterIndex - word.Length;
        if (start > 1 && line[start - 1] == '>' && line[start - 2] == '-')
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
