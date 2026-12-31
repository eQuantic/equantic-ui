namespace eQuantic.UI.Code;

/// <summary>Go, whose raw strings stand between backticks and whose lines indent with a tab.</summary>
public sealed class GoLanguage : CurlyBraceLanguage
{
    public override string Name => "Go";

    /// <summary>A raw string runs to the next backtick, over as many lines as it takes, and nothing escapes one.</summary>
    protected override CodeStringStart? StringAt(string line, int index) =>
        line[index] == '`' ? new CodeStringStart(index + 1, StateMultilineString) : base.StringAt(line, index);

    protected override CodeStringStop? StringStop(string line, int from, int state, bool expressions)
    {
        if (state != StateMultilineString) return base.StringStop(line, from, state, expressions);
        var close = line.IndexOf('`', from);
        return close < 0 ? null : new CodeStringStop(close, close + 1, CodeStringStopKind.Closes);
    }

    public override CodeLanguageRules Rules { get; } = SharedRules with { Quotes = ['"', '\'', '`'], InsertSpaces = false };

    protected override IReadOnlySet<string> ReservedWords { get; } = new HashSet<string>
    {
        "break", "case", "chan", "const", "continue", "default", "defer", "else", "fallthrough", "for", "func", "go",
        "goto", "if", "import", "interface", "map", "package", "range", "return", "select", "struct", "switch", "type",
        "var",
    };

    protected override IReadOnlySet<string> TypeWords { get; } = new HashSet<string>
    {
        "any", "bool", "byte", "comparable", "complex128", "complex64", "error", "float32", "float64", "int", "int16",
        "int32", "int64", "int8", "rune", "string", "uint", "uint16", "uint32", "uint64", "uint8", "uintptr",
    };

    protected override IReadOnlySet<string> ConstantWords { get; } = new HashSet<string>
    {
        "false", "iota", "nil", "true",
    };
}
