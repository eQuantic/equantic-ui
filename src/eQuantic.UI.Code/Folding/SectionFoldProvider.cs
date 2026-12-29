using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>Folds of a file of settings: a section, from the line that names it to the last one that says something before the next
/// one, and where its language indents, what is indented too.</summary>
internal sealed class SectionFoldProvider(ICodeLanguage language, bool indents) : ICodeFoldProvider
{
    public Task<IReadOnlyList<CodeFold>> FoldsAsync(CodeDocument document, CancellationToken cancellation)
    {
        var folds = new List<CodeFold>();
        var sections = new HashSet<int>();
        var state = CodeState.Start;
        var section = -1;
        var last = -1;
        for (var line = 0; line < document.LineCount; line++)
        {
            var tokens = new List<CodeToken>();
            state = language.Tokenize(document.Line(line), state, tokens);
            if (tokens.Count == 0) continue;
            if (tokens[0].Kind == CodeTokenKind.Heading)
            {
                if (section >= 0 && last > section) folds.Add(new CodeFold(section, last));
                section = line;
                sections.Add(line);
            }
            last = line;
        }
        if (section >= 0 && last > section) folds.Add(new CodeFold(section, last));
        if (indents) folds.AddRange(IndentationFoldProvider.FoldsOf(document, language.Rules.IndentWidth, false).Where(fold => !sections.Contains(fold.StartLine)));
        return Task.FromResult<IReadOnlyList<CodeFold>>(folds);
    }
}
