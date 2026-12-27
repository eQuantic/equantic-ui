using eQuantic.UI.Code;
using eQuantic.UI.Primitives;

namespace DefaultUIDashboard.Screens;

/// <summary>
/// What the code screen's file leaves unsaid, for the editor to say inside its lines: the parameter each argument of a
/// call is for, by the signatures <see cref="LedgerSignatures"/> knows, the type a <c>var</c> takes and the one a bare
/// <c>new()</c> makes. An argument that already says its parameter's name is left alone, as an IDE leaves it. A language
/// server answers the same question for a real app, as LSP's <c>textDocument/inlayHint</c>.
/// </summary>
public sealed class LedgerHints : ICodeInlayHintProvider
{
    public Task<IReadOnlyList<CodeInlayHint>?> HintsAsync(CodeDocument document, CodeRange range, CancellationToken cancellation)
    {
        var hints = new List<CodeInlayHint>();
        var highlighter = new CodeHighlighter(CodeLanguages.CSharp);
        for (var line = range.Start.Line; line <= range.End.Line; line++)
        {
            var text = CodeOf(document.Line(line), highlighter.TokensFor(document, line));
            // A declaration names its own parameters.
            if (!text.TrimStart().StartsWith("public ", StringComparison.Ordinal)) Arguments(text, line, hints);
            Types(text, line, hints);
        }
        return Task.FromResult<IReadOnlyList<CodeInlayHint>?>(hints);
    }

    /// <summary>The line with every character of a string or a comment written as a quote, so a parenthesis or a comma in one
    /// is no part of a call.</summary>
    private static string CodeOf(string text, IReadOnlyList<CodeToken> tokens)
    {
        var code = text;
        foreach (var token in tokens)
            if (token.Kind == CodeTokenKind.String || token.Kind == CodeTokenKind.Comment)
                code = code.Substring(0, token.Start) + new string('"', token.Length) + code.Substring(token.End);
        return code;
    }

    private static void Arguments(string text, int line, List<CodeInlayHint> hints)
    {
        for (var open = text.IndexOf('('); open >= 0; open = text.IndexOf('(', open + 1))
        {
            var starts = ArgumentsAfter(text, open);
            foreach (var signature in LedgerSignatures.Of(LedgerSignatures.Callee(text, open)))
            {
                if (signature.Parameters.Count != starts.Count - 1) continue;
                for (var i = 0; i < signature.Parameters.Count; i++)
                {
                    var label = signature.Parameters[i].Label;
                    var name = label.Substring(label.LastIndexOf(' ') + 1);
                    var at = starts[i];
                    while (at < text.Length && text[at] == ' ') at++;
                    var argument = text.Substring(at, Math.Max(0, starts[i + 1] - 1 - at));
                    if (argument.Length == 0 || argument.StartsWith(name, StringComparison.Ordinal)) continue;
                    hints.Add(new CodeInlayHint(new CodePosition(line, at), name + ":", CodeInlayHintKind.Parameter) { SpaceAfter = true });
                }
                break;
            }
        }
    }

    /// <summary>Where each argument of the call that opens at <paramref name="open"/> starts, and last the column after the
    /// parenthesis that closes it, or after the end of a line that never does.</summary>
    private static List<int> ArgumentsAfter(string text, int open)
    {
        var starts = new List<int> { open + 1 };
        var depth = 0;
        for (var i = open + 1; i < text.Length; i++)
        {
            if (text[i] == '(') depth++;
            else if (text[i] == ',' && depth == 0) starts.Add(i + 1);
            else if (text[i] == ')')
            {
                if (depth == 0)
                {
                    starts.Add(i + 1);
                    return starts;
                }
                depth--;
            }
        }
        starts.Add(text.Length + 1);
        return starts;
    }

    private static void Types(string text, int line, List<CodeInlayHint> hints)
    {
        var assigned = text.IndexOf(" = ", StringComparison.Ordinal);
        if (assigned < 0) return;
        var value = text.Substring(assigned + 3).Trim();
        var words = text.Substring(0, assigned).Trim().Split(' ');
        if (words.Length == 2 && words[0] == "var" && TypeOf(value) is { } type)
            hints.Add(new CodeInlayHint(new CodePosition(line, assigned), ": " + type));
        // private readonly List<decimal> _amounts = new();
        if (value.StartsWith("new()", StringComparison.Ordinal) && words.Length > 2)
            hints.Add(new CodeInlayHint(new CodePosition(line, assigned + 6), words[words.Length - 2]) { SpaceBefore = true });
    }

    private static string? TypeOf(string value)
    {
        if (value.StartsWith('"')) return "string";
        if (value.EndsWith(".Sum();", StringComparison.Ordinal) || value.EndsWith("m;", StringComparison.Ordinal)) return "decimal";
        if (value.StartsWith("new ", StringComparison.Ordinal))
        {
            var open = value.IndexOf('(');
            return open > 4 ? value.Substring(4, open - 4) : null;
        }
        return value.Length > 0 && char.IsAsciiDigit(value[0]) ? "int" : null;
    }
}
