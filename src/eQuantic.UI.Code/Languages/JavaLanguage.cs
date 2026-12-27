using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>Java, with its text blocks and its annotations.</summary>
public sealed class JavaLanguage : CurlyBraceLanguage
{
    public override string Name => "Java";

    protected override bool HasAtDecorators => true;

    /// <summary>A text block opens with three quotes and closes with the next three no backslash escapes.</summary>
    protected override CodeStringStart? StringAt(string line, int index) =>
        Repeats(line, index, '"', 3) ? new CodeStringStart(index + 3, StateMultilineString) : base.StringAt(line, index);

    protected override CodeStringStop? StringStop(string line, int from, int state, bool expressions)
    {
        if (state != StateMultilineString) return base.StringStop(line, from, state, expressions);
        for (var i = from; i < line.Length; i++)
        {
            if (line[i] == '\\') i++;
            else if (Repeats(line, i, '"', 3)) return new CodeStringStop(i, i + 3, CodeStringStopKind.Closes);
        }
        return null;
    }

    /// <summary><c>@interface</c> declares an annotation, and is not one.</summary>
    protected override CodeTokenKind WordKind(string word, string line, int afterIndex) =>
        word == "@interface" ? CodeTokenKind.Keyword : base.WordKind(word, line, afterIndex);

    protected override IReadOnlySet<string> ReservedWords { get; } = new HashSet<string>
    {
        "abstract", "assert", "break", "case", "catch", "class", "const", "continue", "default", "do",
        "else", "enum", "extends", "final", "finally", "for", "goto", "if", "implements", "import", "instanceof",
        "interface", "native", "new", "package", "private", "protected", "public", "return", "static", "strictfp",
        "super", "switch", "synchronized", "this", "throw", "throws", "transient", "try", "volatile", "while", "yield",
    };

    protected override IReadOnlySet<string> SoftWords { get; } = new HashSet<string>
    {
        "exports", "module", "open", "opens", "permits", "provides", "record", "requires", "sealed", "to",
        "transitive", "uses", "when", "with",
    };

    protected override IReadOnlySet<string> TypeWords { get; } = new HashSet<string>
    {
        "boolean", "byte", "char", "double", "float", "int", "long", "short", "var", "void",
    };
}
