using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// SQL: the standard's words, in any case, with the ones PostgreSQL, SQL Server, MySQL and SQLite share, and the ways each of them writes
/// a name, a string and a parameter.
/// </summary>
public sealed class SqlLanguage : CurlyBraceLanguage, ICodeLanguage
{
    /// <summary>Inside PostgreSQL's <c>E'…'</c>, where a backslash escapes.</summary>
    private const int StateEscaped = 5;

    public override string Name => "SQL";

    public override CodeLanguageRules Rules { get; } = new()
    {
        LineComment = "--",
        BlockComment = ("/*", "*/"),
        IndentAfter = ['('],
        OutdentOn = [')'],
        IndentWidth = 2,
    };

    /// <summary>As the standard says, and PostgreSQL and SQL Server do.</summary>
    protected override bool NestsBlockComments => true;

    /// <summary>A quote is written twice in a string, which reads as two strings side by side. PostgreSQL's text between dollars closes
    /// with the word it opens with, <c>$tag$ … $tag$</c>: on one line it is a string, and over lines it is the body of a function, so
    /// what stands in it is read.</summary>
    protected override CodeStringStart? StringAt(string line, int index)
    {
        var c = line[index];
        if (c == '\'') return new CodeStringStart(index + 1, StateSingleQuoted);
        if (c == '$')
        {
            var past = DollarsEnd(line, index);
            if (past < 0 || line.IndexOf(line[index..past], past, StringComparison.Ordinal) < 0) return null;
            return new CodeStringStart(past, BetweenDollars(line[index..past]));
        }
        if (!Repeats(line, index + 1, '\'', 1) || (index > 0 && CodeDocument.IsWordChar(line[index - 1]))) return null;
        // E'\n', N'ã', B'01', X'ff'.
        return char.ToUpperInvariant(c) is 'E' or 'N' or 'B' or 'X' ? new CodeStringStart(index + 2, c is 'e' or 'E' ? StateEscaped : StateSingleQuoted) : null;
    }

    protected override CodeStringStop? StringStop(string line, int from, int state, bool expressions)
    {
        if (state < StateRawString) return state == StateEscaped ? ScanQuoted(line, from, '\'', state, false) : ClosesAt(line.IndexOf('\'', from), 1);
        for (var i = line.IndexOf('$', from); i >= 0; i = i + 1 < line.Length ? line.IndexOf('$', i + 1) : -1)
        {
            var past = DollarsEnd(line, i);
            if (past > 0 && BetweenDollars(line[i..past]) == state) return ClosesAt(i, past - i);
        }
        return null;
    }

    private static CodeStringStop? ClosesAt(int index, int length) =>
        index < 0 ? null : new CodeStringStop(index, index + length, CodeStringStopKind.Closes);

    private static int BetweenDollars(string mark) => StateRawString + CodeDelimiter.KeyOf(mark);

    /// <summary>Where the mark of a string between dollars that starts at <paramref name="index"/> ends, or -1 when none does.</summary>
    private static int DollarsEnd(string line, int index)
    {
        var end = WordCharsEnd(line, index + 1);
        return end < line.Length && line[end] == '$' ? end + 1 : -1;
    }

    /// <summary>A string goes on over lines.</summary>
    protected override bool SpansLines(string line, int state) => true;

    /// <summary>A word may be a name between quotes, or a parameter with its mark.</summary>
    protected override int WordEnd(string line, int index)
    {
        var c = line[index];
        var next = index + 1 < line.Length ? line[index + 1] : '\0';
        if (c == '"') return line.IndexOf('"', index + 1) is >= 0 and var close ? close + 1 : index;
        if (c == '`') return QuotedNameEnd(line, index);
        // [name] is one where a name may stand. After one it is a place in a list: scores[1].
        if (c == '[' && (char.IsLetter(next) || next == '_') && !(index > 0 && (CodeDocument.IsWordChar(line[index - 1]) || line[index - 1] is ']' or ')')))
            return line.IndexOf(']', index + 1) is >= 0 and var end ? end + 1 : index;
        if (c == '?') return next is '|' or '&' ? index : index + 1;
        if (c == '@') return WordCharsEnd(line, next == '@' ? index + 2 : index + 1);
        if (c == '$') return char.IsAsciiDigit(next) ? WordCharsEnd(line, index + 1) : Math.Max(DollarsEnd(line, index), index);
        if (c == ':') return (char.IsLetter(next) || next == '_') && !(index > 0 && (line[index - 1] == ':' || CodeDocument.IsWordChar(line[index - 1]))) ? WordCharsEnd(line, index + 1) : index;
        return base.WordEnd(line, index);
    }

    protected override CodeTokenKind WordKind(string word, string line, int afterIndex)
    {
        if (word[0] is '"' or '`' or '[') return CodeTokenKind.Property;
        if (word[^1] == '$') return CodeTokenKind.Punctuation;
        if (word[0] is '@' or '$' or ':' or '?') return CodeTokenKind.Parameter;
        var start = afterIndex - word.Length;
        var called = NextNonSpace(line, afterIndex) == '(';
        // What follows a dot is a name, whatever it is called: t.order.
        if (start == 0 || line[start - 1] != '.')
        {
            var lower = word.ToLowerInvariant();
            if (ReservedWords.Contains(lower)) return CodeTokenKind.Keyword;
            if (ConstantWords.Contains(lower)) return CodeTokenKind.Constant;
            if (TypeWords.Contains(lower)) return CodeTokenKind.Type;
        }
        return called ? CodeTokenKind.Function : CodeTokenKind.Plain;
    }

    /// <summary>A line that ends with a word that others follow, or is the word of a clause alone, opens a block.</summary>
    public bool OpensBlock(string before, CodeState state)
    {
        var tokens = new List<CodeToken>();
        Tokenize(before, state, tokens);
        while (tokens.Count > 0 && tokens[^1].Kind == CodeTokenKind.Comment) tokens.RemoveAt(tokens.Count - 1);
        if (tokens.Count == 0) return false;
        var last = before[tokens[^1].Start..tokens[^1].End].ToLowerInvariant();
        if (last[^1] == '(') return tokens[^1].Kind == CodeTokenKind.Punctuation;
        if (tokens[^1].Kind != CodeTokenKind.Keyword) return false;
        if (last is "begin" or "then" or "else" or "loop" or "case" or "do" or "declare") return true;
        return Clauses.Contains(before[tokens[0].Start..tokens[^1].End].ToLowerInvariant());
    }

    /// <summary>And what ends one: <c>end</c>, and the word of the next clause alone on its line.</summary>
    public bool ClosesBlock(string after)
    {
        if (after.StartsWith(')')) return true;
        var word = after[..WordCharsEnd(after, 0)].ToLowerInvariant();
        if (word is "end" or "elsif" or "elseif") return true;
        var line = after.TrimEnd().ToLowerInvariant();
        return line == "else" || (Clauses.Contains(line) && !Starts.Contains(line));
    }

    /// <summary>A clause stands under the one before it, <c>end</c> under what opened its block, and <c>else</c> under the <c>when</c> or
    /// the <c>if</c> it answers.</summary>
    public int BlocksOf(string line, string closing)
    {
        var tokens = new List<CodeToken>();
        Tokenize(line, CodeState.Start, tokens);
        var words = tokens.Where(token => token.Kind == CodeTokenKind.Keyword).Select(token => line[token.Start..token.End].ToLowerInvariant()).ToList();
        if (words.Count == 0 || line[PastSpace(line, 0)..].StartsWith("--", StringComparison.Ordinal)) return 0;
        var first = words[0];
        var word = closing[..WordCharsEnd(closing, 0)].ToLowerInvariant();
        if (word is not ("end" or "else" or "elsif" or "elseif")) return Clause.Contains(first) ? 1 : 0;
        if (word != "end" && first == "when") return 1;
        // What follows `end` says what it ends: end if, end loop.
        var blocks = first == "if" || (first == "while" && words.Contains("do")) ? 1 : 0;
        for (var i = 0; i < words.Count; i++)
        {
            if (words[i] == "end") blocks--;
            else if (words[i] is "begin" or "case" or "loop" && (i == 0 || words[i - 1] != "end")) blocks++;
        }
        return blocks;
    }

    /// <summary>The words a clause starts with, and those of the statements that others follow.</summary>
    private static readonly HashSet<string> Clause =
        ["delete", "from", "group", "having", "insert", "merge", "order", "returning", "select", "set", "update", "values", "where", "with"];

    /// <summary>What a clause is written with alone on its line, and what it says under it.</summary>
    private static readonly HashSet<string> Clauses =
        ["from", "group by", "having", "order by", "returning", "select", "select distinct", "set", "values", "where", "with"];

    /// <summary>The clauses a statement starts with, which end none before them.</summary>
    private static readonly HashSet<string> Starts = ["select", "select distinct", "with"];

    protected override IReadOnlySet<string> ReservedWords { get; } = new HashSet<string>
    {
        "add", "all", "alter", "and", "any", "as", "asc", "authorization", "begin", "between", "by", "cascade", "case", "cast", "check",
        "close", "collate", "column", "commit", "constraint", "create", "cross", "cube", "cursor", "database", "declare", "default",
        "deferrable", "deferred", "delete", "desc", "describe", "distinct", "do", "drop", "each", "else", "elseif", "elsif", "end",
        "escape", "except", "exception", "exec", "execute", "exists", "explain", "fetch", "filter", "following", "for", "foreign", "from",
        "full", "function", "grant", "group", "grouping", "having", "if", "ignore", "ilike", "in", "index", "inner", "insert", "instead",
        "intersect", "into", "is", "isolation", "join", "key", "language", "lateral", "left", "like", "limit", "loop", "materialized",
        "merge", "minus", "natural", "next", "no", "not", "nulls", "of", "offset", "on", "only", "open", "or", "order", "outer", "over",
        "partition", "pragma", "preceding", "primary", "procedure", "raise", "range", "recursive", "references", "rename", "replace",
        "restrict", "return", "returning", "returns", "revoke", "right", "rollback", "rollup", "row", "rows", "savepoint", "schema",
        "select", "sequence", "set", "sets", "some", "table", "temporary", "then", "ties", "to", "top", "transaction", "trigger",
        "truncate", "unbounded", "union", "unique", "update", "use", "using", "values", "view", "when", "where", "while", "window",
        "with", "without",
    };

    protected override IReadOnlySet<string> TypeWords { get; } = new HashSet<string>
    {
        "bigint", "bigserial", "binary", "bit", "blob", "bool", "boolean", "bytea", "char", "character", "clob", "date", "datetime",
        "datetime2", "datetimeoffset", "decimal", "double", "float", "int", "integer", "interval", "json", "jsonb", "mediumint", "money",
        "nchar", "ntext", "numeric", "nvarchar", "real", "serial", "smallint", "smallserial", "text", "time", "timestamp", "timestamptz",
        "tinyint", "uniqueidentifier", "uuid", "varbinary", "varchar", "varying",
    };

    protected override IReadOnlySet<string> ConstantWords { get; } = new HashSet<string>
    {
        "current_date", "current_time", "current_timestamp", "current_user", "false", "null", "true",
    };
}
