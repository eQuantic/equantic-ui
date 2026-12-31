using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>No language at all: one plain span per line. The fallback, and the honest answer for
/// a log, a licence or a paste from somewhere unknown.</summary>
public sealed class PlainTextLanguage : ICodeLanguage
{
    private static readonly CodeLanguageRules Prose = new() { ColoredBrackets = [] };

    public string Name => "Text";

    /// <summary>A bracket in prose nests nothing, and one alone, as in a list's <c>a)</c>, is no mistake.</summary>
    public CodeLanguageRules Rules => Prose;

    public CodeState Tokenize(string line, CodeState state, List<CodeToken> into)
    {
        if (line.Length > 0) into.Add(new CodeToken(0, line.Length, CodeTokenKind.Plain));
        return 0;
    }
}
