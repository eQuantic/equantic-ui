using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// Markdown: its headings, lists, tables, links and what a line says strongly or with emphasis. A fence holds the language it names,
/// and the front matter of a page holds YAML.
/// </summary>
public sealed class MarkdownLanguage : ICodeLanguage
{
    /// <summary>The first line of a document, where front matter may open.</summary>
    private const int StateFirst = 0;
    private const int StateText = 1;
    private const int StateFrontMatter = 2;
    private const int StateComment = 3;

    /// <summary>In a fence: this, and over it twice how many marks opened it, one more when they are <c>~</c>.</summary>
    private const int StateFence = 16;

    private readonly bool _held;

    public MarkdownLanguage() : this(false) { }

    /// <summary>The one a fence of Markdown holds, whose own fences hold nothing, so a document of fences in fences has an end.</summary>
    private MarkdownLanguage(bool held) => _held = held;

    private static readonly MarkdownLanguage Held = new(true);

    public string Name => "Markdown";

    public CodeLanguageRules Rules { get; } = new()
    {
        BlockComment = ("<!--", "-->"),
        ColoredBrackets = [],
        Quotes = ['`'],
        IndentAfter = [],
        OutdentOn = [],
        IndentWidth = 2,
    };

    public ICodeFoldProvider? Folds { get; } = new MarkdownFoldProvider();

    public CodeState Tokenize(string line, CodeState state, List<CodeToken> into)
    {
        var text = PastSpace(line, 0);
        var goesOn = AfterBlocks(line, state.Value);
        if (state.Inside is { } held)
        {
            if (goesOn == StateText)
            {
                Add(into, text, line.Length - text, CodeTokenKind.Punctuation);
                return StateText;
            }
            return state with { Inner = held.Tokenize(line, state.Inner ?? CodeState.Start, into) };
        }
        if (goesOn == StateFrontMatter)
        {
            Add(into, 0, line.Length, CodeTokenKind.Punctuation);
            return Holding(goesOn, CodeLanguages.For("yaml"));
        }
        if (goesOn >= StateFence)
        {
            var marks = PastItems(line, text);
            var name = marks + MarksOf(line, marks);
            var start = PastSpace(line, name);
            Add(into, text, line[text..marks].TrimEnd().Length, CodeTokenKind.Keyword);
            Add(into, marks, name - marks, CodeTokenKind.Punctuation);
            Add(into, start, line.TrimEnd().Length - start, CodeTokenKind.Attribute);
            return Holding(goesOn, FenceLanguage(line, start));
        }

        return Text(line, state.Value == StateComment, into);
    }

    /// <summary>Colours a line that holds no other language, and answers the number of the state after it.</summary>
    private static int Text(string line, bool commented, List<CodeToken> into)
    {
        var i = PastSpace(line, 0);
        if (!commented)
        {
            if (HeadingOf(line) > 0)
            {
                Add(into, i, line.Length - i, CodeTokenKind.Heading);
                return StateText;
            }
            if (IsRule(line, i))
            {
                Add(into, i, line.Length - i, CodeTokenKind.Punctuation);
                return StateText;
            }
            while (i < line.Length && line[i] == '>')
            {
                Add(into, i, 1, CodeTokenKind.Punctuation);
                i = PastSpace(line, i + 1);
            }
            var item = ItemEnd(line, i);
            if (item > i)
            {
                Add(into, i, item - i, CodeTokenKind.Keyword);
                i = PastSpace(line, item);
                if (IsTask(line, i))
                {
                    Add(into, i, 3, CodeTokenKind.Constant);
                    i += 3;
                }
            }
        }
        return Inline(line, i, commented, into) ? StateComment : StateText;
    }

    /// <summary>What the line after one starts with: the mark of the next item of a list, with an empty box when the item has one, or the
    /// mark of a quote. An item that opens a fence goes on under its mark, where the code stands. Null after an item that says nothing,
    /// whose mark goes.</summary>
    public string? Continues(string before)
    {
        var i = PastSpace(before, 0);
        var start = i;
        while (i < before.Length && before[i] == '>') i = PastSpace(before, i + 1);
        var quoted = before[start..i];
        // A rule written with spaces, * * *, starts as an item does.
        if (IsRule(before, i)) return quoted;
        var item = ItemEnd(before, i);
        if (item == i) return quoted.Length == 0 ? "" : i == before.Length ? null : quoted;
        var text = PastSpace(before, item);
        if (text == item) return quoted;
        if (quoted.Length == 0 && IsFence(AfterBlocks(before, StateText))) return new string(' ', PastItems(before, i) - i);
        var mark = before[i..text];
        if (char.IsAsciiDigit(mark[0]))
        {
            var digits = item - i - 1;
            mark = (int.Parse(mark[..digits], System.Globalization.CultureInfo.InvariantCulture) + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + mark[digits..];
        }
        if (IsTask(before, text))
        {
            mark += "[ ] ";
            text = PastSpace(before, text + 3);
        }
        return text == before.Length ? null : quoted + mark;
    }

    /// <summary>The level of the heading <paramref name="line"/> is, from 1 to 6, or 0.</summary>
    internal static int HeadingOf(string line)
    {
        var text = PastSpace(line, 0);
        var level = 0;
        while (level < 7 && text + level < line.Length && line[text + level] == '#') level++;
        return level is > 0 and < 7 && (text + level == line.Length || char.IsWhiteSpace(line[text + level])) ? level : 0;
    }

    /// <summary>The number of the state after <paramref name="line"/>, with nothing coloured.</summary>
    internal static int After(string line, int state)
    {
        var after = AfterBlocks(line, state);
        var text = state is StateFirst or StateText or StateComment && after == StateText;
        if (!text || (state != StateComment && !line.Contains("<!--", StringComparison.Ordinal))) return after;
        return Text(line, state == StateComment, new List<CodeToken>());
    }

    /// <summary>The number of the state after <paramref name="line"/>, by what holds whole lines alone: front matter and fences. It is
    /// <see cref="StateText"/> when neither goes on.</summary>
    private static int AfterBlocks(string line, int state)
    {
        var text = PastSpace(line, 0);
        if (state == StateFirst && line.TrimEnd() == "---") return StateFrontMatter;
        if (state == StateFrontMatter) return line.TrimEnd() is "---" or "..." ? StateText : state;
        // A fence may open on the line of a list's item, and closes on one of its own.
        if (state < StateFence) text = PastItems(line, text);
        var marks = MarksOf(line, text);
        if (state >= StateFence)
        {
            // It closes with as many of its own marks, or more, and nothing after them.
            var closes = marks > 0 && line[text] == '~' == (state % 2 == 1) && marks >= (state - StateFence) / 2 && PastSpace(line, text + marks) == line.Length;
            return closes ? StateText : state;
        }
        if (marks == 0 || state == StateComment) return StateText;
        // What a fence of backticks says holds none, or it is code in a line.
        if (line[text] == '`' && line.IndexOf('`', text + marks) >= 0) return StateText;
        return StateFence + marks * 2 + (line[text] == '~' ? 1 : 0);
    }

    /// <summary>Whether <paramref name="state"/> is of a line inside a fence.</summary>
    internal static bool IsFence(int state) => state >= StateFence;

    /// <summary>The state of a line whose next one is in <paramref name="language"/>, which has none of its own before that.</summary>
    private static CodeState Holding(int state, ICodeLanguage language) => new(state) { Inside = language };

    /// <summary>The language of a fence, by the first word after its marks: <c>```csharp</c>, <c>```{python}</c>, <c>```ts title="a.ts"</c>.</summary>
    private ICodeLanguage FenceLanguage(string line, int start)
    {
        while (start < line.Length && line[start] is '{' or '.') start++;
        var end = start;
        while (end < line.Length && !char.IsWhiteSpace(line[end]) && line[end] is not ('}' or ',' or ':')) end++;
        var language = CodeLanguages.For(line[start..end]);
        return language is not MarkdownLanguage ? language : _held ? CodeLanguages.PlainText : Held;
    }

    /// <summary>How many marks open or close a fence at <paramref name="index"/>, or 0 when fewer than three do.</summary>
    private static int MarksOf(string line, int index)
    {
        if (index >= line.Length || line[index] is not ('`' or '~')) return 0;
        var marks = RunOf(line, index);
        return marks < 3 ? 0 : marks;
    }

    private static int RunOf(string line, int index)
    {
        var end = index;
        while (end < line.Length && line[end] == line[index]) end++;
        return end - index;
    }

    /// <summary>Whether the line is a rule, or what underlines a heading: three or more of one mark, and spaces.</summary>
    private static bool IsRule(string line, int index)
    {
        if (index >= line.Length || line[index] is not ('-' or '*' or '_' or '=')) return false;
        var marks = 0;
        for (var i = index; i < line.Length; i++)
        {
            if (line[i] == line[index]) marks++;
            else if (!char.IsWhiteSpace(line[i])) return false;
        }
        return marks >= 3;
    }

    /// <summary>Where the mark of a list's item at <paramref name="index"/> ends (<c>-</c>, <c>12.</c>), or <paramref name="index"/> when
    /// none stands there.</summary>
    private static int ItemEnd(string line, int index)
    {
        var end = index;
        while (end < line.Length && end < index + 9 && char.IsAsciiDigit(line[end])) end++;
        if (end >= line.Length || !(end > index ? line[end] is '.' or ')' : line[end] is '-' or '*' or '+')) return index;
        return end + 1 == line.Length || char.IsWhiteSpace(line[end + 1]) ? end + 1 : index;
    }

    /// <summary>Where what an item says starts, past its mark and those of the items that open in it, or <paramref name="index"/> when
    /// none stands there.</summary>
    private static int PastItems(string line, int index)
    {
        for (var item = ItemEnd(line, index); item > index; item = ItemEnd(line, index)) index = PastSpace(line, item);
        return index;
    }

    private static bool IsTask(string line, int index) =>
        index + 2 < line.Length && line[index] == '[' && line[index + 1] is ' ' or 'x' or 'X' && line[index + 2] == ']'
            && (index + 3 == line.Length || char.IsWhiteSpace(line[index + 3]));

    /// <summary>Colours what a line says from <paramref name="i"/> on, and answers whether it ends inside a comment. What opens and
    /// closes nowhere is looked for once a line, by its mark and how many of them there are.</summary>
    private static bool Inline(string line, int i, bool commented, List<CodeToken> into)
    {
        var missing = new HashSet<int>();
        while (i < line.Length)
        {
            if (commented)
            {
                var close = line.IndexOf("-->", i, StringComparison.Ordinal);
                var after = close < 0 ? line.Length : close + 3;
                Add(into, i, after - i, CodeTokenKind.Comment);
                if (close < 0) return true;
                commented = false;
                i = after;
                continue;
            }

            var c = line[i];
            if (c == '\\') { i += 2; continue; }
            if (c == '|') { Add(into, i, 1, CodeTokenKind.Punctuation); i++; continue; }
            if (c is '`' or '*' or '_')
            {
                var run = RunOf(line, i);
                var end = c == '`' || Opens(line, i, run) ? RunEnd(line, i + run, c, run, missing) : -1;
                if (end >= 0) Add(into, i, end - i, c == '`' ? CodeTokenKind.String : run == 1 ? CodeTokenKind.Emphasis : CodeTokenKind.Strong);
                i = end < 0 ? i + run : end;
                continue;
            }
            if (c == '[')
            {
                var close = Next(line, i, ']', missing);
                var address = close < 0 || close + 1 >= line.Length ? '\0' : line[close + 1];
                var end = address == '(' ? Next(line, close + 1, ')', missing) : address == '[' ? Next(line, close + 1, ']', missing) : -1;
                if (end < 0 && address != ':') { i++; continue; }
                Add(into, i, 1, CodeTokenKind.Punctuation);
                Add(into, i + 1, close - i - 1, CodeTokenKind.Function);
                Add(into, close, 2, CodeTokenKind.Punctuation);
                i = close + 2;
                if (address == ':') continue;
                Add(into, i, end - i, CodeTokenKind.String);
                Add(into, end, 1, CodeTokenKind.Punctuation);
                i = end + 1;
                continue;
            }
            if (c == '<')
            {
                if (string.CompareOrdinal(line, i, "<!--", 0, 4) == 0)
                {
                    Add(into, i, 4, CodeTokenKind.Comment);
                    commented = true;
                    i += 4;
                    if (i == line.Length) return true;
                    continue;
                }
                var tag = i + 1 < line.Length && (char.IsLetter(line[i + 1]) || line[i + 1] == '/') ? Next(line, i, '>', missing) : -1;
                if (tag < 0) { i++; continue; }
                var name = i + 1;
                while (name < tag && line[name] is not (':' or '@') && !char.IsWhiteSpace(line[name])) name++;
                if (line[name] is ':' or '@') Add(into, i, tag + 1 - i, CodeTokenKind.String);
                else
                {
                    var tokens = new List<CodeToken>();
                    CodeLanguages.Html.Tokenize(line[i..(tag + 1)], CodeState.Start, tokens);
                    foreach (var token in tokens) into.Add(token with { Start = token.Start + i });
                }
                i = tag + 1;
                continue;
            }
            if (c == 'h' && IsAddress(line, i))
            {
                var end = i;
                while (end < line.Length && !char.IsWhiteSpace(line[end]) && line[end] is not (')' or '>' or '|' or '"')) end++;
                Add(into, i, end - i, CodeTokenKind.String);
                i = end;
                continue;
            }
            i++;
        }
        return commented;
    }

    /// <summary>Whether a run of <c>*</c> or <c>_</c> opens: a word follows it, and one of <c>_</c> does not stand inside a word.</summary>
    private static bool Opens(string line, int index, int run)
    {
        var next = index + run;
        if (next >= line.Length || char.IsWhiteSpace(line[next])) return false;
        return line[index] == '*' || index == 0 || !CodeDocument.IsWordChar(line[index - 1]);
    }

    /// <summary>Where the next run of exactly <paramref name="run"/> of <paramref name="mark"/> ends, or -1. One of <c>*</c> or
    /// <c>_</c> closes what stands right before it.</summary>
    private static int RunEnd(string line, int from, char mark, int run, HashSet<int> missing)
    {
        var key = run * 4 + (mark == '`' ? 0 : mark == '*' ? 1 : 2);
        if (missing.Contains(key)) return -1;
        for (var i = from; i < line.Length; i++)
        {
            if (line[i] == '\\' && mark != '`') { i++; continue; }
            if (line[i] != mark) continue;
            var length = RunOf(line, i);
            var closes = length == run && (mark == '`' || !char.IsWhiteSpace(line[i - 1]))
                && (mark != '_' || i + length == line.Length || !CodeDocument.IsWordChar(line[i + length]));
            if (closes) return i + length;
            i += length - 1;
        }
        missing.Add(key);
        return -1;
    }

    /// <summary>Where the next <paramref name="mark"/> after <paramref name="from"/> is, or -1.</summary>
    private static int Next(string line, int from, char mark, HashSet<int> missing)
    {
        var key = -mark;
        if (missing.Contains(key)) return -1;
        var next = line.IndexOf(mark, from + 1);
        if (next < 0) missing.Add(key);
        return next;
    }

    private static bool IsAddress(string line, int index) =>
        (index == 0 || !CodeDocument.IsWordChar(line[index - 1]))
            && (string.CompareOrdinal(line, index, "https://", 0, 8) == 0 || string.CompareOrdinal(line, index, "http://", 0, 7) == 0);

    private static int PastSpace(string line, int index)
    {
        while (index < line.Length && char.IsWhiteSpace(line[index])) index++;
        return index;
    }

    private static void Add(List<CodeToken> into, int start, int length, CodeTokenKind kind) => CodeTokenLayer.Add(into, start, length, kind);
}
