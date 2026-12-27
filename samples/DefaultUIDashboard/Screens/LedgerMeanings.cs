using eQuantic.UI.Code;
using eQuantic.UI.Primitives;

namespace DefaultUIDashboard.Screens;

/// <summary>
/// What the names of the code screen's file are, for the editor to colour what its grammar cannot tell apart: the
/// properties and fields <see cref="LedgerSymbols"/> declares, which the grammar takes for types by their capital, its
/// methods, and the parameters of a member inside that member alone. A language server answers the same question for a
/// real app, as LSP's <c>textDocument/semanticTokens</c>.
/// </summary>
public sealed class LedgerMeanings : ICodeSemanticTokenProvider
{
    private readonly LedgerSymbols _symbols;

    public LedgerMeanings(LedgerSymbols symbols) => _symbols = symbols;

    public async Task<IReadOnlyList<CodeSemanticToken>?> TokensAsync(CodeDocument document, CancellationToken cancellation)
    {
        var members = new Dictionary<string, CodeTokenKind>();
        foreach (var symbol in await _symbols.SymbolsAsync(document, cancellation))
            foreach (var member in symbol.Children)
                if (member.Kind != CodeSymbolKind.Constructor)
                    members[member.Name] = member.Kind == CodeSymbolKind.Method ? CodeTokenKind.Function : CodeTokenKind.Property;

        var found = new List<CodeSemanticToken>();
        var parameters = new List<string>();
        var comment = false;
        for (var line = 0; line < document.LineCount; line++)
        {
            var text = document.Line(line);
            var trimmed = text.Trim();
            if (trimmed.StartsWith("/*", StringComparison.Ordinal)) comment = true;
            if (!comment && !trimmed.StartsWith("//", StringComparison.Ordinal))
            {
                if (trimmed.StartsWith("public ", StringComparison.Ordinal)) parameters = ParametersOf(trimmed);
                Names(text, line, members, parameters, found);
            }
            if (trimmed.EndsWith("*/", StringComparison.Ordinal)) comment = false;
        }
        return found;
    }

    /// <summary>The names a member's declaration gives its parameters: the last word before each comma, and before the
    /// parenthesis that ends them.</summary>
    private static List<string> ParametersOf(string declaration)
    {
        var names = new List<string>();
        var open = declaration.IndexOf('(');
        var close = declaration.IndexOf(')');
        if (open < 0 || close < open) return names;
        foreach (var parameter in declaration.Substring(open + 1, close - open - 1).Split(','))
        {
            var words = parameter.Trim().Split(' ');
            if (words.Length > 1) names.Add(words[words.Length - 1]);
        }
        return names;
    }

    private static void Names(string text, int line, Dictionary<string, CodeTokenKind> members, List<string> parameters,
        List<CodeSemanticToken> found)
    {
        var at = 0;
        while (at < text.Length)
        {
            if (!IsName(text[at]))
            {
                at++;
                continue;
            }
            var start = at;
            while (at < text.Length && IsName(text[at])) at++;
            var name = text.Substring(start, at - start);
            var range = new CodeRange(new CodePosition(line, start), new CodePosition(line, at));
            if (parameters.Contains(name)) found.Add(new CodeSemanticToken(range, CodeTokenKind.Parameter));
            else if (members.TryGetValue(name, out var kind)) found.Add(new CodeSemanticToken(range, kind));
        }
    }

    private static bool IsName(char c) => char.IsLetterOrDigit(c) || c == '_';
}
