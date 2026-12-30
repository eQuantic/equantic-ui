using Microsoft.CodeAnalysis.Text;

namespace eQuantic.UI.Code.CSharp;

/// <summary>What an editor's document and Roslyn's text say of each other.</summary>
internal static class DocumentChange
{
    /// <summary>
    /// <paramref name="text"/>, which is <paramref name="before"/>'s, made <paramref name="after"/>'s by one change (<see cref="CodeLinesChange"/>), so
    /// Roslyn parses again what is near it and nothing else.
    /// </summary>
    public static SourceText Apply(SourceText text, CodeDocument before, CodeDocument after)
    {
        if (ReferenceEquals(before, after)) return text;
        var change = CodeLinesChange.Between(before, after);
        var end = change.From + change.Removed - 1;
        var span = TextSpan.FromBounds(before.OffsetOf(new CodePosition(change.From, 0)), before.OffsetOf(new CodePosition(end, before.Line(end).Length)));
        return text.WithChanges(new TextChange(span, string.Join("\n", change.Lines)));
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
