using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// YAML: its keys, the scalars they take, plain, between quotes or a block of lines, and its anchors and tags. A line is read by
/// itself, and what it hands the next one is a string that goes on, the lists and maps open between brackets, or the column a block of
/// text starts at.
/// </summary>
public sealed class YamlLanguage : ICodeLanguage
{
    /// <summary>The state is a count times this, and over it what is counted: brackets open (0, and in a string between double quotes 1
    /// or single ones 2), or the column a block of text starts at (3).</summary>
    private const int Shapes = 4;
    private const int InDoubleQuotes = 1;
    private const int InSingleQuotes = 2;
    private const int InBlock = 3;

    /// <summary>How many brackets are counted, one in another.</summary>
    private const int MostOpen = 255;

    public string Name => "YAML";

    public CodeLanguageRules Rules { get; } = new()
    {
        LineComment = "#",
        Brackets = [('[', ']'), ('{', '}')],
        IndentAfter = [':', '[', '{'],
        OutdentOn = [']', '}'],
        IndentWidth = 2,
        BlocksEndByIndentation = true,
    };

    public IReadOnlyList<string> Keywords { get; } = ["false", "null", "true"];

    public ICodeFoldProvider? Folds { get; } = new IndentationFoldProvider(2, items: true);

    public CodeState Tokenize(string line, CodeState state, List<CodeToken> into)
    {
        var i = PastSpace(line, 0);
        var count = state.Value / Shapes;
        var shape = state.Value % Shapes;
        if (i == line.Length) return state;
        if (shape == InBlock)
        {
            if (i >= count && !IsMarker(line))
            {
                CodeTokenLayer.Add(into, i, line.Length - i, CodeTokenKind.String);
                return state;
            }
            count = shape = 0;
        }
        // What goes on from the line above is deeper than its key, so a line at the edge that closes nothing starts clean.
        if (i == 0 && line[0] is not (']' or '}')) count = shape = 0;
        if (shape != 0)
        {
            var quote = shape == InDoubleQuotes ? '"' : '\'';
            var close = QuoteEnd(line, i, quote);
            CodeTokenLayer.Add(into, i, (close < 0 ? line.Length : close) - i, CodeTokenKind.String);
            if (close < 0) return state;
            i = close;
        }
        else if (i == 0 && IsMarker(line))
        {
            CodeTokenLayer.Add(into, 0, 3, CodeTokenKind.Punctuation);
            i = 3;
        }
        else if (line[0] == '%')
        {
            CodeTokenLayer.Add(into, 0, line.Length, CodeTokenKind.Attribute);
            return CodeState.Start;
        }

        var node = shape == 0;
        // Where what a block of text belongs to stands: the last key or item of the line, or the line itself.
        var column = i;
        var keyed = false;
        while (i < line.Length)
        {
            var c = line[i];
            if (char.IsWhiteSpace(c)) { i++; continue; }
            if (c == '#' && (i == 0 || char.IsWhiteSpace(line[i - 1])))
            {
                CodeTokenLayer.Add(into, i, line.Length - i, CodeTokenKind.Comment);
                break;
            }
            var alone = i + 1 == line.Length || char.IsWhiteSpace(line[i + 1]);
            if (count == 0 && node && c is '-' or '?' && alone)
            {
                column = i;
                keyed = true;
                CodeTokenLayer.Add(into, i, 1, CodeTokenKind.Punctuation);
                i++;
                continue;
            }
            if (c == ':' && (alone || count > 0))
            {
                CodeTokenLayer.Add(into, i, 1, CodeTokenKind.Punctuation);
                i++;
                continue;
            }
            if (c is '[' or '{' or ']' or '}' || (c == ',' && count > 0))
            {
                if (c is '[' or '{') count = Math.Min(count + 1, MostOpen);
                else if (c != ',') count = Math.Max(count - 1, 0);
                CodeTokenLayer.Add(into, i, 1, CodeTokenKind.Punctuation);
                node = false;
                i++;
                continue;
            }
            if (c is '|' or '>' && count == 0 && BlockEnd(line, i) is > 0 and var header)
            {
                CodeTokenLayer.Add(into, i, header - i, CodeTokenKind.Operator);
                Comment(line, header, into);
                return (keyed ? column + 1 : column) * Shapes + InBlock;
            }
            if (c is '&' or '*' or '!' && (!alone || c == '!'))
            {
                var end = i + 1;
                while (end < line.Length && !char.IsWhiteSpace(line[end]) && !(count > 0 && line[end] is ',' or ']' or '}')) end++;
                CodeTokenLayer.Add(into, i, end - i, c == '!' ? CodeTokenKind.Type : CodeTokenKind.Attribute);
                i = end;
                continue;
            }

            var past = c is '"' or '\'' ? QuoteEnd(line, i + 1, c) : PlainEnd(line, i, count > 0);
            if (past < 0)
            {
                CodeTokenLayer.Add(into, i, line.Length - i, CodeTokenKind.String);
                return count * Shapes + (c == '"' ? InDoubleQuotes : InSingleQuotes);
            }
            var key = IsKey(line, past, count > 0 && c is '"' or '\'');
            if (key && count == 0)
            {
                column = i;
                keyed = true;
            }
            CodeTokenLayer.Add(into, i, past - i, key ? CodeTokenKind.Property : c is '"' or '\'' ? CodeTokenKind.String : KindOf(line[i..past]));
            node = false;
            i = past;
        }
        return count * Shapes;
    }

    /// <summary>A key that has no value on its line opens a block, and so do what says a block of text follows and a bracket.</summary>
    public bool OpensBlock(string before, CodeState state)
    {
        var tokens = new List<CodeToken>();
        var after = Tokenize(before, CodeState.Start, tokens);
        if (after.Value % Shapes == InBlock) return true;
        while (tokens.Count > 0 && tokens[^1].Kind == CodeTokenKind.Comment) tokens.RemoveAt(tokens.Count - 1);
        return tokens.Count > 0 && tokens[^1].Kind == CodeTokenKind.Punctuation && Rules.IndentAfter.Contains(before[tokens[^1].End - 1]);
    }

    /// <summary>After an item that is a value, the next one, and after an item that starts a map, what stands under its first key. An item
    /// with nothing in it ends the list, and one that brackets or quotes leave open goes on under its text.</summary>
    public string? Continues(string before)
    {
        var start = PastSpace(before, 0);
        var i = start;
        var last = start;
        while (i < before.Length && before[i] == '-' && (i + 1 == before.Length || char.IsWhiteSpace(before[i + 1])))
        {
            last = i;
            i = PastSpace(before, i + 1);
        }
        if (i == start) return "";
        if (i == before.Length) return null;
        var tokens = new List<CodeToken>();
        var after = Tokenize(before, CodeState.Start, tokens);
        if (tokens.Any(token => token.Start == i && token.Kind == CodeTokenKind.Property)) return new string(' ', i - start);
        if (after == CodeState.Start) return new string(' ', last - start) + before[last..i];
        // Brackets and quotes go on where the item's text stands, and what opens a block is a step in already.
        return OpensBlock(before, CodeState.Start) ? "" : new string(' ', i - start);
    }

    /// <summary>Whether a document starts or ends at <paramref name="line"/>: <c>---</c>, <c>...</c>.</summary>
    private static bool IsMarker(string line) =>
        (string.CompareOrdinal(line, 0, "---", 0, 3) == 0 || string.CompareOrdinal(line, 0, "...", 0, 3) == 0)
            && (line.Length == 3 || char.IsWhiteSpace(line[3]));

    /// <summary>Whether what ends at <paramref name="end"/> is a key, by the colon after it. Between brackets one follows a key between
    /// quotes with no space: <c>{"a":1}</c>.</summary>
    private static bool IsKey(string line, int end, bool tight)
    {
        var colon = PastSpace(line, end);
        return colon < line.Length && line[colon] == ':' && (tight || colon + 1 == line.Length || char.IsWhiteSpace(line[colon + 1]));
    }

    /// <summary>Where the plain scalar at <paramref name="index"/> ends: at a colon a space follows, at a comment, and between brackets at
    /// what divides them.</summary>
    private static int PlainEnd(string line, int index, bool bracketed)
    {
        var end = index;
        for (var i = index; i < line.Length; i++)
        {
            var c = line[i];
            if (char.IsWhiteSpace(c)) continue;
            if (c == '#' && i > index && char.IsWhiteSpace(line[i - 1])) break;
            if (c == ':' && (i + 1 == line.Length || char.IsWhiteSpace(line[i + 1]) || (bracketed && line[i + 1] is ',' or ']' or '}'))) break;
            if (bracketed && c is ',' or '[' or ']' or '{' or '}') break;
            end = i + 1;
        }
        return Math.Max(end, index + 1);
    }

    /// <summary>Where the string whose text goes on at <paramref name="from"/> ends, its quote and all, or -1. A quote is written twice
    /// between single ones and escaped between double ones.</summary>
    private static int QuoteEnd(string line, int from, char quote)
    {
        for (var i = CodeLineScan.NextQuote(line, from, quote); i < line.Length; i = CodeLineScan.NextQuote(line, i + 2, quote))
        {
            if (quote == '"' || i + 1 == line.Length || line[i + 1] != quote) return i + 1;
        }
        return -1;
    }

    /// <summary>Where what opens a block of text at <paramref name="index"/> ends (<c>|</c>, <c>&gt;-</c>, <c>|2+</c>), or -1 when more
    /// than a comment follows it.</summary>
    private static int BlockEnd(string line, int index)
    {
        var end = index + 1;
        while (end < line.Length && (line[end] is '+' or '-' || char.IsAsciiDigit(line[end]))) end++;
        var next = PastSpace(line, end);
        return next == line.Length || (line[next] == '#' && next > end) ? end : -1;
    }

    private static void Comment(string line, int index, List<CodeToken> into)
    {
        var start = PastSpace(line, index);
        CodeTokenLayer.Add(into, start, line.Length - start, CodeTokenKind.Comment);
    }

    /// <summary>What a plain scalar is, by the whole of it: <c>8080</c> is a number, and <c>1.2.3</c> and <c>10 days</c> are text.</summary>
    private static CodeTokenKind KindOf(string value)
    {
        if (value is "~" or "null" or "Null" or "NULL" or "true" or "True" or "TRUE" or "false" or "False" or "FALSE") return CodeTokenKind.Constant;
        return IsNumber(value) ? CodeTokenKind.Number : CodeTokenKind.String;
    }

    private static bool IsNumber(string value)
    {
        var i = value[0] is '-' or '+' ? 1 : 0;
        var rest = value[i..];
        if (rest is ".inf" or ".Inf" or ".INF" or ".nan" or ".NaN" or ".NAN") return true;
        if (rest.Length > 2 && rest[0] == '0' && rest[1] is 'x' or 'o') return rest[2..].All(char.IsAsciiHexDigit);
        var digits = 0;
        var points = 0;
        for (var at = 0; at < rest.Length; at++)
        {
            var c = rest[at];
            if (char.IsAsciiDigit(c)) digits++;
            else if (c == '.' && points == 0) points++;
            else if (c is 'e' or 'E' && digits > 0)
            {
                var power = at + 1 < rest.Length && rest[at + 1] is '-' or '+' ? rest[(at + 2)..] : rest[(at + 1)..];
                return power.Length > 0 && power.All(char.IsAsciiDigit);
            }
            else return false;
        }
        return digits > 0;
    }

    private static int PastSpace(string line, int index) => CodeLineScan.PastSpace(line, index);
}
