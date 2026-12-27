using eQuantic.UI.Code;

namespace DefaultUIDashboard.Screens;

/// <summary>
/// The code screen's formatter, for ⇧⌥F and ⌘K ⌘F: each line indented by the braces around it, and nothing after its
/// last character. What stands inside a block comment keeps the shape it was given. An app hands its real one the same
/// way (a language server, Roslyn, a command line tool), and one that answers the whole text again is as good: the editor
/// writes only what differs.
/// </summary>
public sealed class LedgerFormat : ICodeFormattingProvider
{
    public Task<IReadOnlyList<CodeTextEdit>?> FormatAsync(CodeFormattingRequest request, CancellationToken cancellation)
    {
        var document = request.Document;
        var first = request.Range is { } from ? from.Start.Line : 0;
        var last = request.Range is { } to ? to.End.Line : document.LineCount - 1;
        var edits = new List<CodeTextEdit>();
        var depth = 0;
        var commented = false;
        for (var line = 0; line <= last; line++)
        {
            var written = document.Line(line);
            var text = written.Trim();
            var inside = commented;
            if (text.Contains("/*", StringComparison.Ordinal)) commented = true;
            if (text.Contains("*/", StringComparison.Ordinal)) commented = false;
            if (inside) continue;
            if (text.StartsWith('}')) depth = Math.Max(0, depth - 1);
            var indent = request.InsertSpaces ? new string(' ', depth * request.IndentWidth) : new string('\t', depth);
            if (text.EndsWith('{')) depth++;
            if (line < first) continue;
            var formatted = text.Length == 0 ? "" : indent + text;
            if (formatted != written)
                edits.Add(new CodeTextEdit(new CodeRange(new CodePosition(line, 0), new CodePosition(line, written.Length)), formatted));
        }
        return Task.FromResult<IReadOnlyList<CodeTextEdit>?>(edits);
    }
}
