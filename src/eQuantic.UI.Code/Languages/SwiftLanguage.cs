using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>Swift: strings between any number of hashes, on one line or on several, comments inside comments, attributes, and
/// the directives and macros a hash opens.</summary>
public sealed class SwiftLanguage : CurlyBraceLanguage
{
    public override string Name => "Swift";

    protected override bool HasAtDecorators => true;
    protected override bool NestsBlockComments => true;

    /// <summary>
    /// A string opens with any number of hashes and a quote, or three for one that goes on over lines, and closes with the
    /// same. The state counts the hashes and says which of the two it is. Nothing follows three on their line, so
    /// <c>#"""#</c> is one quote between hashes.
    /// </summary>
    protected override CodeStringStart? StringAt(string line, int index)
    {
        var quote = index + CountOf(line, index, '#', MostMarks);
        if (quote >= line.Length || line[quote] != '"') return null;
        var several = Repeats(line, quote, '"', 3) && (quote == index || NextNonSpace(line, quote + 3) == '\0');
        return new CodeStringStart(quote + (several ? 3 : 1), StateRawString + (quote - index) * 2 + (several ? 1 : 0));
    }

    protected override CodeStringStop? StringStop(string line, int from, int state, bool expressions)
    {
        var hashes = (state - StateRawString) / 2;
        var quotes = SpansLines(line, state) ? 3 : 1;
        for (var i = from; i < line.Length; i++)
        {
            // Between hashes a backslash escapes only with as many of them after it.
            if (line[i] == '\\' && Repeats(line, i + 1, '#', hashes))
            {
                var escaped = i + hashes + 1;
                if (expressions && Repeats(line, escaped, '(', 1)) return new CodeStringStop(i, escaped + 1, CodeStringStopKind.Opens);
                i = escaped;
                continue;
            }
            if (Repeats(line, i, '"', quotes) && Repeats(line, i + quotes, '#', hashes))
                return new CodeStringStop(i, i + quotes + hashes, CodeStringStopKind.Closes);
        }
        return null;
    }

    /// <summary>A string holds expressions: <c>"\(names.joined(separator: ", "))"</c>.</summary>
    protected override char ExpressionClose => ')';

    protected override bool SpansLines(string line, int state) => state >= StateRawString && (state - StateRawString) % 2 == 1;

    /// <summary>A name between backticks, and what a hash opens: <c>#if</c>, <c>#available</c>, <c>#Preview</c>.</summary>
    protected override int WordEnd(string line, int index)
    {
        if (line[index] == '`') return QuotedNameEnd(line, index);
        if (line[index] != '#') return base.WordEnd(line, index);
        var end = WordCharsEnd(line, index + 1);
        return end > index + 1 ? end : index;
    }

    protected override CodeTokenKind WordKind(string word, string line, int afterIndex) =>
        word[0] == '#' || word == "init" ? CodeTokenKind.Keyword : base.WordKind(word, line, afterIndex);

    public override CodeLanguageRules Rules { get; } = SharedRules with { Quotes = ['"'] };

    protected override IReadOnlySet<string> ReservedWords { get; } = new HashSet<string>
    {
        "as", "associatedtype", "async", "await", "break", "case", "catch", "class", "continue", "default", "defer",
        "deinit", "didSet", "do", "else", "enum", "extension", "fallthrough", "fileprivate", "final", "for", "func",
        "get", "guard", "if", "import", "in", "init", "inout", "internal", "is", "let", "mutating", "nonisolated",
        "nonmutating", "operator", "override", "package", "precedencegroup", "private", "protocol", "public", "repeat",
        "rethrows", "return", "self", "set", "static", "struct", "subscript", "super", "switch", "throw", "throws",
        "try", "typealias", "unowned", "var", "weak", "where", "while", "willSet",
    };

    protected override IReadOnlySet<string> SoftWords { get; } = new HashSet<string>
    {
        "actor", "any", "borrowing", "consuming", "convenience", "dynamic", "indirect", "infix", "isolated", "lazy",
        "macro", "open", "optional", "postfix", "prefix", "required", "sending", "some",
    };

    protected override IReadOnlySet<string> TypeWords { get; } = new HashSet<string>
    {
        "Any", "AnyObject", "Array", "Bool", "Character", "Dictionary", "Double", "Float", "Int", "Int16", "Int32",
        "Int64", "Int8", "Never", "Self", "Set", "String", "UInt", "UInt16", "UInt32", "UInt64", "UInt8", "Void",
    };

    protected override IReadOnlySet<string> ConstantWords { get; } = new HashSet<string>
    {
        "false", "nil", "true",
    };
}
