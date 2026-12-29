namespace eQuantic.UI.Code;

/// <summary>
/// Folds derived from indentation alone, as VS Code's indentation strategy derives them: a line that is followed by
/// more-indented lines opens a region that ends at the last of them, before the indentation comes back. No parser,
/// no language knowledge, and right often enough to be the default.
/// </summary>
public sealed class IndentationFoldProvider : ICodeFoldProvider
{
    private readonly int _tabSize;
    private readonly bool _items;

    /// <param name="tabSize">How many columns a tab stands for, the editor's <see cref="CodeLanguageRules.IndentWidth"/>:
    /// an indentation is measured in the columns it is drawn across, as VS Code measures it with its tab size, so a
    /// line indented with a tab and one indented with as many spaces stand at the same depth.</param>
    /// <param name="items">Whether the item of a list, <c>- name</c>, is deeper than a line at its own column that is none, as in
    /// YAML, where a list may stand right under its key.</param>
    public IndentationFoldProvider(int tabSize = 4, bool items = false)
    {
        _tabSize = tabSize;
        _items = items;
    }

    public Task<IReadOnlyList<CodeFold>> FoldsAsync(CodeDocument document, CancellationToken cancellation) =>
        Task.FromResult(FoldsOf(document, _tabSize, _items));

    /// <summary>How deep <paramref name="line"/> is: twice the columns its indentation is drawn across, a tab to its stop, and one more
    /// for an item of a list.</summary>
    private static int DepthOf(CodeDocument document, int line, int tabSize, bool items)
    {
        var indent = document.IndentOf(line);
        var text = document.Line(line);
        var item = items && text[indent.Length] == '-' && (indent.Length + 1 == text.Length || char.IsWhiteSpace(text[indent.Length + 1]));
        return CodeLineCells.WidthOf(indent, tabSize) * 2 + (item ? 1 : 0);
    }

    /// <summary>The regions of <paramref name="document"/>, at once.</summary>
    internal static IReadOnlyList<CodeFold> FoldsOf(CodeDocument document, int tabSize, bool items)
    {
        var folds = new List<CodeFold>();
        for (var line = 0; line < document.LineCount - 1; line++)
        {
            var text = document.Line(line);
            if (text.Trim().Length == 0) continue;

            var indent = DepthOf(document, line, tabSize, items);
            var last = line;
            for (var next = line + 1; next < document.LineCount; next++)
            {
                var candidate = document.Line(next);
                if (candidate.Trim().Length == 0) continue;          // blanks belong to the region
                if (DepthOf(document, next, tabSize, items) <= indent) break;
                last = next;
            }
            if (last > line) folds.Add(new CodeFold(line, last));
        }
        return folds;
    }
}
