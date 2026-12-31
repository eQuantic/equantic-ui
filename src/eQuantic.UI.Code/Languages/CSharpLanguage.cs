namespace eQuantic.UI.Code;

/// <summary>C# — the language the SDK itself is written in, and the one every snippet in its own
/// documentation shows.</summary>
public sealed class CSharpLanguage : CurlyBraceLanguage
{
    public override string Name => "C#";

    /// <summary>Inside a string that holds expressions, <c>$"…{total}…"</c>, and inside a verbatim one, <c>$@"…"</c>.</summary>
    private const int StateInterpolated = 5;
    private const int StateInterpolatedVerbatim = 7;

    /// <summary>What a raw string's state counts its quotes in, over the dollars it opens with, which are
    /// <see cref="CurlyBraceLanguage.MostMarks"/> at most.</summary>
    private const int QuotesUnit = 256;

    protected override bool HasBracketAttributes => true;

    /// <summary>What a region is called, and what an error or a warning of the preprocessor says.</summary>
    protected override bool TextFollows(string line, int start, int end)
    {
        var mark = SpaceStart(line, start) - 1;
        return mark >= 0 && line[mark] == '#' && IsLineHead(line, mark)
            && line[start..end] is "region" or "endregion" or "error" or "warning";
    }

    /// <summary>A string takes <c>$</c>, <c>@</c> or both before its quote, and a raw one, of three quotes or more, a run of <c>$</c> and
    /// never an <c>@</c>: <c>@$"""</c> opens a verbatim string whose first character is an escaped quote.</summary>
    protected override CodeStringStart? StringAt(string line, int index)
    {
        if (line[index] == '\'') return base.StringAt(line, index);
        var dollars = 0;
        var verbatim = false;
        var quote = index;
        while (quote < line.Length && quote < index + MostMarks && line[quote] is '$' or '@')
        {
            if (line[quote] == '$') dollars++;
            else if (verbatim) return null;
            else verbatim = true;
            quote++;
        }
        if (quote >= line.Length || line[quote] != '"') return null;
        var quotes = QuotesAt(line, quote);
        if (quotes >= 3 && !verbatim) return new CodeStringStart(quote + quotes, StateRawString + quotes * QuotesUnit + dollars);
        var state = dollars > 0 ? (verbatim ? StateInterpolatedVerbatim : StateInterpolated) : verbatim ? StateMultilineString : StateQuoted;
        return new CodeStringStart(quote + 1, state);
    }

    protected override CodeStringStop? StringStop(string line, int from, int state, bool expressions)
    {
        if (state is StateQuoted or StateSingleQuoted or StateText) return base.StringStop(line, from, state, expressions);
        var quotes = state < StateRawString ? 0 : (state - StateRawString) / QuotesUnit;
        var dollars = state < StateRawString ? (state == StateMultilineString ? 0 : 1) : (state - StateRawString) % QuotesUnit;
        for (var i = from; i < line.Length; i++)
        {
            if (line[i] == '\\' && state == StateInterpolated) i++;
            else if (line[i] == '"')
            {
                if (quotes == 0)
                {
                    // The only escape of a verbatim string is a doubled quote.
                    if (state == StateInterpolated || !Repeats(line, i, '"', 2)) return new CodeStringStop(i, i + 1, CodeStringStopKind.Closes);
                    i++;
                    continue;
                }
                var run = QuotesAt(line, i);
                if (run >= quotes) return new CodeStringStop(i, i + run, CodeStringStopKind.Closes);
                i += run - 1;
            }
            else if (line[i] == '{' && dollars > 0)
            {
                // A raw string opens an expression with as many braces as it has dollars, and those before them are its text. In any
                // other two of them are one of the text.
                var run = CountOf(line, i, '{');
                var opens = quotes > 0 ? run >= dollars : run % 2 == 1;
                if (opens && expressions) return new CodeStringStop(i + run - dollars, i + run, CodeStringStopKind.Opens);
                i += run - 1;
            }
        }
        return null;
    }

    /// <summary>A raw string closes an expression with as many braces as it has dollars.</summary>
    protected override int ExpressionEnd(string line, int index, int state)
    {
        var braces = state < StateRawString ? 1 : (state - StateRawString) % QuotesUnit;
        return Repeats(line, index, '}', braces) ? index + braces : index;
    }

    /// <summary>The format an expression is written in: <c>{total:N2}</c>. Two colons are a name's (<c>global::System</c>).</summary>
    protected override int ExpressionTail(string line, int index)
    {
        if (line[index] != ':' || Repeats(line, index, ':', 2) || (index > 0 && line[index - 1] == ':')) return index;
        while (index < line.Length && line[index] is not ('}' or '"')) index++;
        return index;
    }

    protected override bool SpansLines(string line, int state) => state == StateInterpolatedVerbatim || base.SpansLines(line, state);

    protected override IReadOnlySet<string> ReservedWords { get; } = new HashSet<string>
    {
        "abstract", "as", "async", "await", "base", "break", "case", "catch", "checked", "class",
        "const", "continue", "default", "delegate", "do", "else", "enum", "event", "explicit",
        "extern", "file", "finally", "fixed", "for", "foreach", "get", "global", "goto", "if",
        "implicit", "in", "init", "interface", "internal", "is", "lock", "namespace", "new", "not",
        "operator", "out", "override", "params", "partial", "private", "protected", "public",
        "readonly", "record", "ref", "required", "return", "sealed", "set", "sizeof", "stackalloc",
        "static", "struct", "switch", "this", "throw", "try", "typeof", "unchecked", "unsafe",
        "using", "value", "virtual", "volatile", "when", "where", "while", "with", "yield",
    };

    protected override IReadOnlySet<string> TypeWords { get; } = new HashSet<string>
    {
        "bool", "byte", "char", "decimal", "double", "dynamic", "float", "int", "long", "nint",
        "nuint", "object", "sbyte", "short", "string", "uint", "ulong", "ushort", "var", "void",
    };

    protected override IReadOnlySet<string> ConstantWords { get; } = new HashSet<string>
    {
        "true", "false", "null", "default",
    };
}
