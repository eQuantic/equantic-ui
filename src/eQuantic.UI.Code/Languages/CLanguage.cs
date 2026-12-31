using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>C: its preprocessor's lines, and the prefixes and separators its literals take.</summary>
public class CLanguage : CurlyBraceLanguage
{
    public override string Name => "C";

    /// <summary>Inside the angle brackets of an <c>#include</c>.</summary>
    private const int StateHeader = 5;

    protected override char DigitSeparator => '\'';

    /// <summary>A literal takes a prefix for the width of its characters (<c>L"…"</c>, <c>u8"…"</c>), and the header an
    /// <c>#include</c> names between angle brackets is one.</summary>
    protected override CodeStringStart? StringAt(string line, int index)
    {
        if (line[index] == '<' && IsInclude(line, index)) return new CodeStringStart(index + 1, StateHeader);
        var quote = PrefixEnd(line, index);
        return quote < line.Length && line[quote] is '"' or '\'' ? base.StringAt(line, quote) : null;
    }

    protected override CodeStringStop? StringStop(string line, int from, int state, bool expressions)
    {
        if (state == StateText) return MessageEnd(line, from) is var end and >= 0 ? new CodeStringStop(end, end, CodeStringStopKind.Closes) : null;
        if (state != StateHeader) return base.StringStop(line, from, state, expressions);
        var close = line.IndexOf('>', from);
        return close < 0 ? null : new CodeStringStop(close, close + 1, CodeStringStopKind.Closes);
    }

    /// <summary>A directive is a word, its mark included, at the head of its line: <c>#include</c>, <c># define</c>.</summary>
    protected override int WordEnd(string line, int index)
    {
        if (line[index] != '#' || !IsLineHead(line, index)) return base.WordEnd(line, index);
        var name = PastSpace(line, index + 1);
        var end = WordCharsEnd(line, name);
        return end > name ? end : index;
    }

    /// <summary>What an error or a warning of the preprocessor says.</summary>
    protected override bool TextFollows(string line, int start, int end) =>
        line[start] == '#' && line[PastSpace(line, start + 1)..end] is "error" or "warning";

    /// <summary>Where the message read from <paramref name="from"/> ends, or -1 when the line does not end it: where a comment
    /// opens, as it does in no string. One that closes on the line is left in the message, which goes on after it.</summary>
    private int MessageEnd(string line, int from)
    {
        var quotes = true;
        for (var i = from; i < line.Length; i++)
        {
            if (line[i] == '"' && quotes)
            {
                // A quote that closes nowhere is a character of the message, and so is every one after it.
                if (ScanQuoted(line, i + 1, '"', StateQuoted, false) is { } closed) i = closed.Past - 1;
                else quotes = false;
            }
            else if (line[i] == '/' && i + 1 < line.Length && line[i + 1] == '/') return i;
            else if (line[i] == '/' && i + 1 < line.Length && line[i + 1] == '*')
            {
                var close = line.IndexOf("*/", i + 2, StringComparison.Ordinal);
                if (close < 0) return i;
                i = close + 1;
            }
        }
        return -1;
    }

    /// <summary><c>[[nodiscard]]</c>, which C took from C++.</summary>
    protected override int AttributeEnd(string line, int index) =>
        line[index] == '[' && index + 1 < line.Length && line[index + 1] == '[' ? BracketsEnd(line, index) : index;

    protected override CodeTokenKind WordKind(string word, string line, int afterIndex) =>
        word[0] == '#' ? CodeTokenKind.Keyword : base.WordKind(word, line, afterIndex);

    /// <summary>Where the prefix a literal may take ends: <c>L</c>, <c>u</c>, <c>U</c> or <c>u8</c>.</summary>
    protected static int PrefixEnd(string line, int index)
    {
        var c = line[index];
        if (c == 'L' || c == 'U') return index + 1;
        if (c != 'u') return index;
        return index + 1 < line.Length && line[index + 1] == '8' ? index + 2 : index + 1;
    }

    /// <summary>A string goes on into the next line after a backslash that ends this one, and so does a message.</summary>
    protected override bool SpansLines(string line, int state) =>
        (state is StateQuoted or StateSingleQuoted or StateText && line.EndsWith('\\')) || base.SpansLines(line, state);

    /// <summary>Whether what stands before <paramref name="index"/> is an <c>#include</c> alone. It is asked of every
    /// <c>&lt;</c>, so it is read back from there, and most are answered by the character before them.</summary>
    private static bool IsInclude(string line, int index)
    {
        var end = SpaceStart(line, index);
        var name = end;
        while (name > 0 && CodeDocument.IsWordChar(line[name - 1])) name--;
        var mark = SpaceStart(line, name) - 1;
        return mark >= 0 && line[mark] == '#' && IsLineHead(line, mark) && line[name..end] is "include" or "include_next" or "import";
    }

    protected override IReadOnlySet<string> ReservedWords { get; } = new HashSet<string>
    {
        "_Alignas", "_Alignof", "_Atomic", "_Generic", "_Noreturn", "_Static_assert", "_Thread_local", "alignas",
        "alignof", "auto", "break", "case", "const", "constexpr", "continue", "default", "do", "else", "enum",
        "extern", "for", "goto", "if", "inline", "register", "restrict", "return", "sizeof", "static", "static_assert",
        "struct", "switch", "thread_local", "typedef", "typeof", "typeof_unqual", "union", "volatile", "while",
    };

    protected override IReadOnlySet<string> TypeWords { get; } = new HashSet<string>
    {
        "_Bool", "_Complex", "bool", "char", "double", "float", "int", "int16_t", "int32_t", "int64_t", "int8_t",
        "intptr_t", "long", "ptrdiff_t", "short", "signed", "size_t", "ssize_t", "uint16_t", "uint32_t", "uint64_t",
        "uint8_t", "uintptr_t", "unsigned", "void", "wchar_t",
    };

    protected override IReadOnlySet<string> ConstantWords { get; } = new HashSet<string>
    {
        "false", "NULL", "nullptr", "true",
    };
}
