namespace eQuantic.UI.Code;

/// <summary>What a document of Markdown folds by: a heading, down to the next one of its level or of a higher one, and a fence.</summary>
internal sealed class MarkdownFoldProvider : ICodeFoldProvider
{
    public Task<IReadOnlyList<CodeFold>> FoldsAsync(CodeDocument document, CancellationToken cancellation) => Task.FromResult(FoldsOf(document));

    private static IReadOnlyList<CodeFold> FoldsOf(CodeDocument document)
    {
        var folds = new List<CodeFold>();
        var headings = new List<(int Line, int Level)>();
        var state = 0;
        var fence = 0;
        var said = 0;
        for (var line = 0; line < document.LineCount; line++)
        {
            var text = document.Line(line);
            var before = state;
            state = MarkdownLanguage.After(text, state);
            if (MarkdownLanguage.IsFence(state) && !MarkdownLanguage.IsFence(before)) fence = line;
            if (MarkdownLanguage.IsFence(before) && !MarkdownLanguage.IsFence(state)) folds.Add(new CodeFold(fence, line));
            // A line under a heading of a script in a fence is no heading's.
            var level = before <= 1 && state == 1 ? MarkdownLanguage.HeadingOf(text) : 0;
            if (level > 0) Close(level);
            if (text.Trim().Length > 0) said = line;
            if (level > 0) headings.Add((line, level));
        }
        Close(1);
        return folds;

        void Close(int level)
        {
            while (headings.Count > 0 && headings[^1].Level >= level)
            {
                if (said > headings[^1].Line) folds.Add(new CodeFold(headings[^1].Line, said));
                headings.RemoveAt(headings.Count - 1);
            }
        }
    }
}
