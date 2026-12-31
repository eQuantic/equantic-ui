using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// A Dockerfile: an instruction starts a line, and what follows it is read by the shell it is written for, or as JSON where it is a list
/// of them. An instruction that goes on over lines holds that language until it ends.
/// </summary>
public sealed class DockerfileLanguage : ICodeLanguage
{
    /// <summary>The next line goes on with the instruction.</summary>
    private const int StateContinued = 1;

    public string Name => "Dockerfile";

    public CodeLanguageRules Rules { get; } = new() { LineComment = "#", IndentAfter = ['\\'], OutdentOn = [] };

    public IReadOnlyList<string> Keywords { get; } =
    [
        "ADD", "ARG", "AS", "CMD", "COPY", "ENTRYPOINT", "ENV", "EXPOSE", "FROM", "HEALTHCHECK", "LABEL", "MAINTAINER", "NONE", "ONBUILD",
        "RUN", "SHELL", "STOPSIGNAL", "USER", "VOLUME", "WORKDIR",
    ];

    public CodeState Tokenize(string line, CodeState state, List<CodeToken> into)
    {
        var i = PastSpace(line, 0);
        if (state.Inside is { } held)
        {
            var inner = state.Inner ?? CodeState.Start;
            // Between the lines of an instruction an empty one says nothing, and one that starts with a hash is a comment.
            if (!ShellLanguage.IsDocument(inner) && (i == line.Length || line[i] == '#'))
            {
                CodeTokenLayer.Add(into, i, line.Length - i, CodeTokenKind.Comment);
                return state;
            }
            return Rest(line, 0, held, inner, into);
        }
        if (i == line.Length) return CodeState.Start;
        if (line[i] == '#')
        {
            CodeTokenLayer.Add(into, i, line.Length - i, CodeTokenKind.Comment);
            return CodeState.Start;
        }

        var end = WordEnd(line, i);
        var word = line[i..end].ToUpperInvariant();
        if (!Keywords.Contains(word)) return Rest(line, i, CodeLanguages.Shell, ShellLanguage.StateContinued, into);
        CodeTokenLayer.Add(into, i, end - i, CodeTokenKind.Keyword);
        var next = PastSpace(line, end);
        if (word == "ONBUILD" && next < line.Length)
        {
            // What it runs later is an instruction of its own.
            end = WordEnd(line, next);
            word = line[next..end].ToUpperInvariant();
            CodeTokenLayer.Add(into, next, end - next, CodeTokenKind.Keyword);
            next = PastSpace(line, end);
        }
        if (word == "HEALTHCHECK" && CommandAt(line, next) is >= 0 and var command)
        {
            Rest(line[..command], next, CodeLanguages.Shell, ShellLanguage.StateContinued, into);
            end = WordEnd(line, command);
            word = line[command..end];
            CodeTokenLayer.Add(into, command, end - command, CodeTokenKind.Keyword);
            next = PastSpace(line, end);
        }
        if (IsList(line, next))
            return Rest(line, next, CodeLanguages.Json, CodeState.Start, into);

        var from = into.Count;
        var runs = word is "RUN" or "CMD" or "ENTRYPOINT";
        var after = Rest(line, next, CodeLanguages.Shell, runs ? CodeState.Start : ShellLanguage.StateContinued, into);
        for (var at = from + 1; word == "FROM" && at < into.Count; at++)
            if (into[at].Length == 2 && line[into[at].Start..into[at].End].ToUpperInvariant() == "AS") into[at] = into[at] with { Kind = CodeTokenKind.Keyword };
        return after;
    }

    /// <summary>A line that ends with a backslash goes on in the next one, a step in from its instruction.</summary>
    public bool OpensBlock(string before, CodeState state) => GoesOn(before) && !char.IsWhiteSpace(before[0]);

    /// <summary>Whether a line ends with a backslash that carries its instruction on, which white space may follow.</summary>
    private static bool GoesOn(string line)
    {
        var text = line.TrimEnd();
        return text.EndsWith('\\') && !text.EndsWith("\\\\", StringComparison.Ordinal);
    }

    /// <summary>Whether a list of strings stands at <paramref name="index"/>, <c>["a", "b"]</c>, and not the test of a shell,
    /// <c>[ "$a" = b ] &amp;&amp; c</c>: by what follows its first string.</summary>
    private static bool IsList(string line, int index)
    {
        if (index >= line.Length || line[index] != '[') return false;
        var i = PastSpace(line, index + 1);
        if (i == line.Length || line[i] is ']' or '\\') return true;
        if (line[i] != '"') return false;
        i = PastSpace(line, Math.Min(CodeLineScan.NextQuote(line, i + 1, '"') + 1, line.Length));
        return i == line.Length || line[i] is ',' or '\\' || (line[i] == ']' && PastSpace(line, i + 1) == line.Length);
    }

    /// <summary>Colours the line from <paramref name="start"/> as <paramref name="held"/> does, and answers whether its instruction goes on:
    /// after a backslash, which white space may follow, and in a here-document. A string nobody closed ends with the instruction.</summary>
    private static CodeState Rest(string line, int start, ICodeLanguage held, CodeState inner, List<CodeToken> into)
    {
        var tokens = new List<CodeToken>();
        var goesOn = !ShellLanguage.IsDocument(inner) && GoesOn(line);
        var text = goesOn ? line.TrimEnd() : line;
        var after = held.Tokenize(start == 0 ? text : text[Math.Min(start, text.Length)..], inner, tokens);
        foreach (var token in tokens) into.Add(token with { Start = token.Start + start });
        return goesOn || ShellLanguage.IsDocument(after) ? new CodeState(StateContinued) { Inside = held, Inner = after } : CodeState.Start;
    }

    /// <summary>Where the <c>CMD</c> of a health check is, after its options, or -1.</summary>
    private static int CommandAt(string line, int from)
    {
        for (var i = from; i < line.Length; i = PastSpace(line, WordEnd(line, i)))
            if (line[i..WordEnd(line, i)].ToUpperInvariant() == "CMD") return i;
        return -1;
    }

    private static int WordEnd(string line, int index)
    {
        var end = index;
        while (end < line.Length && !char.IsWhiteSpace(line[end])) end++;
        return end;
    }

    private static int PastSpace(string line, int index) => CodeLineScan.PastSpace(line, index);
}
