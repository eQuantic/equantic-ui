using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// The scripts of a shell: <c>sh</c>, <c>bash</c> and <c>zsh</c>. A word is a command or what is handed to one by where it stands, so
/// the shared scan reads what the marks say, and what each word is comes after it, over the tokens of the line.
/// </summary>
public sealed class ShellLanguage : CurlyBraceLanguage, ICodeLanguage
{
    /// <summary>After a line that ends with a backslash in the middle of a command: the next one goes on with its words.</summary>
    internal const int StateContinued = 5;

    /// <summary>Inside <c>$'…'</c>, where a backslash escapes.</summary>
    private const int StateEscaped = 6;

    /// <summary>In the list a name is set to, <c>names=(</c>, which holds words and no command.</summary>
    private const int StateList = 7;

    /// <summary>What a here-document's key is counted in, over <see cref="CurlyBraceLanguage.StateRawString"/>: 1 when nothing is read in
    /// it, and 2 when tabs may stand before the word that closes it.</summary>
    private const int DocumentUnit = 4;

    public override string Name => "Shell";

    public override CodeLanguageRules Rules { get; } = new()
    {
        LineComment = "#",
        Quotes = ['"', '\'', '`'],
        IndentAfter = ['{', '('],
        OutdentOn = ['}', ')'],
        IndentWidth = 2,
    };

    public override CodeState Tokenize(string line, CodeState state, List<CodeToken> into)
    {
        var first = into.Count;
        var goesOn = state.Value is StateContinued or StateList;
        var after = base.Tokenize(line, goesOn ? In(state, StateNormal) : state, into);
        var (opened, starts) = Commands(line, into, first, state);
        if (after.Value != StateNormal) return after;
        if (opened != StateNormal) return In(after, opened);
        // The next line starts a command, whatever ends this one: a && \
        if (starts) return after;
        var ends = into.Count > first ? into[^1] : default;
        return ends.Kind == CodeTokenKind.Operator && line[ends.End - 1] == '\\' && ends.End == line.Length ? In(after, StateContinued) : after;
    }

    // ---- what the marks say ------------------------------------------------------------------------------------------------

    /// <summary>A hash opens a comment where a word may start, and is part of any other: <c>a#b</c>, <c>$#</c>.</summary>
    protected override bool OpensLineComment(string line, int index) =>
        line[index] == '#' && (index == 0 || char.IsWhiteSpace(line[index - 1]) || line[index - 1] is ';' or '(' or ')' or '&' or '|');

    protected override CodeStringStart? StringAt(string line, int index)
    {
        if (line[index] == '$' && index + 1 < line.Length && line[index + 1] is '"' or '\'')
            return new CodeStringStart(index + 2, line[index + 1] == '"' ? StateQuoted : StateEscaped);
        return base.StringAt(line, index);
    }

    protected override CodeStringStop? StringStop(string line, int from, int state, bool expressions)
    {
        if (state == StateEscaped) return ScanQuoted(line, from, '\'', state, false);
        if (state == StateSingleQuoted)
        {
            var close = line.IndexOf('\'', from);
            return close < 0 ? null : new CodeStringStop(close, close + 1, CodeStringStopKind.Closes);
        }
        if (state < StateRawString) return ScanQuoted(line, from, '"', state, expressions);

        if (from == 0 && Closes(line, state)) return new CodeStringStop(0, line.Length, CodeStringStopKind.Closes);
        return expressions ? ScanHeld(line, from, state) : null;
    }

    /// <summary>Every string goes on over its lines.</summary>
    protected override bool SpansLines(string line, int state) => true;

    /// <summary>What a command says stands in a string and in a here-document: <c>"$(date)"</c>.</summary>
    protected override int ExpressionStart(string line, int index, int state) =>
        IsRead(state) && line[index] == '$' && Repeats(line, index + 1, '(', 1) ? index + 2 : index;

    protected override char ExpressionClose => ')';

    protected override int NameEnd(string line, int index, int state) => IsRead(state) ? VariableEnd(line, index) : index;

    private static bool IsRead(int state) => state == StateQuoted || (state >= StateRawString && (state - StateRawString) % 2 == 0);

    /// <summary>Digits are a number when they are the whole word: not in <c>10.0.0.1</c> nor in <c>2024-01-01</c>.</summary>
    protected override int NumberEnd(string line, int index)
    {
        var end = index;
        while (end < line.Length && char.IsAsciiDigit(line[end])) end++;
        return end == index || end == line.Length || EndsAWord(line[end]) ? end : index;
    }

    /// <summary>A word is what runs to the next space or mark. The name of what it sets, <c>name=</c>, and an option, <c>--name=</c>,
    /// end at their sign.</summary>
    protected override int WordEnd(string line, int index)
    {
        if (line[index] == '$') return VariableEnd(line, index);
        if (line[index] is '=' or '[' or ']') return index;
        var named = line[index] == '-' || char.IsLetter(line[index]) || line[index] == '_';
        var end = index;
        while (end < line.Length && !EndsAWord(line[end]) && line[end] is not ('$' or '[' or ']'))
        {
            if (named && (line[end] == '=' || StartsAt(line, end, "+="))) return end;
            if (line[end] == '\\')
            {
                if (end + 1 == line.Length) return end;
                end++;
            }
            else if (named && !CodeDocument.IsWordChar(line[end]) && !(line[index] == '-' && line[end] == '-')) named = false;
            end++;
        }
        return Math.Min(end, line.Length);
    }

    private static bool EndsAWord(char c) =>
        char.IsWhiteSpace(c) || c is '"' or '\'' or '`' or ';' or '&' or '|' or '<' or '>' or '(' or ')' or '{' or '}';

    /// <summary>Where the variable at <paramref name="index"/> ends (<c>$name</c>, <c>$1</c>, <c>$?</c>, <c>${name:-a}</c>), or
    /// <paramref name="index"/> when none stands there.</summary>
    internal static int VariableEnd(string line, int index)
    {
        if (line[index] != '$' || index + 1 >= line.Length) return index;
        var c = line[index + 1];
        if (c is '@' or '*' or '#' or '?' or '$' or '!' or '-' || char.IsAsciiDigit(c)) return index + 2;
        if (c != '{') return CodeDocument.IsWordChar(c) ? WordCharsEnd(line, index + 1) : index;
        var opened = 0;
        for (var i = index + 1; i < line.Length; i++)
        {
            if (line[i] == '\\') i++;
            else if (line[i] == '{') opened++;
            else if (line[i] == '}' && --opened == 0) return i + 1;
        }
        return line.Length;
    }

    protected override CodeTokenKind WordKind(string word, string line, int afterIndex) =>
        word[0] == '$' ? CodeTokenKind.Parameter : CodeTokenKind.Plain;

    // ---- what the words are ------------------------------------------------------------------------------------------------

    /// <summary>
    /// Says what each word of the line is, from the token <paramref name="first"/> on: a word of the shell, a command, an option, a name
    /// that is set. <paramref name="state"/> is the one the line started in. Answers the state of the here-document or of the list the line
    /// leaves open, or 0, and whether a command may start where it ends.
    /// </summary>
    private static (int Opened, bool Starts) Commands(string line, List<CodeToken> into, int first, CodeState state)
    {
        var document = StateNormal;
        // The brackets open on the line, true where what stands in them is a value and no command: $((a + 1)), names=(a b).
        var opened = new List<bool>();
        if (state.Value == StateList) opened.Add(true);
        var command = state.Value == StateNormal;
        // Where the pattern of a branch of `case` may have started.
        var branch = first;
        var (listed, named, valued, file, quoted) = (false, false, false, false, false);
        for (var at = first; at < into.Count; at++)
        {
            var token = into[at];
            var glued = at > first && into[at - 1].End == token.Start;
            if (!glued) valued = false;
            var inValue = opened.Count > 0 && opened[^1];
            if (token.Kind is CodeTokenKind.Operator or CodeTokenKind.Punctuation)
            {
                named = false;
                for (var i = token.Start; i < token.End; i++)
                {
                    var c = line[i];
                    var before = i > 0 ? line[i - 1] : '\0';
                    var next = i + 1 < line.Length ? line[i + 1] : ' ';
                    if (c == '(')
                    {
                        if (before == '(' && opened.Count > 0) opened[^1] = true;
                        inValue = before == '=' || (before != '$' && opened.Count > 0 && opened[^1]);
                        opened.Add(inValue);
                        command = !inValue;
                        file = false;
                    }
                    else if (c == ')')
                    {
                        command = opened.Count == 0 && state.Around is null;
                        // It closes nothing here, so it ends the pattern of a branch: start|restart).
                        for (var j = branch; command && j < at; j++)
                            if (into[j].Kind is CodeTokenKind.Function or CodeTokenKind.Keyword) into[j] = into[j] with { Kind = CodeTokenKind.Plain };
                        if (command) branch = at + 1;
                        if (opened.Count > 0) opened.RemoveAt(opened.Count - 1);
                        inValue = opened.Count > 0 && opened[^1];
                    }
                    else if (inValue) continue;
                    else if (c == ';')
                    {
                        command = before != ';';
                        listed = false;
                        if (!command) branch = at + 1;
                    }
                    else if (c == '`')
                    {
                        quoted = !quoted;
                        command = quoted;
                    }
                    else if (c == '|' || (c == '&' && before is not ('>' or '<') && next != '>')) command = true;
                    else if (c == '{' && char.IsWhiteSpace(next)) command = true;
                    else if (c == '[') command = false;
                    else if (c is '<' or '>') file = true;
                }
                if (!inValue && document == StateNormal && token.Length == 2 && StartsAt(line, token.Start, "<<")) document = DocumentAt(line, token.End);
                continue;
            }
            if (token.Kind == CodeTokenKind.Comment) continue;
            // A string, a variable or a number is a word, or a part of the one it is written against. So is what follows it with no space.
            if (token.Kind != CodeTokenKind.Plain || inValue || file || (glued && !StartsAWord(line, token.Start)))
            {
                if (!file && !(valued && glued)) command = false;
                file = false;
                continue;
            }

            var word = line[token.Start..token.End];
            var kind = CodeTokenKind.Plain;
            if (token.End < line.Length && (line[token.End] == '=' || StartsAt(line, token.End, "+=")) && word[0] != '-')
            {
                // What it is set to is handed to no command, and one may follow: LANG=C sort a.
                into[at] = token with { Kind = CodeTokenKind.Parameter };
                valued = true;
                continue;
            }
            if (word[0] == '-' && word.Length > 1) kind = CodeTokenKind.Property;
            else if (named || (command && token.End < line.Length && line[token.End] == '[')) kind = CodeTokenKind.Parameter;
            else if (word is "true" or "false") kind = CodeTokenKind.Constant;
            else if ((listed && word == "in") || (word == "esac" && branch == at)) kind = CodeTokenKind.Keyword;
            else if (command) kind = Flow.Contains(word) || Own.Contains(word) ? CodeTokenKind.Keyword : CodeTokenKind.Function;
            if (kind != CodeTokenKind.Plain) into[at] = token with { Kind = kind };

            if (word == "in") branch = at + 1;
            var runs = command && kind == CodeTokenKind.Keyword && Flow.Contains(word);
            listed = listed ? word != "in" : runs && word is ("for" or "case" or "select");
            named = runs && word is ("for" or "select");
            command = runs && word is not ("fi" or "done" or "esac" or "for" or "case" or "select" or "in");
        }
        if (document == StateNormal && opened.Count > 0 && opened[0]) document = StateList;
        return (document, command);
    }

    /// <summary>Whether a word starts at <paramref name="start"/>, right after a mark that ends the one before.</summary>
    private static bool StartsAWord(string line, int start) => EndsAWord(line[start - 1]) && line[start - 1] is not ('"' or '\'' or '}');

    /// <summary>The words that run others, or stand between them.</summary>
    private static readonly HashSet<string> Flow =
    [
        "!", "case", "coproc", "do", "done", "elif", "else", "esac", "fi", "for", "function", "if", "in", "select", "then", "time",
        "until", "while",
    ];

    /// <summary>The commands that are the shell's own, and change what it is or where it goes.</summary>
    private static readonly HashSet<string> Own =
    [
        "alias", "break", "continue", "declare", "eval", "exec", "exit", "export", "local", "readonly", "return", "set", "shift",
        "source", "trap", "typeset", "unalias", "unset",
    ];

    protected override IReadOnlySet<string> ReservedWords { get; } = new HashSet<string>(Flow.Where(word => word != "!").Concat(Own));

    protected override IReadOnlySet<string> TypeWords { get; } = new HashSet<string>();

    protected override IReadOnlySet<string> ConstantWords { get; } = new HashSet<string> { "false", "true" };

    // ---- here-documents ----------------------------------------------------------------------------------------------------

    /// <summary>The state of the here-document whose word follows <c>&lt;&lt;</c> at <paramref name="index"/>, or 0 when no word does. It
    /// starts in the next line, whatever the rest of this one says.</summary>
    private static int DocumentAt(string line, int index)
    {
        var tabs = index < line.Length && line[index] == '-';
        var start = PastSpace(line, tabs ? index + 1 : index);
        var end = start;
        while (end < line.Length && (line[end] is '"' or '\'' or '\\' || !EndsAWord(line[end]))) end++;
        var word = line[start..end];
        var plain = word.Contains('"') || word.Contains('\'') || word.Contains('\\');
        if (plain) word = word.Replace("\"", "").Replace("'", "").Replace("\\", "");
        return word.Length == 0 ? 0 : StateRawString + CodeDelimiter.KeyOf(word) * DocumentUnit + (tabs ? 2 : 0) + (plain ? 1 : 0);
    }

    /// <summary>Whether <paramref name="line"/> is the word that closes the here-document of <paramref name="state"/>.</summary>
    private static bool Closes(string line, int state)
    {
        var document = state - StateRawString;
        var word = document % DocumentUnit >= 2 ? line.TrimStart('\t') : line;
        return word.Length > 0 && CodeDelimiter.KeyOf(word) == document / DocumentUnit;
    }

    // ---- indentation -------------------------------------------------------------------------------------------------------

    /// <summary>A block opens with the last word of its line, <c>then</c>, <c>do</c>, or with its bracket, and a branch of <c>case</c>
    /// with the one after its pattern.</summary>
    public bool OpensBlock(string before)
    {
        before = before.TrimEnd().TrimEnd('\\');
        var tokens = Written(before);
        if (tokens.Count == 0) return false;
        var last = before[tokens[^1].Start..tokens[^1].End];
        if (tokens[^1].Kind == CodeTokenKind.Keyword) return last is "then" or "do" or "else" or "in";
        if (tokens[^1].Kind != CodeTokenKind.Punctuation) return false;
        return last[^1] is '{' or '(' || (last[^1] == ')' && !before.Contains('('));
    }

    public bool ClosesBlock(string after)
    {
        if (after.Length == 0) return false;
        var word = after[..WordCharsEnd(after, 0)];
        return after[0] is '}' or ')' || word is "fi" or "done" or "esac" or "else" or "elif";
    }

    /// <summary><c>;;</c> ends a branch of <c>case</c>, one that opened on a line before.</summary>
    public bool EndsBlock(string before)
    {
        if (!before.Contains(";;", StringComparison.Ordinal)) return false;
        var tokens = Written(before);
        if (tokens.Count == 0 || !before[..tokens[^1].End].EndsWith(";;", StringComparison.Ordinal)) return false;
        var open = 0;
        foreach (var token in tokens)
        {
            if (token.Kind != CodeTokenKind.Punctuation) continue;
            for (var i = token.Start; i < token.End; i++)
            {
                if (before[i] == '(') open++;
                else if (before[i] == ')' && --open < 0) return false;
            }
        }
        return true;
    }

    /// <summary>What a line says, with no comment at its end.</summary>
    private List<CodeToken> Written(string line)
    {
        var tokens = new List<CodeToken>();
        Tokenize(line, CodeState.Start, tokens);
        if (tokens.Count > 0 && tokens[^1].Kind == CodeTokenKind.Comment) tokens.RemoveAt(tokens.Count - 1);
        return tokens;
    }
}
