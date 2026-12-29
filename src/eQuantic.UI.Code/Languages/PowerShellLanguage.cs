using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>PowerShell: its cmdlets, its variables, the operators it writes as words, <c>-eq</c>, and its here-strings.</summary>
public sealed class PowerShellLanguage : CurlyBraceLanguage
{
    /// <summary>Inside <c>@"</c> … <c>"@</c>.</summary>
    private const int StateHereString = StateRawString;

    /// <summary>Inside <c>@'</c> … <c>'@</c>, where nothing is read.</summary>
    private const int StatePlainHereString = StateRawString + 1;

    public override string Name => "PowerShell";

    public override CodeLanguageRules Rules { get; } = new() { LineComment = "#", BlockComment = ("<#", "#>") };

    /// <summary>A hash is part of a word it does not start.</summary>
    protected override bool OpensLineComment(string line, int index) =>
        line[index] == '#' && (index == 0 || !CodeDocument.IsWordChar(line[index - 1]));

    /// <summary>A here-string opens at the end of its line.</summary>
    protected override CodeStringStart? StringAt(string line, int index)
    {
        if (line[index] != '@' || index + 1 >= line.Length || line[index + 1] is not ('"' or '\'')) return base.StringAt(line, index);
        if (PastSpace(line, index + 2) < line.Length) return null;
        return new CodeStringStart(line.Length, line[index + 1] == '"' ? StateHereString : StatePlainHereString);
    }

    /// <summary>A backtick escapes, and a quote written twice reads as two strings side by side.</summary>
    protected override CodeStringStop? StringStop(string line, int from, int state, bool expressions)
    {
        var quote = state is StateSingleQuoted or StatePlainHereString ? '\'' : '"';
        var here = state >= StateRawString;
        if (here && from == 0 && line.Length > 1 && line[0] == quote && line[1] == '@') return new CodeStringStop(0, 2, CodeStringStopKind.Closes);
        for (var i = from; i < line.Length; i++)
        {
            if (!here && line[i] == quote) return new CodeStringStop(i, i + 1, CodeStringStopKind.Closes);
            if (quote == '\'') continue;
            if (line[i] == '`') i++;
            else if (expressions && HeldAt(line, i, state) is { } held) return held;
        }
        return null;
    }

    /// <summary>Every string goes on over its lines.</summary>
    protected override bool SpansLines(string line, int state) => true;

    protected override int ExpressionStart(string line, int index, int state) =>
        line[index] == '$' && Repeats(line, index + 1, '(', 1) ? index + 2 : index;

    protected override char ExpressionClose => ')';

    protected override int NameEnd(string line, int index, int state) => VariableEnd(line, index);

    /// <summary>Where the variable at <paramref name="index"/> ends (<c>$name</c>, <c>$env:PATH</c>, <c>$_</c>, <c>${a name}</c>), or
    /// <paramref name="index"/> when none stands there.</summary>
    private static int VariableEnd(string line, int index)
    {
        if (line[index] != '$' || index + 1 >= line.Length) return index;
        var c = line[index + 1];
        if (c is '$' or '?' or '^') return index + 2;
        if (c == '{') return line.IndexOf('}', index) is > 0 and var close ? close + 1 : index;
        var end = WordCharsEnd(line, index + 1);
        if (end == index + 1) return index;
        var scoped = end + 1 < line.Length && line[end] == ':' ? WordCharsEnd(line, end + 1) : end;
        return scoped > end + 1 ? scoped : end;
    }

    /// <summary>A cmdlet holds hyphens, <c>Get-Item</c>, an option or an operator starts with one, and a type between brackets holds dots.</summary>
    protected override int WordEnd(string line, int index)
    {
        if (line[index] == '$') return VariableEnd(line, index);
        var typed = index > 0 && line[index - 1] == '[';
        var start = line[index] == '-' && index + 1 < line.Length && char.IsLetter(line[index + 1]) && (index == 0 || !CodeDocument.IsWordChar(line[index - 1]))
            ? index + 1 : index;
        var end = base.WordEnd(line, start);
        if (end == start) return index;
        while (end + 1 < line.Length && (line[end] == '-' || (typed && line[end] == '.')) && char.IsLetter(line[end + 1])) end = WordCharsEnd(line, end + 1);
        return end;
    }

    /// <summary>The words of the language, its operators and its cmdlets are read in any case.</summary>
    protected override CodeTokenKind WordKind(string word, string line, int afterIndex)
    {
        var lower = word.ToLowerInvariant();
        if (word[0] == '$') return lower is "$true" or "$false" or "$null" ? CodeTokenKind.Constant : CodeTokenKind.Parameter;
        if (word[0] == '-') return Operators.Contains(lower[1..]) ? CodeTokenKind.Operator : CodeTokenKind.Property;
        var start = afterIndex - word.Length;
        var next = NextNonSpace(line, afterIndex);
        var before = start > 0 ? line[start - 1] : '\0';
        if (before == '[') return next == '(' ? CodeTokenKind.Attribute : next is ']' or '[' ? CodeTokenKind.Type : CodeTokenKind.Plain;
        if (before is '.' or ':') return next == '(' ? CodeTokenKind.Function : CodeTokenKind.Property;
        if (next == '=') return CodeTokenKind.Property;
        if (ReservedWords.Contains(lower)) return CodeTokenKind.Keyword;
        // A command starts its statement, and a cmdlet is one wherever it stands: Get-Item.
        var head = SpaceStart(line, start);
        return word.Contains('-') || head == 0 || line[head - 1] is '|' or ';' or '{' or '(' or '&' ? CodeTokenKind.Function : CodeTokenKind.Plain;
    }

    private static readonly HashSet<string> Operators =
    [
        "and", "as", "band", "bnot", "bor", "bxor", "ccontains", "ceq", "cge", "cgt", "cle", "clike", "clt", "cmatch", "cne", "contains",
        "creplace", "csplit", "eq", "f", "ge", "gt", "ieq", "ilike", "imatch", "in", "ireplace", "is", "isnot", "isplit", "join", "le", "like",
        "lt", "match", "ne", "not", "notcontains", "notin", "notlike", "notmatch", "or", "replace", "shl", "shr", "split", "xor",
    ];

    protected override IReadOnlySet<string> ReservedWords { get; } = new HashSet<string>
    {
        "begin", "break", "catch", "class", "continue", "data", "do", "dynamicparam", "else", "elseif", "end", "enum", "exit", "filter",
        "finally", "for", "foreach", "from", "function", "hidden", "if", "in", "param", "process", "return", "static", "switch", "throw",
        "trap", "try", "until", "using", "while",
    };

    protected override IReadOnlySet<string> TypeWords { get; } = new HashSet<string>();

    protected override IReadOnlySet<string> ConstantWords { get; } = new HashSet<string>();
}
