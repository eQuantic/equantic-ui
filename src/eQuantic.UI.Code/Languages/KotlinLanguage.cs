namespace eQuantic.UI.Code;

/// <summary>Kotlin, with its raw strings, its nested comments and its names between backticks.</summary>
public sealed class KotlinLanguage : CurlyBraceLanguage
{
    public override string Name => "Kotlin";

    protected override bool HasAtDecorators => true;
    protected override bool NestsBlockComments => true;

    /// <summary>A raw string opens with three quotes, whatever follows them, and closes with a run of three or more.</summary>
    protected override CodeStringStart? StringAt(string line, int index) =>
        Repeats(line, index, '"', 3) ? new CodeStringStart(index + 3, StateRawString + 3) : base.StringAt(line, index);

    protected override CodeStringStop? StringStop(string line, int from, int state, bool expressions) =>
        state >= StateRawString ? ScanRaw(line, from, 3, state, expressions) : base.StringStop(line, from, state, expressions);

    /// <summary>A string holds expressions: <c>"${names.joinToString(", ")}"</c>.</summary>
    protected override int ExpressionStart(string line, int index, int state) =>
        state != StateSingleQuoted && line[index] == '$' && Repeats(line, index + 1, '{', 1) ? index + 2 : index;

    /// <summary>And names on their own: <c>"$name"</c>.</summary>
    protected override int NameEnd(string line, int index, int state)
    {
        if (state == StateSingleQuoted || line[index] != '$' || index + 1 >= line.Length || char.IsDigit(line[index + 1])) return index;
        var end = WordCharsEnd(line, index + 1);
        return end > index + 1 ? end : index;
    }

    protected override int WordEnd(string line, int index) =>
        line[index] == '`' ? QuotedNameEnd(line, index) : base.WordEnd(line, index);

    protected override IReadOnlySet<string> ReservedWords { get; } = new HashSet<string>
    {
        "abstract", "as", "break", "catch", "class", "companion", "const", "constructor", "continue", "crossinline",
        "do", "else", "final", "finally", "for", "fun", "get", "if", "import", "in", "init", "interface", "internal",
        "is", "lateinit", "noinline", "object", "override", "package", "private", "protected", "public", "reified",
        "return", "sealed", "set", "super", "suspend", "tailrec", "this", "throw", "try", "typealias", "typeof", "val",
        "var", "vararg", "when", "where", "while",
    };

    protected override IReadOnlySet<string> SoftWords { get; } = new HashSet<string>
    {
        "actual", "annotation", "by", "data", "dynamic", "enum", "expect", "external", "infix", "inline", "inner",
        "open", "operator", "out", "value",
    };

    protected override IReadOnlySet<string> TypeWords { get; } = new HashSet<string>
    {
        "Any", "Array", "Boolean", "Byte", "Char", "Double", "Float", "Int", "Long", "Nothing", "Short", "String",
        "UByte", "UInt", "ULong", "Unit", "UShort",
    };
}
