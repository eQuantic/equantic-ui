using Microsoft.CodeAnalysis.Text;

namespace eQuantic.UI.Code.CSharp;

/// <summary>What an editor's document and Roslyn's text say of each other.</summary>
internal static class DocumentChange
{
    /// <summary>
    /// <paramref name="text"/>, which is <paramref name="before"/>'s, made <paramref name="after"/>'s by one change: the lines
    /// between the first that differs and the last. Two documents an edit apart share the lines it left alone, so finding them
    /// compares references, and Roslyn parses again what is near the change and nothing else.
    /// </summary>
    public static SourceText Apply(SourceText text, CodeDocument before, CodeDocument after)
    {
        if (ReferenceEquals(before, after)) return text;
        var (was, now) = (before.Lines, after.Lines);
        // One line at least is replaced on each side, so the break between two lines is never half of the change.
        var most = Math.Min(was.Count, now.Count) - 1;
        var first = 0;
        while (first < most && was[first] == now[first]) first++;
        var last = 0;
        while (last < most - first && was[was.Count - 1 - last] == now[now.Count - 1 - last]) last++;

        var end = was.Count - 1 - last;
        var span = TextSpan.FromBounds(before.OffsetOf(new CodePosition(first, 0)), before.OffsetOf(new CodePosition(end, was[end].Length)));
        return text.WithChanges(new TextChange(span, string.Join("\n", now.Skip(first).Take(now.Count - last - first))));
    }

    /// <summary>The place in <paramref name="document"/> of <paramref name="span"/>, a stretch of its text.</summary>
    public static CodeRange RangeOf(CodeDocument document, TextSpan span) =>
        new(document.PositionOf(span.Start), document.PositionOf(span.End));

    /// <summary>Where Roslyn is asked what stands at <paramref name="position"/>: there, or on the word it is right after. A caret at
    /// the end of a name is on the name, and Roslyn would answer for the dot, the operator or the bracket after it.</summary>
    public static int Touched(CodeDocument document, CodePosition position)
    {
        position = document.Clamp(position);
        var at = document.OffsetOf(position);
        return position.Column > 0 && CodeDocument.IsWordChar(document.Line(position.Line)[position.Column - 1]) ? at - 1 : at;
    }
}
