using System.Text;

namespace eQuantic.UI.Code;

/// <summary>
/// A formatter's edits made as small as what they change (#1122). Most answer the whole text formatted again, and one edit
/// over a whole text has no caret to keep: every one of them would go to its end.
/// <para>
/// What a formatter changes is the blanks and the line breaks, so a text that says the same without them is walked once,
/// beside the other, and each stretch of blanks that differs is an edit: a brace taken up to the line before it included,
/// at the cost of the text's length and no search. Where a formatter writes more than blanks (its imports in order, a comma
/// added), the lines that say the same without their blanks are matched first, and the words that differ in the rest are
/// what is written. What the edits write together is what the answer wrote, exactly.
/// </para>
/// <para>
/// Lines that say something else by the thousands, scattered through a text, are more than the comparison searches
/// (<see cref="CodeDiffer"/>), and are written as one: a caret among them goes to their end, as it does in VS Code past
/// the size it compares.
/// </para>
/// </summary>
internal static class CodeNarrowing
{
    /// <summary><paramref name="edits"/>, in the order of <paramref name="document"/> and none over another, as the edits
    /// that write only what differs.</summary>
    internal static IReadOnlyList<CodeTextEdit> Of(IReadOnlyList<CodeTextEdit> edits, CodeDocument document)
    {
        var narrowed = new List<CodeTextEdit>();
        foreach (var edit in edits)
        {
            var from = document.TextIn(edit.Range);
            // As the document breaks its lines.
            var written = CodeDocument.FromText(edit.Text);
            var to = written.Text;
            if (from == to) continue;
            // What is only written, or only taken out, is as small as it gets.
            if (from.Length == 0 || to.Length == 0) narrowed.Add(edit);
            else if (Said(from) == Said(to)) Blanks(edit.Range.Start, from, to, narrowed);
            else Lines(edit.Range.Start, CodeDocument.FromText(from), written, narrowed);
        }
        return narrowed;
    }

    /// <summary><paramref name="text"/> without its blanks and its line breaks.</summary>
    private static string Said(string text)
    {
        var said = new StringBuilder();
        var from = 0;
        for (var i = 0; i <= text.Length; i++)
        {
            if (i < text.Length && !char.IsWhiteSpace(text[i])) continue;
            if (i > from) said.Append(text.Substring(from, i - from));
            from = i + 1;
        }
        return said.ToString();
    }

    /// <summary>
    /// Adds to <paramref name="edits"/> what makes <paramref name="from"/>, which starts at <paramref name="at"/>,
    /// <paramref name="to"/>, where the two say the same but for their blanks: an edit for each stretch of blanks that
    /// differs, without what its ends share.
    /// </summary>
    private static void Blanks(CodePosition at, string from, string to, List<CodeTextEdit> edits)
    {
        var line = at.Line;
        // Where the line begins, so a position's column is its index less this.
        var began = -at.Column;
        var i = 0;
        var j = 0;
        while (i < from.Length || j < to.Length)
        {
            var past = i;
            while (past < from.Length && char.IsWhiteSpace(from[past])) past++;
            var toPast = j;
            while (toPast < to.Length && char.IsWhiteSpace(to[toPast])) toPast++;
            // What both begin with, and then what both end with.
            while (i < past && j < toPast && from[i] == to[j])
            {
                if (from[i] == '\n')
                {
                    line++;
                    began = i + 1;
                }
                i++;
                j++;
            }
            var end = past;
            var toEnd = toPast;
            while (end > i && toEnd > j && from[end - 1] == to[toEnd - 1])
            {
                end--;
                toEnd--;
            }
            var start = new CodePosition(line, i - began);
            var differs = end > i || toEnd > j;
            var text = differs ? to.Substring(j, toEnd - j) : "";
            for (; i < past; i++)
            {
                if (i == end && differs) edits.Add(new CodeTextEdit(new CodeRange(start, new CodePosition(line, i - began)), text));
                if (from[i] != '\n') continue;
                line++;
                began = i + 1;
            }
            if (end == past && differs) edits.Add(new CodeTextEdit(new CodeRange(start, new CodePosition(line, i - began)), text));
            // The two say the same from here to the next blank of either.
            j = toPast;
            while (i < from.Length && j < to.Length && !char.IsWhiteSpace(from[i]) && !char.IsWhiteSpace(to[j]))
            {
                i++;
                j++;
            }
        }
    }

    /// <summary>Adds to <paramref name="edits"/> what makes <paramref name="from"/>, which starts at
    /// <paramref name="origin"/> of its document, <paramref name="to"/>, by its lines.</summary>
    private static void Lines(CodePosition origin, CodeDocument from, CodeDocument to, List<CodeTextEdit> edits)
    {
        var line = 0;
        var became = 0;
        foreach (var region in CodeDiffer.Regions(EachSaid(from.Lines), EachSaid(to.Lines)))
        {
            for (; line < region.OriginalStart; line++, became++)
                Blanks(At(origin, new CodePosition(line, 0)), from.Line(line), to.Line(became), edits);
            Rewrite(origin, region, from, to, edits);
            line = region.OriginalStart + region.OriginalCount;
            became = region.ModifiedStart + region.ModifiedCount;
        }
        for (; line < from.LineCount; line++, became++)
            Blanks(At(origin, new CodePosition(line, 0)), from.Line(line), to.Line(became), edits);
    }

    /// <summary>Lines that became others: the words that differ, or the lines whole where one side has none, or where they
    /// are too many to compare word by word.</summary>
    private static void Rewrite(CodePosition origin, CodeLineChange region, CodeDocument from, CodeDocument to,
        List<CodeTextEdit> edits)
    {
        void Add(CodeRange range, string text) =>
            edits.Add(new CodeTextEdit(new CodeRange(At(origin, range.Start), At(origin, range.End)), text));

        var first = region.OriginalStart;
        var past = first + region.OriginalCount;
        var words = CodeDiffer.InnerChanges(from.Lines, first, region.OriginalCount, to.Lines, region.ModifiedStart, region.ModifiedCount);
        if (words.Count > 0)
        {
            foreach (var word in words) Add(word.Original, to.TextIn(word.Modified));
            return;
        }
        // The lines with the break after them, or with the one before them where they are the last.
        var written = new List<string>();
        for (var i = 0; i < region.ModifiedCount; i++) written.Add(to.Line(region.ModifiedStart + i));
        var text = string.Join("\n", written);
        if (past < from.LineCount)
            Add(new CodeRange(new CodePosition(first, 0), new CodePosition(past, 0)), written.Count == 0 ? "" : text + "\n");
        else if (first > 0)
            Add(new CodeRange(new CodePosition(first - 1, from.Line(first - 1).Length), from.End), written.Count == 0 ? "" : "\n" + text);
        else Add(new CodeRange(CodePosition.Start, from.End), text);
    }

    private static CodePosition At(CodePosition origin, CodePosition position) =>
        new(origin.Line + position.Line, position.Line == 0 ? origin.Column + position.Column : position.Column);

    private static List<string> EachSaid(IReadOnlyList<string> lines)
    {
        var said = new List<string>(lines.Count);
        foreach (var line in lines) said.Add(Said(line));
        return said;
    }
}
