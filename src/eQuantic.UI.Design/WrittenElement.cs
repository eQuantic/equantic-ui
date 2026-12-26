using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace eQuantic.UI.Design;

/// <summary>
/// An element on its way into a list, with the comments that describe it: what stands above it, the element, and what
/// ends its line.
/// </summary>
/// <param name="Above">The comments before the element, up to its first character, or nothing.</param>
/// <param name="Node">The element itself.</param>
/// <param name="Beside">A comment written between the element and its comma, with the space before it, or nothing.</param>
/// <param name="Tail">The comment that ends the element's line, with the space before it, or nothing.</param>
internal sealed record WrittenElement(string Above, string Node, string Beside, string Tail)
{
    /// <summary>An element nobody has commented: one from the palette, or a copy.</summary>
    public WrittenElement(string node) : this("", node, "", "") { }

    /// <summary>What its comma comes after.</summary>
    public string Body => Node + Beside;

    /// <summary>Whether its comments need a line of their own, which a list written on one line does not have.</summary>
    public bool TakesLines => Above.Contains('\n') || Tail.Length > 0;

    /// <summary>
    /// The text of a span at a new depth. The first line carries no indentation of its own, since a span starts at a
    /// token, so only the continuation lines are re-based, and only where they begin with the depth they came from.
    /// Anything deeper keeps its own nesting, which is the point of moving the prefix rather than trimming each line.
    /// </summary>
    public static string Reindented(SourceText source, SyntaxNode element, TextSpan span, string was, string now)
    {
        var text = source.ToString(span);
        if (was == now || was.Length == 0) return text;

        // A line that BEGINS inside a token spanning a line break is not layout. The leading whitespace of a verbatim or
        // raw string literal is part of what the component renders, and re-basing it changes the text on the screen,
        // invisibly, because the file still compiles and the compile guard has nothing to object to.
        var literals = element.DescendantTokens()
            .Where(token => token.Text.Contains('\n'))
            .Select(token => token.Span)
            .ToArray();

        var lines = text.Split('\n');
        var offset = span.Start;
        for (var i = 0; i < lines.Length; i++)
        {
            var length = lines[i].Length;
            var inside = literals.Any(literal => literal.Start < offset && offset < literal.End);
            if (i > 0 && !inside && lines[i].StartsWith(was, StringComparison.Ordinal))
                lines[i] = now + lines[i][was.Length..];

            // Advanced by the ORIGINAL line, which is what the spans above are measured against.
            offset += length + 1;
        }

        return string.Join('\n', lines);
    }
}
