using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// What a language service answered a document's names are, by line, kept over the grammar's tokens and carried through
/// every edit until the next answer (#1123). An edit touches the lines it rewrote and shifts the others with the list
/// that holds them, so a keystroke in a long file costs a line.
/// </summary>
internal sealed class CodeSemanticLayer
{
    // The tokens of each line, in order and none over another. Null for a line that has none.
    private readonly List<List<CodeToken>?> _lines = [];

    /// <summary>Lays <paramref name="answer"/> over the lines of <paramref name="document"/>. What is outside the
    /// document is left out, and of two tokens that overlap the one that starts first is kept, the shorter when they
    /// start together.</summary>
    internal CodeSemanticLayer(IReadOnlyList<CodeSemanticToken> answer, CodeDocument document)
    {
        for (var line = 0; line < document.LineCount; line++) _lines.Add(null);
        foreach (var token in InOrder(answer))
        {
            var (start, end) = (token.Range.Start, token.Range.End);
            var last = Math.Min(end.Line, document.LineCount - 1);
            for (var line = Math.Max(start.Line, 0); line <= last; line++)
            {
                var length = document.Line(line).Length;
                var from = line == start.Line ? Math.Clamp(start.Column, 0, length) : 0;
                var to = line == end.Line ? Math.Clamp(end.Column, 0, length) : length;
                if (to <= from) continue;
                var tokens = _lines[line];
                if (tokens is null)
                {
                    tokens = [];
                    _lines[line] = tokens;
                }
                // They come by where they start in the document, so one that began on a line above is here first and
                // keeps its place from one that starts at this line's own.
                if (tokens.Count == 0 || from >= tokens[tokens.Count - 1].End) tokens.Add(new CodeToken(from, to - from, token.Kind));
            }
        }
    }

    /// <summary><paramref name="answer"/> by where each token starts, as a service answers them already or sorted.</summary>
    private static IReadOnlyList<CodeSemanticToken> InOrder(IReadOnlyList<CodeSemanticToken> answer)
    {
        for (var i = 1; i < answer.Count; i++)
        {
            if (ByPlace(answer[i - 1], answer[i]) <= 0) continue;
            var ordered = new List<CodeSemanticToken>(answer);
            ordered.Sort(ByPlace);
            return ordered;
        }
        return answer;
    }

    /// <summary>By everything a token is, so two of one place come out the same whoever sorts them.</summary>
    private static int ByPlace(CodeSemanticToken a, CodeSemanticToken b)
    {
        var place = CodeRange.ByPlace(a.Range, b.Range);
        return place != 0 ? place : ((int)a.Kind).CompareTo((int)b.Kind);
    }

    /// <summary>
    /// The colours of <paramref name="line"/>: <paramref name="grammar"/>'s tokens, and over them what the service said.
    /// </summary>
    internal IReadOnlyList<CodeToken> Over(IReadOnlyList<CodeToken> grammar, int line)
    {
        var said = line >= 0 && line < _lines.Count ? _lines[line] : null;
        if (said is null || said.Count == 0) return grammar;
        var colours = new List<CodeToken>();
        var at = 0;
        var next = 0;
        foreach (var token in said)
        {
            next = Between(grammar, next, at, token.Start, colours);
            if (token.Kind != CodeTokenKind.Plain) colours.Add(token);
            at = token.End;
        }
        Between(grammar, next, at, int.MaxValue, colours);
        return colours;
    }

    /// <summary>Adds what <paramref name="grammar"/> says from column <paramref name="from"/> to <paramref name="to"/>, its
    /// tokens cut there, and answers the first token that may go on past it. Tokens before <paramref name="next"/> end
    /// before <paramref name="from"/>.</summary>
    private static int Between(IReadOnlyList<CodeToken> grammar, int next, int from, int to, List<CodeToken> colours)
    {
        while (next < grammar.Count && grammar[next].End <= from) next++;
        for (var i = next; i < grammar.Count && grammar[i].Start < to; i++)
        {
            var start = Math.Max(grammar[i].Start, from);
            var end = Math.Min(grammar[i].End, to);
            if (end > start) colours.Add(new CodeToken(start, end - start, grammar[i].Kind));
        }
        return next;
    }

    /// <summary>
    /// Takes <paramref name="edit"/>, which the document just took: the tokens after it shift, and one it reaches keeps
    /// what is left of it. A name typed at, in the middle or at either end, or written over whole, is still what it was,
    /// so its colour does not go and come back as it is typed. Anything else written has none until the next answer, and
    /// neither has a name typed beside an operator, a bracket, a string or a comment, which is no part of them.
    /// </summary>
    internal void Carry(CodeEdit edit)
    {
        var (start, end) = (edit.Range.Start, edit.Range.End);
        if (end.Line >= _lines.Count) return;
        var inserted = edit.InsertedRange.End;
        var name = IsName(edit.InsertedText);
        if (start.Line == end.Line && name && Grown(start, end, inserted.Column, edit.InsertedText.Length > 0)) return;

        var head = Before(_lines[start.Line], start.Column);
        var tail = After(_lines[end.Line], end.Column, inserted.Column);
        if (name && edit.InsertedText.Length > 0)
        {
            // What is written goes on the name it touches: the one that ends there, else the one that starts there.
            if (head.Count > 0 && head[head.Count - 1].End == start.Column && HoldsAName(head[head.Count - 1].Kind))
                head[head.Count - 1] = Spanning(head[head.Count - 1], head[head.Count - 1].Start, inserted.Column);
            else if (tail.Count > 0 && tail[0].Start == inserted.Column && HoldsAName(tail[0].Kind))
                tail[0] = Spanning(tail[0], start.Column, tail[0].End);
        }

        if (end.Line > start.Line) _lines.RemoveRange(start.Line + 1, end.Line - start.Line);
        if (inserted.Line == start.Line)
        {
            head.AddRange(tail);
            _lines[start.Line] = head;
            return;
        }
        _lines[start.Line] = head;
        var added = new List<List<CodeToken>?>();
        for (var i = start.Line + 1; i < inserted.Line; i++) added.Add(null);
        added.Add(tail);
        _lines.InsertRange(start.Line + 1, added);
    }

    /// <summary>Edits the one token that holds the columns from <paramref name="start"/> to <paramref name="end"/>, or
    /// touches them when they are none, written over up to <paramref name="written"/>. When a name is
    /// <paramref name="typed"/> it is one that can hold it. Answers whether there was one.</summary>
    private bool Grown(CodePosition start, CodePosition end, int written, bool typed)
    {
        if (_lines[start.Line] is not { } tokens) return true;
        for (var i = 0; i < tokens.Count; i++)
        {
            var token = tokens[i];
            if (token.Start > start.Column) return false;
            if (token.End < end.Column) continue;
            // A name typed inside a string or a comment is part of it, and one typed beside it is not.
            var inside = token.Start < start.Column && end.Column < token.End
                && token.Kind is (CodeTokenKind.String or CodeTokenKind.Comment);
            if (typed && !inside && !HoldsAName(token.Kind)) continue;
            var by = written - end.Column;
            var line = tokens.GetRange(0, i);
            if (token.Length + by > 0) line.Add(token with { Length = token.Length + by });
            for (var after = i + 1; after < tokens.Count; after++) line.Add(tokens[after] with { Start = tokens[after].Start + by });
            _lines[start.Line] = line;
            return true;
        }
        return false;
    }

    /// <summary>What is left of <paramref name="tokens"/> before <paramref name="column"/>.</summary>
    private static List<CodeToken> Before(List<CodeToken>? tokens, int column)
    {
        var left = new List<CodeToken>();
        foreach (var token in tokens ?? [])
            if (token.Start < column) left.Add(Spanning(token, token.Start, Math.Min(token.End, column)));
        return left;
    }

    /// <summary>What is left of <paramref name="tokens"/> after <paramref name="column"/>, which is now
    /// <paramref name="written"/>.</summary>
    private static List<CodeToken> After(List<CodeToken>? tokens, int column, int written)
    {
        var left = new List<CodeToken>();
        var by = written - column;
        foreach (var token in tokens ?? [])
            if (token.End > column) left.Add(Spanning(token, Math.Max(token.Start, column) + by, token.End + by));
        return left;
    }

    private static CodeToken Spanning(CodeToken token, int start, int end) => new(start, end - start, token.Kind);

    /// <summary>Whether a token of <paramref name="kind"/> is written as a name is, so that what is typed on it is still
    /// it.</summary>
    private static bool HoldsAName(CodeTokenKind kind) =>
        kind is not (CodeTokenKind.Operator or CodeTokenKind.Punctuation or CodeTokenKind.String or CodeTokenKind.Comment);

    /// <summary>Whether <paramref name="text"/> has nothing a name could not have.</summary>
    private static bool IsName(string text)
    {
        foreach (var c in text)
            if (!CodeDocument.IsWordChar(c)) return false;
        return true;
    }
}
