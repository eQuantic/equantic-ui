using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// The scanner of what is written in tags, XML and HTML: a tag, its attributes and a comment go on over as many lines as they take, and
/// what stands between two tags is text, where a quote is a quote.
/// </summary>
public abstract class MarkupLanguage : ICodeLanguage
{
    private const int StateText = 0;
    private const int StateComment = 1;
    private const int StateTag = 2;
    private const int StateDoubleQuoted = 3;
    private const int StateSingleQuoted = 4;
    private const int StateSection = 5;

    /// <summary>What a state counts the elements that hold a language in, over the five above.</summary>
    private const int ElementUnit = 8;

    public abstract string Name { get; }

    public CodeLanguageRules Rules { get; } = new()
    {
        BlockComment = ("<!--", "-->"),
        Brackets = [('<', '>'), ('(', ')'), ('[', ']')],
        ColoredBrackets = [],
        IndentAfter = [],
        OutdentOn = [],
        IndentWidth = 2,
    };

    /// <summary>Whether an attribute may stand with no value: <c>disabled</c>.</summary>
    protected virtual bool HasBareAttributes => false;

    /// <summary>Whether <paramref name="name"/> is of an element with nothing inside and no closing tag: <c>br</c>.</summary>
    protected virtual bool IsVoid(string name) => false;

    /// <summary>Which of the elements that hold a language <paramref name="name"/> is, by a number of its own from 1, or 0. An
    /// attribute may say more of it (<see cref="ElementAfter"/>).</summary>
    protected virtual int ElementOf(string name) => 0;

    /// <summary>What <paramref name="element"/> is once <paramref name="attribute"/> has <paramref name="value"/>.</summary>
    protected virtual int ElementAfter(int element, string attribute, string value) => element;

    /// <summary>The language <paramref name="element"/> holds, or null for none.</summary>
    protected virtual ICodeLanguage? LanguageOf(int element) => null;

    /// <summary>The name of <paramref name="element"/>, whose closing tag ends what it holds.</summary>
    protected virtual string NameOf(int element) => "";

    public CodeState Tokenize(string line, CodeState state, List<CodeToken> into)
    {
        var at = state.Value % ElementUnit;
        var element = state.Value / ElementUnit;
        var held = state.Inside;
        var inner = state.Inner ?? CodeState.Start;
        var attribute = "";
        var valued = false;
        var i = 0;
        while (i < line.Length)
        {
            if (held is not null)
            {
                var close = ClosingTag(line, i, NameOf(element));
                var end = close < 0 ? line.Length : close;
                var tokens = new List<CodeToken>();
                inner = held.Tokenize(line[i..end], inner, tokens);
                foreach (var token in tokens) into.Add(token with { Start = token.Start + i });
                i = end;
                if (close < 0) break;
                held = null;
                element = 0;
                continue;
            }
            if (at == StateComment || at == StateSection)
            {
                var mark = at == StateComment ? "-->" : "]]>";
                var close = line.IndexOf(mark, i, StringComparison.Ordinal);
                var end = close < 0 ? line.Length : close + mark.Length;
                Add(into, i, end - i, at == StateComment ? CodeTokenKind.Comment : CodeTokenKind.String);
                if (close >= 0) at = StateText;
                i = end;
                continue;
            }
            if (at == StateDoubleQuoted || at == StateSingleQuoted)
            {
                var close = line.IndexOf(at == StateDoubleQuoted ? '"' : '\'', i);
                var end = close < 0 ? line.Length : close + 1;
                Add(into, i, end - i, CodeTokenKind.String);
                if (close >= 0)
                {
                    element = ElementAfter(element, attribute, line[i..close]);
                    at = StateTag;
                }
                i = end;
                continue;
            }

            var c = line[i];
            if (IsWhiteSpace(c)) { i++; continue; }

            if (at == StateText)
            {
                if (Starts(line, i, "<!--"))
                {
                    Add(into, i, 4, CodeTokenKind.Comment);
                    at = StateComment;
                    i += 4;
                }
                else if (Starts(line, i, "<![CDATA["))
                {
                    Add(into, i, 9, CodeTokenKind.Punctuation);
                    at = StateSection;
                    i += 9;
                }
                else if (c == '<' && i + 1 < line.Length && (char.IsLetter(line[i + 1]) || line[i + 1] is '/' or '?' or '!' or '_'))
                {
                    var name = i + 1;
                    if (line[name] is '/' or '?' or '!') name++;
                    var end = NameEnd(line, name);
                    Add(into, i, name - i, CodeTokenKind.Punctuation);
                    Add(into, name, end - name, CodeTokenKind.Keyword);
                    element = name == i + 1 ? ElementOf(line[name..end]) : 0;
                    at = StateTag;
                    attribute = "";
                    valued = false;
                    i = end;
                }
                else
                {
                    var end = c == '&' ? EntityEnd(line, i) : i;
                    var kind = end > i ? CodeTokenKind.Constant : CodeTokenKind.Plain;
                    if (end == i) end = TextEnd(line, i);
                    Add(into, i, end - i, kind);
                    i = end;
                }
                continue;
            }

            if (c == '>')
            {
                Add(into, i, 1, CodeTokenKind.Punctuation);
                at = StateText;
                // A tag that closes itself holds nothing: <script src="a.js"/>.
                held = i > 0 && line[i - 1] == '/' ? null : LanguageOf(element);
                if (held is null) element = 0;
                inner = CodeState.Start;
                i++;
                continue;
            }
            if (c == '"' || c == '\'')
            {
                Add(into, i, 1, CodeTokenKind.String);
                at = c == '"' ? StateDoubleQuoted : StateSingleQuoted;
                valued = false;
                i++;
                continue;
            }
            var word = valued ? ValueEnd(line, i) : NameEnd(line, i);
            if (word == i)
            {
                Add(into, i, 1, c is '/' or '=' or '?' ? CodeTokenKind.Punctuation : CodeTokenKind.Plain);
                valued = c == '=';
                i++;
                continue;
            }
            var assigned = NextNonSpace(line, word) == '=';
            Add(into, i, word - i, valued ? CodeTokenKind.String : assigned || HasBareAttributes ? CodeTokenKind.Property : CodeTokenKind.Plain);
            if (valued) element = ElementAfter(element, attribute, line[i..word]);
            else attribute = line[i..word];
            valued = false;
            i = word;
        }

        var value = at + element * ElementUnit;
        return held is null ? value : new CodeState(value) { Inside = held, Inner = inner };
    }

    /// <summary>A tag opens a block, unless it closes one, closes itself or is of an element with nothing inside.</summary>
    public bool OpensBlock(string before, CodeState state)
    {
        var text = before.TrimEnd();
        if (!text.EndsWith('>') || text.EndsWith("/>", StringComparison.Ordinal)) return false;
        var open = text.LastIndexOf('<');
        return open >= 0 && open + 1 < text.Length && char.IsLetter(text[open + 1]) && !IsVoid(text[(open + 1)..NameEnd(text, open + 1)]);
    }

    public bool ClosesBlock(string after) => Starts(after, 0, "</");

    /// <summary>Where the closing tag of <paramref name="name"/> starts, in any case, or -1.</summary>
    private static int ClosingTag(string line, int from, string name)
    {
        for (var i = line.IndexOf("</", from, StringComparison.Ordinal); i >= 0; i = line.IndexOf("</", i + 2, StringComparison.Ordinal))
        {
            var end = i + 2 + name.Length;
            if (end > line.Length || !line[(i + 2)..end].Equals(name, StringComparison.OrdinalIgnoreCase)) continue;
            if (NameEnd(line, end) == end) return i;
        }
        return -1;
    }

    private static bool Starts(string line, int index, string mark) => string.CompareOrdinal(line, index, mark, 0, mark.Length) == 0;

    private static int NameEnd(string line, int index)
    {
        while (index < line.Length && (CodeDocument.IsWordChar(line[index]) || line[index] is '-' or ':' or '.')) index++;
        return index;
    }

    /// <summary>Where a value with no quotes ends, which only a space or the end of its tag does: <c>type=text/javascript</c>.</summary>
    private static int ValueEnd(string line, int index)
    {
        while (index < line.Length && line[index] != '>' && !IsWhiteSpace(line[index])) index++;
        return index;
    }

    /// <summary>Where the entity that opens at <paramref name="index"/> ends (<c>&amp;amp;</c>), or <paramref name="index"/> when none does.</summary>
    private static int EntityEnd(string line, int index)
    {
        var end = index + 1;
        if (end < line.Length && line[end] == '#') end++;
        var name = end;
        while (end < line.Length && end < name + 32 && char.IsAsciiLetterOrDigit(line[end])) end++;
        return end > name && end < line.Length && line[end] == ';' ? end + 1 : index;
    }

    /// <summary>Where the text that starts at <paramref name="index"/> goes to: the next space, tag or entity.</summary>
    private static int TextEnd(string line, int index)
    {
        index++;
        while (index < line.Length && line[index] is not ('<' or '&') && !IsWhiteSpace(line[index])) index++;
        return index;
    }

    /// <summary>The white space markup has (XML 1.0, production S). Any other, the no-break space among them, is text.</summary>
    private static bool IsWhiteSpace(char c) => c is ' ' or '\t' or '\n' or '\r';

    private static char NextNonSpace(string line, int from)
    {
        while (from < line.Length && IsWhiteSpace(line[from])) from++;
        return from < line.Length ? line[from] : '\0';
    }

    private static void Add(List<CodeToken> into, int start, int length, CodeTokenKind kind) => CodeTokenLayer.Add(into, start, length, kind);
}
