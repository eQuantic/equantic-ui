using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>The colours a line was last handed out with, and the lists they were laid from: the grammar's, what a language
/// service said of its names and its brackets.</summary>
internal sealed class CodeLaidLine(IReadOnlyList<CodeToken> grammar, IReadOnlyList<CodeToken> names,
    IReadOnlyList<CodeToken> brackets, IReadOnlyList<CodeToken> tokens)
{
    internal IReadOnlyList<CodeToken> Tokens { get; } = tokens;

    /// <summary>Whether it was laid from these very lists, none of which changes once it was handed out.</summary>
    internal bool IsOf(IReadOnlyList<CodeToken> fromGrammar, IReadOnlyList<CodeToken> fromNames, IReadOnlyList<CodeToken> fromBrackets) =>
        grammar == fromGrammar && names == fromNames && brackets == fromBrackets;
}
