using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// Settings written as sections, keys and values. The family has no one grammar, so what every one of them has is read, and what the
/// two halves of it write their own way is said: a comment, and whether a value goes on after a backslash.
/// </summary>
public sealed class IniLanguage : ICodeLanguage
{
    /// <summary>After a line that ends with a backslash: the next one goes on with its value.</summary>
    private const int StateContinued = 1;

    private readonly bool _hashes;

    /// <summary>The files of Windows and of PHP: a comment starts with <c>;</c>, and a backslash is part of a path.</summary>
    public IniLanguage() : this(false) { }

    /// <param name="hashes">Whether a comment starts with <c>#</c> and a value goes on after a backslash, as in <c>.properties</c>,
    /// <c>.env</c>, <c>.editorconfig</c> and <c>.gitconfig</c>.</param>
    public IniLanguage(bool hashes)
    {
        _hashes = hashes;
        Rules = new CodeLanguageRules { LineComment = hashes ? "#" : ";", IndentAfter = [], OutdentOn = [] };
        Folds = new SectionFoldProvider(this, false);
    }

    public string Name => _hashes ? "Properties" : "INI";

    public CodeLanguageRules Rules { get; }

    public IReadOnlyList<string> Keywords { get; } = ["false", "no", "off", "on", "true", "yes"];

    public ICodeFoldProvider? Folds { get; }

    public CodeState Tokenize(string line, CodeState state, List<CodeToken> into)
    {
        var i = PastSpace(line, 0);
        if (i == line.Length) return CodeState.Start;
        if (state.Value == StateContinued) return Value(line, i, into);
        if (line[i] is '#' or ';')
        {
            CodeTokenLayer.Add(into, i, line.Length - i, CodeTokenKind.Comment);
            return CodeState.Start;
        }
        if (line[i] == '[')
        {
            var close = line.LastIndexOf(']');
            var end = close < i ? line.TrimEnd().Length : close + 1;
            CodeTokenLayer.Add(into, i, end - i, CodeTokenKind.Heading);
            return Value(line, end, into);
        }
        if (_hashes && string.CompareOrdinal(line, i, "export ", 0, 7) == 0)
        {
            CodeTokenLayer.Add(into, i, 6, CodeTokenKind.Keyword);
            i = PastSpace(line, i + 6);
        }
        var sign = i;
        while (sign < line.Length && line[sign] is not ('=' or ':')) sign++;
        CodeTokenLayer.Add(into, i, line[i..sign].TrimEnd().Length, CodeTokenKind.Property);
        CodeTokenLayer.Add(into, sign, Math.Min(1, line.Length - sign), CodeTokenKind.Operator);
        return Value(line, sign + 1, into);
    }

    /// <summary>Colours the value that starts at <paramref name="from"/>: a string between quotes, a number or a word that says yes or no
    /// when it is all of it, a variable in it, and the comment after it.</summary>
    private CodeState Value(string line, int from, List<CodeToken> into)
    {
        var start = PastSpace(line, Math.Min(from, line.Length));
        var variables = new List<CodeToken>();
        var end = line.Length;
        var i = start;
        while (i < line.Length)
        {
            var c = line[i];
            if (c is '#' or ';' && i > 0 && char.IsWhiteSpace(line[i - 1]))
            {
                end = i;
                break;
            }
            var past = i;
            if (c is '"' or '\'' && line.IndexOf(c, i + 1) is >= 0 and var close) past = close + 1;
            if (past > i) CodeTokenLayer.Add(variables, i, past - i, CodeTokenKind.String);
            else
            {
                past = VariableEnd(line, i);
                CodeTokenLayer.Add(variables, i, past - i, CodeTokenKind.Parameter);
            }
            i = Math.Max(past, i + 1);
        }

        var value = line[start..end].TrimEnd();
        var kind = KindOf(value);
        if (kind != CodeTokenKind.Plain) CodeTokenLayer.Add(into, start, value.Length, kind);
        else into.AddRange(variables);
        CodeTokenLayer.Add(into, end, line.Length - end, CodeTokenKind.Comment);
        return _hashes && end == line.Length && EndsWithABackslash(value) ? StateContinued : CodeState.Start;
    }

    /// <summary>An odd count of them: two are a backslash that is said.</summary>
    private static bool EndsWithABackslash(string value) => (value.Length - value.TrimEnd('\\').Length) % 2 == 1;

    /// <summary>Where the variable at <paramref name="index"/> ends, <c>${name}</c> and, where a hash opens a comment, <c>$name</c>.</summary>
    private int VariableEnd(string line, int index)
    {
        if (line[index] != '$' || index + 1 >= line.Length) return index;
        if (line[index + 1] == '{') return line.IndexOf('}', index) is >= 0 and var close ? close + 1 : index;
        if (!_hashes || !(char.IsLetter(line[index + 1]) || line[index + 1] == '_')) return index;
        var end = index + 1;
        while (end < line.Length && CodeDocument.IsWordChar(line[end])) end++;
        return end;
    }

    private static CodeTokenKind KindOf(string value)
    {
        if (value.Length == 0) return CodeTokenKind.Plain;
        if (value.ToLowerInvariant() is "true" or "false" or "yes" or "no" or "on" or "off") return CodeTokenKind.Constant;
        var i = value[0] is '-' or '+' ? 1 : 0;
        var points = 0;
        for (var at = i; at < value.Length; at++)
        {
            if (value[at] == '.' && at > i && at + 1 < value.Length) points++;
            else if (!char.IsAsciiDigit(value[at])) return CodeTokenKind.Plain;
        }
        return i < value.Length && points < 2 ? CodeTokenKind.Number : CodeTokenKind.Plain;
    }

    private static int PastSpace(string line, int index)
    {
        while (index < line.Length && char.IsWhiteSpace(line[index])) index++;
        return index;
    }
}
