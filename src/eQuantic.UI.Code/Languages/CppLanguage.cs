namespace eQuantic.UI.Code;

/// <summary>C++: what C has, the words it adds, and its raw strings, which close with a delimiter of the program's own.</summary>
public sealed class CppLanguage : CLanguage
{
    public override string Name => "C++";

    /// <summary>
    /// A raw string opens with <c>R"</c>, a delimiter of up to sixteen characters and a parenthesis, after the prefix any
    /// literal takes, and closes with a parenthesis, that delimiter and a quote: <c>R"sql(…)sql"</c>.
    /// </summary>
    protected override CodeStringStart? StringAt(string line, int index)
    {
        var raw = PrefixEnd(line, index);
        if (raw + 1 >= line.Length || line[raw] != 'R' || line[raw + 1] != '"') return base.StringAt(line, index);
        var open = DelimiterEnd(line, raw + 2, '(');
        return open < 0 ? base.StringAt(line, index)
            : new CodeStringStart(open + 1, StateRawString + CodeDelimiter.KeyOf(line[(raw + 2)..open]));
    }

    protected override CodeStringStop? StringStop(string line, int from, int state, bool expressions)
    {
        if (state < StateRawString) return base.StringStop(line, from, state, expressions);
        for (var i = from; i < line.Length; i++)
        {
            if (line[i] != ')') continue;
            var quote = DelimiterEnd(line, i + 1, '"');
            if (quote >= 0 && StateRawString + CodeDelimiter.KeyOf(line[(i + 1)..quote]) == state)
                return new CodeStringStop(i, quote + 1, CodeStringStopKind.Closes);
        }
        return null;
    }

    /// <summary>Where <paramref name="close"/> stands after a delimiter that starts at <paramref name="from"/>, or -1 when
    /// what is there is no delimiter: one has at most sixteen characters, and no space, parenthesis or backslash.</summary>
    private static int DelimiterEnd(string line, int from, char close)
    {
        for (var i = from; i < line.Length && i <= from + 16; i++)
        {
            if (line[i] == close) return i;
            if (char.IsWhiteSpace(line[i]) || line[i] is '(' or ')' or '\\' or '"') return -1;
        }
        return -1;
    }

    protected override IReadOnlySet<string> ReservedWords { get; } = new HashSet<string>
    {
        "alignas", "alignof", "and", "and_eq", "asm", "auto", "bitand", "bitor", "break", "case", "catch", "class",
        "co_await", "co_return", "co_yield", "compl", "concept", "const", "const_cast", "consteval", "constexpr",
        "constinit", "continue", "decltype", "default", "delete", "do", "dynamic_cast", "else", "enum", "explicit",
        "extern", "final", "for", "friend", "goto", "if", "inline", "mutable", "namespace", "new", "noexcept", "not",
        "not_eq", "operator", "or", "or_eq", "override", "private", "protected", "public", "register",
        "reinterpret_cast", "requires", "return", "sizeof", "static", "static_assert", "static_cast", "struct",
        "switch", "template", "this", "thread_local", "throw", "try", "typedef", "typeid", "typename", "union",
        "using", "virtual", "volatile", "while", "xor", "xor_eq",
    };

    protected override IReadOnlySet<string> SoftWords { get; } = new HashSet<string>
    {
        "export", "import", "module",
    };

    protected override IReadOnlySet<string> TypeWords { get; } = new HashSet<string>
    {
        "bool", "char", "char16_t", "char32_t", "char8_t", "double", "float", "int", "int16_t", "int32_t", "int64_t",
        "int8_t", "intptr_t", "long", "ptrdiff_t", "short", "signed", "size_t", "ssize_t", "string", "string_view",
        "uint16_t", "uint32_t", "uint64_t", "uint8_t", "uintptr_t", "unsigned", "void", "wchar_t",
    };
}
