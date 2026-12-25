using System.Runtime.CompilerServices;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// The whole text a code editor's controller answered last, and which spans of it no row draws (#2262): a shell's reader
/// asks for them every frame, and only an edit, which is another document, or what is folded changes the answer. One text
/// is kept for each controller and none for a document, since the history holds many documents and would hold every version
/// of a file twice.
/// <para>
/// It is kept here and not in the controller, whose fields cross to the browser, where nothing asks for it.
/// </para>
/// </summary>
[ServerOnly]
internal sealed class CodeEditorWholeText
{
    private static readonly ConditionalWeakTable<CodeEditorController, CodeEditorWholeText> Kept = [];

    private CodeDocument? _document;
    private CodeRows? _rows;
    private string _text = "";
    private IReadOnlyList<Range>? _hidden;

    /// <summary>The text of the document <paramref name="controller"/> holds, joined once for each document, and the spans
    /// of it its grid draws on no row, found once for each view of it.</summary>
    public static (string Text, IReadOnlyList<Range>? Hidden) Of(CodeEditorController controller)
    {
        var kept = Kept.GetOrCreateValue(controller);
        var (document, rows) = (controller.Document, controller.Grid.Rows);
        var edited = !ReferenceEquals(kept._document, document);
        if (edited) (kept._document, kept._text) = (document, document.Text);
        if (edited || !ReferenceEquals(kept._rows, rows))
            (kept._rows, kept._hidden) = (rows, rows is null ? null : HiddenIn(document, rows));
        return (kept._text, kept._hidden);
    }

    /// <summary>The spans of the document's text whose lines <paramref name="rows"/> draws on no row, each with the break
    /// after it, or null when every line is drawn.</summary>
    private static List<Range>? HiddenIn(CodeDocument document, CodeRows rows)
    {
        List<Range>? hidden = null;
        var (offset, from) = (0, -1);
        for (var line = 0; line < document.LineCount; line++)
        {
            // A line past the rows' own count is one they have not been asked of yet, and not a hidden one.
            var hides = line < rows.LineCount && !rows.IsVisible(line);
            if (hides && from < 0) from = offset;
            else if (!hides && from >= 0)
            {
                (hidden ??= []).Add(from..offset);
                from = -1;
            }
            offset += document.Line(line).Length + 1;
        }
        // Hidden down to the last line, which no break ends: the one before them goes instead.
        if (from >= 0) (hidden ??= []).Add(Math.Max(0, from - 1)..(offset - 1));
        return hidden;
    }
}
