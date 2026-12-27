using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>TOML: tables, keys, and the values a key takes, an array over lines and a string over lines among them.</summary>
public sealed class TomlLanguage : ICodeLanguage
{
    /// <summary>What a line leaves open is how many arrays, times this, and the string it is in: 1 for <c>"""</c>, 2 for <c>'''</c>.</summary>
    private const int Strings = 3;

    /// <summary>How many arrays are counted, one in another.</summary>
    private const int MostArrays = 255;

    public TomlLanguage() => Folds = new SectionFoldProvider(this, true);

    public string Name => "TOML";

    public CodeLanguageRules Rules { get; } = new()
    {
        LineComment = "#",
        IndentAfter = ['[', '{'],
        OutdentOn = [']', '}'],
        IndentWidth = 2,
    };

    public IReadOnlyList<string> Keywords { get; } = ["false", "inf", "nan", "true"];

    public ICodeFoldProvider? Folds { get; }

    public CodeState Tokenize(string line, CodeState state, List<CodeToken> into)
    {
        var arrays = state.Value / Strings;
        var text = state.Value % Strings;
        var i = PastSpace(line, 0);
        if (text != 0)
        {
            (i, var closed) = TextEnd(line, 0, text == 1 ? '"' : '\'', 3);
            CodeTokenLayer.Add(into, 0, i, CodeTokenKind.String);
            if (!closed) return state;
        }
        else
        {
            // A key at the head of a line is never in an array, so one nobody closed ends there.
            if (i == 0 && KeyEnd(line, i) > i) arrays = 0;
            if (arrays == 0 && i < line.Length && line[i] == '[')
            {
                var end = HeadingEnd(line, i);
                CodeTokenLayer.Add(into, i, end - i, CodeTokenKind.Heading);
                i = end;
            }
        }

        var key = text == 0;
        while (i < line.Length)
        {
            var c = line[i];
            if (char.IsWhiteSpace(c)) { i++; continue; }
            if (c == '#')
            {
                CodeTokenLayer.Add(into, i, line.Length - i, CodeTokenKind.Comment);
                break;
            }
            var end = key ? KeyEnd(line, i) : i;
            key = c is '{' or ',';
            if (end > i)
            {
                CodeTokenLayer.Add(into, i, end - i, CodeTokenKind.Property);
                i = end;
                continue;
            }
            if (c is '"' or '\'')
            {
                var marks = i + 2 < line.Length && line[i + 1] == c && line[i + 2] == c ? 3 : 1;
                (end, var closed) = TextEnd(line, i + marks, c, marks);
                CodeTokenLayer.Add(into, i, end - i, CodeTokenKind.String);
                if (marks == 3 && !closed) return arrays * Strings + (c == '"' ? 1 : 2);
                i = end;
                continue;
            }
            end = i;
            while (end < line.Length && (char.IsLetterOrDigit(line[end]) || line[end] is '_' or '+' or '-' or '.' or ':')) end++;
            if (end > i)
            {
                CodeTokenLayer.Add(into, i, end - i, KindOf(line[i..end]));
                i = end;
                continue;
            }
            if (c == '[') arrays = Math.Min(arrays + 1, MostArrays);
            else if (c == ']') arrays = Math.Max(arrays - 1, 0);
            CodeTokenLayer.Add(into, i, 1, c == '=' ? CodeTokenKind.Operator : CodeTokenKind.Punctuation);
            i++;
        }
        return arrays * Strings;
    }

    /// <summary>What a value with no quotes is: a number, a date or a time, by the digit it starts with, or one of the words TOML has.</summary>
    private static CodeTokenKind KindOf(string value)
    {
        var bare = value[0] is '+' or '-' ? value[1..] : value;
        if (bare is "inf" or "nan" || value is "true" or "false") return CodeTokenKind.Constant;
        return bare.Length > 0 && char.IsAsciiDigit(bare[0]) ? CodeTokenKind.Number : CodeTokenKind.Plain;
    }

    /// <summary>Where the key at <paramref name="index"/> ends, every part of it (<c>servers."a.b".port</c>), or <paramref name="index"/>
    /// when no <c>=</c> follows one there.</summary>
    private static int KeyEnd(string line, int index)
    {
        var i = index;
        while (i < line.Length)
        {
            var part = i;
            if (line[i] is '"' or '\'')
            {
                (i, var closed) = TextEnd(line, i + 1, line[i], 1);
                if (!closed) return index;
            }
            else while (i < line.Length && (char.IsLetterOrDigit(line[i]) || line[i] is '_' or '-')) i++;
            if (i == part) return index;
            var next = PastSpace(line, i);
            if (next == line.Length || line[next] is not ('.' or '=')) return index;
            if (line[next] == '=') return i;
            i = PastSpace(line, next + 1);
        }
        return index;
    }

    /// <summary>Where the name of a table ends, its brackets and all: <c>[[servers."a]b"]]</c>. A half of one is one to the end of its line.</summary>
    private static int HeadingEnd(string line, int index)
    {
        var i = index;
        while (i < line.Length)
        {
            if (line[i] is '"' or '\'') i = TextEnd(line, i + 1, line[i], 1).At;
            else if (line[i] == '#') return line[..i].TrimEnd().Length;
            else if (line[i] == ']') return i + 1 < line.Length && line[i + 1] == ']' ? i + 2 : i + 1;
            else i++;
        }
        return line.Length;
    }

    /// <summary>Where the string whose text starts at <paramref name="from"/> ends, by <paramref name="marks"/> of
    /// <paramref name="quote"/>, and whether it closes on the line. A backslash escapes between double quotes.</summary>
    private static (int At, bool Closed) TextEnd(string line, int from, char quote, int marks)
    {
        for (var i = from; i < line.Length; i++)
        {
            if (line[i] == '\\' && quote == '"') i++;
            else if (line[i] == quote)
            {
                if (marks == 1) return (i + 1, true);
                // Two more quotes may stand right before what closes: """a""""".
                var end = i;
                while (end < line.Length && end < i + 5 && line[end] == quote) end++;
                if (end - i >= marks) return (end, true);
                i = end - 1;
            }
        }
        return (line.Length, false);
    }

    private static int PastSpace(string line, int index)
    {
        while (index < line.Length && char.IsWhiteSpace(line[index])) index++;
        return index;
    }
}
