namespace eQuantic.UI.Code;

/// <summary>C# — the language the SDK itself is written in, and the one every snippet in its own
/// documentation shows.</summary>
public sealed class CSharpLanguage : CurlyBraceLanguage
{
    public override string Name => "C#";

    protected override bool HasVerbatimStrings => true;
    protected override bool HasRawStrings => true;
    protected override bool HasBracketAttributes => true;

    /// <summary>What a region is called, and what an error or a warning of the preprocessor says.</summary>
    protected override bool TextFollows(string line, int start, int end)
    {
        var mark = SpaceStart(line, start) - 1;
        return mark >= 0 && line[mark] == '#' && IsLineHead(line, mark)
            && line[start..end] is "region" or "endregion" or "error" or "warning";
    }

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
