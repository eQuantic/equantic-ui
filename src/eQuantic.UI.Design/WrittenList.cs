using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace eQuantic.UI.Design;

/// <summary>
/// A separated list as the file writes it, <c>[ … ]</c> or <c>{ … }</c>, and the edits that take an element out of it,
/// put one in, or change its order.
/// <para>
/// A comment goes with the element it describes: the lines directly above the element, a comment beside it, and the one
/// that ends its line (#2831). C#'s own tree says otherwise. The comment that ends a line hangs from the comma before the
/// next element, and the one above an element from that element's first token, so an edit measured between two elements
/// takes the comment of one and leaves the comment of the other.
/// </para>
/// <para>
/// What could describe something else stays where it is. A comment set apart by a blank line heads what follows it, one
/// above or at the end of a line that several elements share is the line's, and one beside the opening bracket is the
/// list's. A directive is never taken.
/// </para>
/// </summary>
internal sealed class WrittenList
{
    private readonly SourceText _source;
    private readonly SyntaxNode[] _elements;
    private readonly SyntaxToken[] _separators;
    private readonly SyntaxToken _open;
    private readonly SyntaxToken _close;

    public WrittenList(SourceText source, CollectionExpressionSyntax list)
        : this(source, list.Elements.GetWithSeparators(), list.OpenBracketToken, list.CloseBracketToken) { }

    public WrittenList(SourceText source, InitializerExpressionSyntax initializer)
        : this(source, initializer.Expressions.GetWithSeparators(), initializer.OpenBraceToken, initializer.CloseBraceToken) { }

    private WrittenList(SourceText source, SyntaxNodeOrTokenList entries, SyntaxToken open, SyntaxToken close)
    {
        _source = source;
        _elements = entries.Where(entry => entry.IsNode).Select(entry => entry.AsNode()!).ToArray();
        _separators = entries.Where(entry => entry.IsToken).Select(entry => entry.AsToken()).ToArray();
        _open = open;
        _close = close;
    }

    /// <summary>
    /// The element at <paramref name="index"/> with the comments that go with it, written at the depth of
    /// <paramref name="into"/>.
    /// </summary>
    public WrittenElement Take(int index, WrittenList into, int at)
    {
        var element = _elements[index];
        var was = Indentation(element.SpanStart);
        var above = TextSpan.FromBounds(Start(index), element.SpanStart);
        var tail = OwnTail(index);

        WrittenElement At(string now) => new(
            WrittenElement.Reindented(_source, element, above, was, now),
            WrittenElement.Reindented(_source, element, element.Span, was, now),
            WrittenElement.Reindented(_source, element, TextSpan.FromBounds(element.Span.End, BodyEnd(index)), was, now),
            tail is { } span ? _source.ToString(span) : "");

        var plain = At(into.IndentationOfElements);
        return plain.TakesLines ? At(into.LineIndentationAt(at)) : plain;
    }

    /// <summary>
    /// What takes an element out: itself, its comments and ONE separator, the comma after it or, when it is the last and
    /// has none, the comma before it. The space around it closes to what stood on one of its sides.
    /// </summary>
    public IReadOnlyList<TextChange> Without(int index)
    {
        var separator = index < _separators.Length ? _separators[index]
            : index > 0 ? _separators[index - 1]
            : default(SyntaxToken?);

        var own = TextSpan.FromBounds(Start(index), BodyEnd(index));
        var changes = new List<TextChange>();
        var pieces = new List<TextSpan> { own };
        if (separator is { } comma) pieces.Add(comma.Span);
        if (OwnTail(index) is { } tail) pieces.Add(tail);

        // Pieces with nothing but space between them are one. A separator that stays apart has a comment between it and
        // the element that is not the element's, and goes alone.
        var joined = own;
        foreach (var piece in pieces.Skip(1).OrderBy(piece => piece.Start < own.Start ? own.Start - piece.End : piece.Start - own.End))
        {
            var between = piece.Start < joined.Start
                ? TextSpan.FromBounds(piece.End, joined.Start)
                : TextSpan.FromBounds(joined.End, piece.Start);
            if (string.IsNullOrWhiteSpace(_source.ToString(between)))
                joined = TextSpan.FromBounds(Math.Min(joined.Start, piece.Start), Math.Max(joined.End, piece.End));
            else
                changes.Add(new TextChange(piece, ""));
        }

        changes.Add(Closed(joined));
        return changes.OrderBy(change => change.Span.Start).ToArray();
    }

    /// <summary>
    /// What puts an element at a gap of the list, 0 being before the first element, and where the element itself begins
    /// in the text that writes it. Each element that was there keeps its comments.
    /// </summary>
    public (TextChange Change, int Offset) With(int index, WrittenElement element)
    {
        var gap = Math.Clamp(index, 0, _elements.Length);
        var (above, body, tail) = (element.Above, element.Body, element.Tail);

        if (_elements.Length == 0)
        {
            var from = LineEnd(_open);
            if (from == _open.Span.End && !element.TakesLines) return (new TextChange(new TextSpan(from, 0), body), 0);

            var opened = Break + LineIndentationAt(0);
            return Written(TextSpan.FromBounds(from, OnThisLine(from)), opened + above, body, tail + LineBreakAt(from, 0));
        }

        // A list written on ONE line stays on one line. `columns: [Flex(), Fixed(120)]` is how a Grid is written and how
        // it reads, and breaking it across lines to add a track would reformat the author's file to make room for a tool.
        // Only a comment that needs a line of its own breaks it.
        if (OneLine && !element.TakesLines)
        {
            return gap == _elements.Length
                ? Written(new TextSpan(BodyEnd(gap - 1), 0), ", " + above, body, "")
                : Written(new TextSpan(Start(gap, all: true), 0), above, body, ", ");
        }

        var indent = LineIndentationAt(gap);
        if (gap < _elements.Length)
        {
            var at = Start(gap, all: true);
            if (IsFirstOnItsLine(at) || !element.TakesLines)
                return Written(new TextSpan(at, 0), above, body, "," + tail + Break + indent);

            return Written(TextSpan.FromBounds(SpaceBefore(at), at), Break + indent + above, body, "," + tail + Break + indent);
        }

        // After the last, and after whatever ends its line. A list whose last element has a comma keeps that habit.
        var last = _elements.Length - 1;
        var end = LastOnTheLine(last);
        var closing = tail.Length > 0 || OneLine ? LineBreakAt(end, gap) : "";
        if (last < _separators.Length)
        {
            var span = closing.Length > 0 ? TextSpan.FromBounds(end, OnThisLine(end)) : new TextSpan(end, 0);
            return Written(span, Break + indent + above, body, "," + tail + closing);
        }

        var kept = _source.ToString(TextSpan.FromBounds(BodyEnd(last), end));
        return Written(
            TextSpan.FromBounds(BodyEnd(last), closing.Length > 0 ? OnThisLine(end) : end),
            "," + kept + Break + indent + above, body, tail + closing);
    }

    /// <summary>
    /// What moves an element within the list, and where it begins in the text that writes it.
    /// <para>
    /// The elements between the two places shift by one and the moved one takes the far end, each with its comments. What
    /// separates two places, the comma, the line break, a comment that is nobody's, is written back where it was, so the
    /// list keeps the shape the author gave it.
    /// </para>
    /// </summary>
    public (TextChange Change, int Offset) Reordered(int from, int to)
    {
        var first = Math.Min(from, to);
        var last = Math.Max(from, to);
        var order = Enumerable.Range(first, last - first + 1).Where(index => index != from).ToList();
        order.Insert(from < to ? order.Count : 0, from);

        // Where several elements share a line, no line is one element's, so the comments keep to the places.
        var shared = Enumerable.Range(first, last - first + 1)
            .Any(index => SharesLineWithPrevious(index) || SharesLineWithNext(index));

        int StartOf(int index) => shared ? _elements[index].SpanStart : Start(index);
        TextSpan? TailOf(int index) => shared ? null : OwnTail(index);

        var start = StartOf(first);
        var end = shared ? BodyEnd(last) : LastOnTheLine(last);
        var written = new StringBuilder();
        var offset = 0;

        for (var slot = first; slot <= last; slot++)
        {
            var element = order[slot - first];
            var above = _source.ToString(TextSpan.FromBounds(StartOf(element), _elements[element].SpanStart));
            if (slot == first && above.Contains('\n') && !IsFirstOnItsLine(start))
                written.Append(Break).Append(LineIndentationAt(slot));

            written.Append(above);
            if (element == from) offset = written.Length;
            written.Append(_source.ToString(TextSpan.FromBounds(_elements[element].SpanStart, BodyEnd(element))));

            // The place's own text, with the comment that ended its line exchanged for the one that comes with the element.
            var next = slot < last ? StartOf(slot + 1) : end;
            var after = BodyEnd(slot);
            var leaves = TailOf(slot) ?? new TextSpan(
                slot < _separators.Length && Line(_separators[slot].SpanStart) == Line(after) && !shared
                    ? _separators[slot].Span.End
                    : after, 0);
            var arrives = TailOf(element) is { } tail ? _source.ToString(tail) : "";

            written.Append(_source.ToString(TextSpan.FromBounds(after, leaves.Start))).Append(arrives);

            // A comment that ends its line has to end this one too, whatever the place had after it.
            var breaks = arrives.Length > 0 ? LineBreakAt(leaves.End, slot + 1) : "";
            var rest = _source.ToString(TextSpan.FromBounds(leaves.End, next));
            written.Append(breaks).Append(breaks.Length > 0 ? rest.TrimStart() : rest);
            if (slot == last && breaks.Length > 0) end = OnThisLine(end);
        }

        return (new TextChange(TextSpan.FromBounds(start, end), written.ToString()), offset);
    }

    // ---- what goes with an element -----------------------------------------------------------------------------------

    /// <summary>
    /// Where an element begins, the comments before it included: the lines directly above, and what is written beside it
    /// after the comma. The lines above a line that other elements share are not its own, and are counted only for
    /// <paramref name="all"/>, which asks what a new element has to be put before.
    /// </summary>
    private int Start(int index, bool all = false)
    {
        var token = First(_elements[index]);
        var start = token.SpanStart;
        var before = SharesLineWithSeparator(index)
            ? _separators[index - 1].TrailingTrivia.Concat(token.LeadingTrivia)
            : token.LeadingTrivia;

        foreach (var trivia in before.Reverse())
        {
            if (IsSpace(trivia)) continue;
            if (!IsComment(trivia)) break;

            var comment = Text(trivia);
            var apart = Line(start) - Line(comment.End);
            if (apart > 1 || (apart == 1 && !all && SharesLineWithNext(index))) break;
            start = comment.Start;
        }

        return start;
    }

    /// <summary>Where an element ends, a comment written between it and its comma included.</summary>
    private int BodyEnd(int index)
    {
        var token = Last(_elements[index]);
        return EndsItsLine(token) || !token.TrailingTrivia.Any(IsComment)
            ? token.Span.End
            : token.TrailingTrivia.Last(IsComment).Span.End;
    }

    /// <summary>The comment that ends the element's line, when the element has the line to itself.</summary>
    private TextSpan? OwnTail(int index) => SharesLineWithPrevious(index) ? null : Tail(index);

    /// <summary>The comment that ends the line an element ends on, with the space before it: after the element, or after
    /// its comma.</summary>
    private TextSpan? Tail(int index)
    {
        SyntaxToken[] tokens = index < _separators.Length
            ? [Last(_elements[index]), _separators[index]]
            : [Last(_elements[index])];

        foreach (var token in tokens)
        {
            if (EndsItsLine(token) && token.TrailingTrivia.Any(IsComment))
                return TextSpan.FromBounds(token.Span.End, token.TrailingTrivia.Last(IsComment).Span.End);
        }
        return null;
    }

    /// <summary>The end of the last thing written on an element's line: itself, its comma or a comment.</summary>
    private int LastOnTheLine(int index)
    {
        var end = BodyEnd(index);
        if (index < _separators.Length) end = Math.Max(end, _separators[index].Span.End);
        return Tail(index) is { } tail ? Math.Max(end, tail.End) : end;
    }

    /// <summary>The end of a token, or of the comment that ends its line.</summary>
    private static int LineEnd(SyntaxToken token) =>
        EndsItsLine(token) && token.TrailingTrivia.Any(IsComment)
            ? token.TrailingTrivia.Last(IsComment).Span.End
            : token.Span.End;

    private bool SharesLineWithPrevious(int index) =>
        index > 0 && Line(_elements[index - 1].Span.End) == Line(_elements[index].SpanStart);

    private bool SharesLineWithNext(int index) =>
        index + 1 < _elements.Length && Line(_elements[index].Span.End) == Line(_elements[index + 1].SpanStart);

    /// <summary>Whether the comma before an element is on the element's own line, so that a comment between the two is
    /// beside the element.</summary>
    private bool SharesLineWithSeparator(int index) => index > 0 && !EndsItsLine(_separators[index - 1]);

    // ---- the space around it -----------------------------------------------------------------------------------------

    /// <summary>The span to take out, with the space on its two sides closed to one.</summary>
    private TextChange Closed(TextSpan span)
    {
        var start = SpaceBefore(span.Start);
        var end = span.End;
        while (end < _close.SpanStart && char.IsWhiteSpace(_source[end])) end++;

        var before = _source.ToString(TextSpan.FromBounds(start, span.Start));
        var after = _source.ToString(TextSpan.FromBounds(span.End, end));
        var opens = start == _open.Span.End;
        return new TextChange(TextSpan.FromBounds(start, end), Gap());

        string Gap()
        {
            if (end == _close.SpanStart)
                return after.Contains('\n') || !NeedsItsLineBreak(start) ? after : Break + Indentation(_open.SpanStart);

            var (above, below) = (before.Count(c => c == '\n'), after.Count(c => c == '\n'));
            if (above == 0 && below == 0) return opens || before.Length > after.Length ? before : after;
            if (above == 0) return after;
            if (below == 0) return before;

            // On lines of its own: the wider of the two breaks, so a blank line between two groups stays one, at the depth
            // of what follows.
            var kept = opens || above >= below ? before : after;
            return kept[..(kept.LastIndexOf('\n') + 1)] + after[(after.LastIndexOf('\n') + 1)..];
        }
    }

    /// <summary>Whether what ends at a position runs to the end of its line, as <c>//</c> and a directive do.</summary>
    private bool NeedsItsLineBreak(int position)
    {
        var trivia = _open.SyntaxTree!.GetRoot().FindTrivia(position - 1);
        return !trivia.IsKind(SyntaxKind.None) && !trivia.IsKind(SyntaxKind.MultiLineCommentTrivia);
    }

    /// <summary>The start of the space that ends at a position, never past the opening bracket.</summary>
    private int SpaceBefore(int position)
    {
        while (position > _open.Span.End && char.IsWhiteSpace(_source[position - 1])) position--;
        return position;
    }

    /// <summary>The end of the space that begins at a position, when something follows it on the same line, and the
    /// position itself when the line ends there.</summary>
    private int OnThisLine(int position)
    {
        var end = position;
        while (end < _source.Length && _source[end] is ' ' or '\t') end++;
        return end < _source.Length && _source[end] is '\r' or '\n' ? position : end;
    }

    /// <summary>The line break to write after a comment that ends its line, when something follows the position on the same
    /// one: at the depth of the element that comes next, or of the list where none does.</summary>
    private string LineBreakAt(int position, int next)
    {
        var rest = _source.ToString(TextSpan.FromBounds(position, _source.Lines.GetLineFromPosition(position).End));
        if (string.IsNullOrWhiteSpace(rest)) return "";
        return Break + (next < _elements.Length ? LineIndentationAt(next) : Indentation(_open.SpanStart));
    }

    private bool IsFirstOnItsLine(int position) =>
        string.IsNullOrWhiteSpace(_source.ToString(TextSpan.FromBounds(_source.Lines.GetLineFromPosition(position).Start, position)));

    private bool OneLine => Line(_open.SpanStart) == Line(_close.Span.End);

    /// <summary>The depth an element is written at in the list as it stands: the first one's, or the line the list opens on
    /// when it has none.</summary>
    private string IndentationOfElements =>
        _elements.Length == 0 ? Indentation(_open.SpanStart) : Indentation(_elements[0].SpanStart);

    /// <summary>The depth of a line of its own at a gap of the list: the nearest element's that begins a line, or one step
    /// in where none does.</summary>
    private string LineIndentationAt(int index)
    {
        var nearest = Enumerable.Range(0, _elements.Length)
            .Where(at => IsFirstOnItsLine(Start(at)))
            .OrderBy(at => Math.Abs(at - index))
            .Cast<int?>()
            .FirstOrDefault();
        if (nearest is { } element) return Indentation(_elements[element].SpanStart);

        var outer = Indentation(_open.SpanStart);
        return outer + (outer.Contains('\t') ? "\t" : "    ");
    }

    private string Indentation(int position)
    {
        var line = _source.ToString(_source.Lines.GetLineFromPosition(position).Span);
        return line[..(line.Length - line.TrimStart().Length)];
    }

    /// <summary>The line break the file uses where the list is written.</summary>
    private string Break
    {
        get
        {
            var line = _source.Lines.GetLineFromPosition(_open.SpanStart);
            var ending = _source.ToString(TextSpan.FromBounds(line.End, line.EndIncludingLineBreak));
            return ending.Length > 0 ? ending : "\n";
        }
    }

    private int Line(int position) => _source.Lines.GetLinePosition(position).Line;

    private static (TextChange, int) Written(TextSpan span, string before, string body, string after) =>
        (new TextChange(span, before + body + after), before.Length);

    // ---- trivia ------------------------------------------------------------------------------------------------------

    /// <summary>An element's first token. A place nobody has written yet, as between two commas, has only an empty one.</summary>
    private static SyntaxToken First(SyntaxNode element) =>
        element.GetFirstToken() is { RawKind: not 0 } token ? token : element.GetFirstToken(includeZeroWidth: true);

    private static SyntaxToken Last(SyntaxNode element) =>
        element.GetLastToken() is { RawKind: not 0 } token ? token : element.GetLastToken(includeZeroWidth: true);

    private static bool EndsItsLine(SyntaxToken token) => token.TrailingTrivia.Any(SyntaxKind.EndOfLineTrivia);

    private static bool IsSpace(SyntaxTrivia trivia) =>
        trivia.IsKind(SyntaxKind.WhitespaceTrivia) || trivia.IsKind(SyntaxKind.EndOfLineTrivia);

    private static bool IsComment(SyntaxTrivia trivia) =>
        trivia.IsKind(SyntaxKind.SingleLineCommentTrivia)
        || trivia.IsKind(SyntaxKind.MultiLineCommentTrivia)
        || trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)
        || trivia.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia);

    /// <summary>A comment's own text. A <c>///</c> holds the line break that ends it.</summary>
    private TextSpan Text(SyntaxTrivia comment)
    {
        var length = _source.ToString(comment.FullSpan).TrimEnd().Length;
        return new TextSpan(comment.FullSpan.Start, length);
    }
}
