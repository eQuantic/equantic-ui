using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// CSS. A name is a selector's, a property's or a value's by where it stands, and rules stand inside rules, so what a line starts is
/// read from the mark its first statement ends with: a <c>{</c> after <c>a:hover</c>, a <c>;</c> after <c>color: red</c>.
/// </summary>
public sealed class CssLanguage : ICodeLanguage
{
    private const int AtStart = 0;
    private const int InSelector = 1;
    private const int InProperty = 2;
    private const int InValue = 3;

    /// <summary>What follows a rule's name, <c>@media</c>, to its block or its end.</summary>
    private const int InPrelude = 4;

    /// <summary>What is added to the four above inside a comment.</summary>
    private const int Commented = 8;

    /// <summary>What a state counts the blocks open in, over the rest.</summary>
    private const int BlockUnit = 16;

    public string Name => "CSS";

    public CodeLanguageRules Rules { get; } = new() { BlockComment = ("/*", "*/"), IndentWidth = 2 };

    public CodeState Tokenize(string line, CodeState state, List<CodeToken> into)
    {
        var blocks = state.Value / BlockUnit;
        var at = state.Value % Commented;
        var commented = state.Value % BlockUnit >= Commented;
        var bracketed = false;
        var i = 0;
        while (i < line.Length)
        {
            if (commented)
            {
                var close = line.IndexOf("*/", i, StringComparison.Ordinal);
                var end = close < 0 ? line.Length : close + 2;
                Add(into, i, end - i, CodeTokenKind.Comment);
                commented = close < 0;
                i = end;
                continue;
            }

            var c = line[i];
            if (char.IsWhiteSpace(c)) { i++; continue; }
            if (c == '/' && Is(line, i + 1, '*'))
            {
                Add(into, i, 2, CodeTokenKind.Comment);
                commented = true;
                i += 2;
                continue;
            }
            if (c == '"' || c == '\'')
            {
                var end = StringEnd(line, i);
                Add(into, i, end - i, CodeTokenKind.String);
                i = end;
                continue;
            }
            if (c is '{' or '}' or ';')
            {
                Add(into, i, 1, CodeTokenKind.Punctuation);
                if (c == '{') blocks++;
                else if (c == '}' && blocks > 0) blocks--;
                at = AtStart;
                bracketed = false;
                i++;
                continue;
            }
            if (at == AtStart) at = c == '@' ? InPrelude : blocks > 0 && Declares(line, i) ? InProperty : InSelector;

            var word = WordEnd(line, i);
            if (at == InSelector)
            {
                if (c == '[' || c == ']') bracketed = c == '[';
                // A mark says what the name after it is: .card, #menu, :hover, ::before.
                var name = c == ':' && Is(line, i + 1, ':') ? i + 2 : i + 1;
                var marked = c is '.' or '#' or ':' ? WordEnd(line, name) : i;
                if (marked > name)
                {
                    Add(into, i, marked - i, c == '.' ? CodeTokenKind.Type : c == '#' ? CodeTokenKind.Constant : CodeTokenKind.Function);
                    i = marked;
                }
                else if (char.IsAsciiDigit(c)) i = Number(line, i, into);
                else if (word > i)
                {
                    Add(into, i, word - i, bracketed ? CodeTokenKind.Property : CodeTokenKind.Keyword);
                    i = word;
                }
                else i = Mark(i, c, into);
                continue;
            }

            if (at == InProperty)
            {
                if (word > i) Add(into, i, word - i, CodeTokenKind.Property);
                else word = Mark(i, c, into);
                if (c == ':') at = InValue;
                i = word;
                continue;
            }

            if (c is '@' or '!' && WordEnd(line, i + 1) > i + 1)
            {
                var named = WordEnd(line, i + 1);
                Add(into, i, named - i, CodeTokenKind.Keyword);
                i = named;
                continue;
            }
            if (StartsNumber(line, i)) { i = Number(line, i, into); continue; }
            if (c == '#' && WordEnd(line, i + 1) > i + 1)
            {
                var color = WordEnd(line, i + 1);
                Add(into, i, color - i, CodeTokenKind.Number);
                i = color;
                continue;
            }
            if (word == i || (c == '-' && word == i + 1)) { i = Mark(i, c, into); continue; }
            var text = line[i..word];
            if (Is(line, word, '('))
            {
                Add(into, i, word - i, CodeTokenKind.Function);
                Add(into, word, 1, CodeTokenKind.Punctuation);
                i = word + 1;
                // An address with no quotes is text up to its bracket, the semicolons of a data address included.
                if (!text.Equals("url", StringComparison.OrdinalIgnoreCase) || i >= line.Length || line[i] is '"' or '\'') continue;
                var close = line.IndexOf(')', i);
                if (close < 0) close = line.Length;
                Add(into, i, close - i, CodeTokenKind.String);
                i = close;
                continue;
            }
            var next = word;
            while (next < line.Length && char.IsWhiteSpace(line[next])) next++;
            Add(into, i, word - i, text.StartsWith("--", StringComparison.Ordinal) || (at == InPrelude && Is(line, next, ':')) ? CodeTokenKind.Property
                : at == InValue ? CodeTokenKind.Constant
                : text is "and" or "not" or "only" or "or" or "from" or "to" ? CodeTokenKind.Keyword
                : CodeTokenKind.Plain);
            i = word;
        }
        var goesOn = at is InValue or InPrelude ? at : AtStart;
        return goesOn + (commented ? Commented : 0) + blocks * BlockUnit;
    }

    /// <summary>Whether what starts at <paramref name="index"/> in a block sets a property, by the mark it ends with. It is asked once for
    /// each statement, and reads that statement alone.</summary>
    private static bool Declares(string line, int index)
    {
        if (!char.IsLetter(line[index]) && line[index] != '-') return false;
        var i = index;
        var last = line[index];
        for (; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '{') return false;
            if (c is ';' or '}') return true;
            if (c is '"' or '\'') i = StringEnd(line, i) - 1;
            if (!char.IsWhiteSpace(c)) last = c;
        }
        if (last != ',') return true;
        // A line that ends with a comma goes on with another selector, a:hover, or with another value, which a space says: font: a,
        var colon = WordEnd(line, index);
        return colon + 1 < line.Length && line[colon] == ':' && char.IsWhiteSpace(line[colon + 1]);
    }

    private static int Mark(int index, char c, List<CodeToken> into)
    {
        Add(into, index, 1, c is '(' or ')' or '[' or ']' or ',' or ':' ? CodeTokenKind.Punctuation : CodeTokenKind.Operator);
        return index + 1;
    }

    private static bool Is(string line, int index, char c) => index < line.Length && line[index] == c;

    private static bool StartsNumber(string line, int index)
    {
        if (line[index] is '-' or '+') index++;
        if (Is(line, index, '.')) index++;
        return index < line.Length && char.IsAsciiDigit(line[index]);
    }

    /// <summary>Adds the number at <paramref name="index"/>, its sign and its unit included: <c>-1.5rem</c>, <c>50%</c>.</summary>
    private static int Number(string line, int index, List<CodeToken> into)
    {
        var end = index + 1;
        while (end < line.Length && (char.IsAsciiLetterOrDigit(line[end]) || line[end] == '.')) end++;
        if (Is(line, end, '%')) end++;
        Add(into, index, end - index, CodeTokenKind.Number);
        return end;
    }

    /// <summary>Where the name that starts at <paramref name="index"/> ends. It may hold hyphens, and a backslash escapes any
    /// character.</summary>
    private static int WordEnd(string line, int index)
    {
        while (index < line.Length && (CodeDocument.IsWordChar(line[index]) || line[index] is '-' or '\\'))
            index += line[index] == '\\' && index + 1 < line.Length ? 2 : 1;
        return index;
    }

    /// <summary>Where the string that opens at <paramref name="index"/> ends: at its quote, or with the line.</summary>
    private static int StringEnd(string line, int index)
    {
        for (var i = index + 1; i < line.Length; i++)
        {
            if (line[i] == '\\') i++;
            else if (line[i] == line[index]) return i + 1;
        }
        return line.Length;
    }

    private static void Add(List<CodeToken> into, int start, int length, CodeTokenKind kind) => CodeTokenLayer.Add(into, start, length, kind);
}
