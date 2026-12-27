using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>Rust: raw strings between any number of hashes, strings that go on over lines, comments inside comments,
/// attributes, macros, and lifetimes, whose quote opens no character.</summary>
public sealed class RustLanguage : CurlyBraceLanguage
{
    public override string Name => "Rust";

    protected override bool NestsBlockComments => true;

    /// <summary>
    /// A string takes a <c>b</c> or a <c>c</c> before it, and an <c>r</c> makes it raw: <c>r"…"</c>, <c>br#"…"#</c>,
    /// closed by a quote and as many hashes as opened it. A quote alone is a lifetime, a word, unless a character closes it.
    /// </summary>
    protected override CodeStringStart? StringAt(string line, int index)
    {
        if (line[index] == '\'' && LifetimeEnd(line, index) > index) return null;
        var i = index;
        if (line[i] == 'b' || line[i] == 'c') i++;
        if (i < line.Length && line[i] == 'r')
        {
            var quote = i + 1 + CountOf(line, i + 1, '#');
            if (quote < line.Length && line[quote] == '"') return new CodeStringStart(quote + 1, StateRawString + quote - i - 1);
        }
        if (i > index && (i >= line.Length || (line[i] != '"' && line[i] != '\''))) return null;
        return base.StringAt(line, i);
    }

    protected override CodeStringStop? StringStop(string line, int from, int state, bool expressions)
    {
        if (state < StateRawString) return base.StringStop(line, from, state, expressions);
        var hashes = state - StateRawString;
        for (var i = from; i < line.Length; i++)
            if (line[i] == '"' && Repeats(line, i + 1, '#', hashes)) return new CodeStringStop(i, i + 1 + hashes, CodeStringStopKind.Closes);
        return null;
    }

    /// <summary>A plain string goes on over its lines too.</summary>
    protected override bool SpansLines(string line, int state) => state == StateQuoted || base.SpansLines(line, state);

    /// <summary>A lifetime (<c>'a</c>) and a raw name (<c>r#type</c>) are words.</summary>
    protected override int WordEnd(string line, int index)
    {
        if (line[index] == '\'') return LifetimeEnd(line, index);
        var raw = line[index] == 'r' && index + 2 < line.Length && line[index + 1] == '#' && IsNameStart(line[index + 2]);
        return raw ? WordCharsEnd(line, index + 2) : base.WordEnd(line, index);
    }

    /// <summary><c>#[derive(Debug)]</c>, and <c>#![no_std]</c> of the file.</summary>
    protected override int AttributeEnd(string line, int index)
    {
        if (line[index] != '#') return index;
        var open = index + 1 < line.Length && line[index + 1] == '!' ? index + 2 : index + 1;
        return open < line.Length && line[open] == '[' ? BracketsEnd(line, open) : index;
    }

    /// <summary>A macro is called with a mark: <c>println!(…)</c>, <c>vec![…]</c>.</summary>
    protected override CodeTokenKind WordKind(string word, string line, int afterIndex)
    {
        if (word[0] == '\'') return CodeTokenKind.Type;
        var called = afterIndex + 1 < line.Length && line[afterIndex] == '!' && line[afterIndex + 1] is '(' or '[' or '{';
        return called ? CodeTokenKind.Function : base.WordKind(word, line, afterIndex);
    }

    /// <summary>Where the lifetime that a quote opens ends, or <paramref name="index"/> when it opens a character: a
    /// character closes with a quote right after it.</summary>
    private static int LifetimeEnd(string line, int index)
    {
        if (index + 1 >= line.Length || !IsNameStart(line[index + 1])) return index;
        return index + 2 < line.Length && line[index + 2] == '\'' ? index : WordCharsEnd(line, index + 1);
    }

    private static bool IsNameStart(char c) => char.IsLetter(c) || c == '_';

    /// <summary>A quote alone is a lifetime as often as a character, so it does not close itself.</summary>
    public override CodeLanguageRules Rules { get; } = SharedRules with { Quotes = ['"'] };

    protected override IReadOnlySet<string> ReservedWords { get; } = new HashSet<string>
    {
        "as", "async", "await", "break", "const", "continue", "crate", "dyn", "else", "enum", "extern", "fn", "for",
        "gen", "if", "impl", "in", "let", "loop", "macro_rules", "match", "mod", "move", "mut", "pub", "ref", "return",
        "self", "static", "struct", "super", "trait", "type", "unsafe", "use", "where", "while", "yield",
    };

    protected override IReadOnlySet<string> SoftWords { get; } = new HashSet<string>
    {
        "raw", "union",
    };

    protected override IReadOnlySet<string> TypeWords { get; } = new HashSet<string>
    {
        "bool", "char", "f32", "f64", "i128", "i16", "i32", "i64", "i8", "isize", "Self", "str", "String", "u128",
        "u16", "u32", "u64", "u8", "usize",
    };

    protected override IReadOnlySet<string> ConstantWords { get; } = new HashSet<string>
    {
        "false", "true",
    };
}
