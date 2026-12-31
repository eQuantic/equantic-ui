using System.Globalization;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Framework;

/// <summary>
/// One laid-out line of a measured paragraph: how wide it is, and which stretch of the text it holds, from
/// <paramref name="Start"/> up to <paramref name="End"/> in UTF-16 units. What stands on a line of a text (a caret, a
/// selection, a press) is found by that stretch, and only what broke the lines can say it.
/// </summary>
/// <param name="Width">The line's width, dp, its mark included where it was cut.</param>
/// <param name="Ellipsized">Whether the line was cut, and ends in the mark.</param>
/// <param name="Start">Where its text starts in the content.</param>
/// <param name="End">Where its text ends. The break that ends a line is on neither line, and the next one starts after it.
/// The spaces a wrap falls on are this line's, and the next one starts where this one ends. A line that was cut ends with
/// its paragraph, which its mark stands for. A text that ends in a break has one more line after it, with nothing on
/// it.</param>
public readonly record struct MeasuredLine(float Width, bool Ellipsized, int Start, int End);

/// <summary>
/// One piece of a RICH paragraph as the layout placed it: the text, the style it is drawn in, and
/// where it sits inside the paragraph's box. A run that wraps produces several of these — a
/// fragment is a run ON A LINE, which is the only unit that has a rectangle.
/// </summary>
/// <param name="Content">The run's text as it is drawn on this line.</param>
/// <param name="Style">The face it is drawn in, which is what the measurement was made against.</param>
/// <param name="X">Its left edge inside the paragraph's box, dp.</param>
/// <param name="Y">Its top edge inside the paragraph's box, dp.</param>
/// <param name="Width">How wide the piece measured, dp.</param>
/// <param name="Color">Its ink, or null to take the block's own.</param>
/// <param name="Line">
/// Which line of the paragraph this piece landed on. <see cref="Y"/> already implies it, but only
/// by dividing back through the line height — and the caller that needs it is aligning the line,
/// which means reading that line's width out of the measurement by index.
/// </param>
/// <param name="Destination">
/// Where this piece navigates to, when it belongs to a linked run. The rectangle is why it is here:
/// a link inside a sentence can only be pressed if something knows which pixels are the link, and
/// on a target that draws its own glyphs, nothing else does.
/// </param>
public readonly record struct TextFragment(
    string Content,
    TypeStyle Style,
    float X,
    float Y,
    float Width,
    int Line,
    Primitives.ColorToken? Color = null,
    string? Destination = null);

/// <summary>A measured paragraph: overall block size plus per-line widths (for placeholder rendering
/// and, later, glyph placement).</summary>
public sealed class TextMeasurement
{
    public TextMeasurement(float width, float height, float lineHeight, IReadOnlyList<MeasuredLine> lines)
    {
        Width = width;
        Height = height;
        LineHeight = lineHeight;
        Lines = lines;
    }

    public float Width { get; }
    public float Height { get; }
    public float LineHeight { get; }
    public IReadOnlyList<MeasuredLine> Lines { get; }
}

/// <summary>
/// The text-measurement seam of the layout engine. The REAL implementation is the W4 text stack
/// (HarfBuzz shaping + FreeType metrics, cached by (text, style, width)); until it lands,
/// <see cref="ApproximateTextMeasurer"/> provides deterministic stand-in metrics so layout, tests and
/// goldens are exercisable today. Layout only ever talks to this interface — swapping the real shaper
/// in changes measurements, never layout code.
/// </summary>
public interface ITextMeasurer
{
    /// <summary>
    /// Measures <paramref name="content"/> in <paramref name="style"/> (set at the size the person's text size gives it,
    /// <see cref="TypeStyle.ScaledSize(TypeScale)"/> at <paramref name="typeScale"/>), wrapped at <paramref name="maxWidth"/>
    /// (<see cref="float.PositiveInfinity"/> = unconstrained) and truncated to
    /// <paramref name="maxLines"/> (0 = unlimited) with a trailing ellipsis.
    ///
    /// <para>
    /// THE MARK IS INSIDE THE MEASUREMENT. An implementation truncates in its own LAYOUT, so the
    /// width reported for a cut line already includes the ellipsis and the glyphs a rasterizer draws
    /// are that same line. Nothing downstream adds a mark: a realizer that drew one on top would be
    /// drawing outside the width this method promised.
    /// </para>
    ///
    /// <para>
    /// It was not always so, and the contract is the reason it is now. This sentence promised an
    /// ellipsis from the day it was written while a cut line ended four different ways — the web drew
    /// it with CSS, Android put the character in the string, CoreText and DirectWrite cut and drew
    /// nothing, with the exemption in one platform class's doc comment where nobody reading this
    /// interface would find it. Nothing asked the implementations whether they met the promise.
    /// `TruncationContractTests` asks them now.
    /// </para>
    /// </summary>
    TextMeasurement Measure(string content, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines);
}

/// <summary>
/// Deterministic stand-in metrics (W4 pending): average per-character advances for a humanist
/// sans (Hanken Grotesk-like), greedy word wrap, shaping-time-style ellipsis. Not typographically
/// exact — DETERMINISTIC, so layout geometry tests and goldens are stable until HarfBuzz replaces it
/// (at which point goldens regenerate once, by design).
/// </summary>
public sealed class ApproximateTextMeasurer : ITextMeasurer
{
    public static readonly ApproximateTextMeasurer Instance = new();

    private const float DefaultAdvance = 0.52f; // × font size
    private const float NarrowAdvance = 0.28f;
    private const float WideAdvance = 0.82f;
    private const float EllipsisAdvance = 0.60f;

    public TextMeasurement Measure(string content, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines)
    {
        var size = style.ScaledSize(typeScale);
        var lineHeight = style.ScaledLineHeight(typeScale);
        var tracking = style.ScaledTracking(typeScale);

        var lines = new List<MeasuredLine>();
        var maxLineWidth = 0f;

        for (var from = 0; from <= content.Length;)
        {
            var end = HardBreak.Next(content, from);
            WrapParagraph(content, from, end, size, tracking, maxWidth, maxLines, lines);
            if (maxLines > 0 && lines.Count >= maxLines) break;
            // Past the break, of which a CRLF is one, or past the end: a text that ends in a break has a line after it.
            from = end + (content.AsSpan(end).StartsWith("\r\n") ? 2 : 1);
        }

        foreach (var line in lines) maxLineWidth = MathF.Max(maxLineWidth, line.Width);
        return new TextMeasurement(maxLineWidth, lines.Count * lineHeight, lineHeight, lines);
    }

    /// <summary>
    /// Lays one paragraph, <paramref name="content"/> from <paramref name="from"/> up to <paramref name="to"/>, into lines. Every space takes its advance, as a shell's measurer charges it:
    /// the ones between two words on a line, the ones the paragraph starts or ends with, and a run that
    /// is nothing but a space, which is how a rich paragraph asks for the gap between its words. A
    /// break drops the spaces it falls on. Split on spaces and emptied of them, a lone space measured
    /// zero, and every gap of a rich paragraph cost nothing (#285).
    /// </summary>
    private static void WrapParagraph(string content, int from, int to, float size, float tracking, float maxWidth,
        int maxLines, List<MeasuredLine> lines)
    {
        var spaceWidth = Advance(' ', size) + tracking;
        var cap = maxWidth is float.PositiveInfinity ? float.MaxValue : maxWidth;
        var lineWidth = 0f;
        var lineHasContent = false;
        // The spaces since the last word, which the next word on this line or the paragraph's end
        // takes, and a break drops.
        var spaces = 0f;
        var lineStart = from;

        void CommitLine(int end, bool ellipsized = false)
        {
            lines.Add(new MeasuredLine(lineWidth, ellipsized, lineStart, end));
            lineWidth = 0;
            lineHasContent = false;
            lineStart = end;
        }

        // The word the line now ends with, broken inside it where the line is wider than the room, as every shell's
        // measurer breaks it: false where the line limit cut it there. A room of nothing breaks no word.
        bool BreakWord(int first, int last, float word)
        {
            if (cap <= 0 || lineWidth <= cap + Rounding)
            {
                lineWidth = MathF.Min(lineWidth, cap);
                return true;
            }
            lineWidth -= word;
            for (int i = first, next; i < last; i = next)
            {
                // A letter as a reader sees it, an emoji of several code points or a letter and its accent.
                next = Math.Min(last, i + StringInfo.GetNextTextElementLength(content.AsSpan(i, last - i)));
                var advance = WordWidth(content.AsSpan(i, next - i), size, tracking);
                if (i > first && lineWidth + advance > cap + Rounding)
                {
                    if (maxLines > 0 && lines.Count + 1 >= maxLines)
                    {
                        lineWidth = cap;
                        CommitLine(to, ellipsized: true);
                        return false;
                    }
                    CommitLine(i);
                    lineHasContent = true;
                }
                lineWidth = MathF.Min(lineWidth + advance, cap);
            }
            return true;
        }

        var start = from;
        for (var i = from; i <= to; i++)
        {
            if (i < to && content[i] != ' ') continue;
            if (i > start)
            {
                var wordWidth = WordWidth(content.AsSpan(start, i - start), size, tracking);
                var candidate = lineWidth + spaces + wordWidth;
                // The spaces a line opens with are something to break after too, but for the last line allowed.
                var opensWithSpaces = !lineHasContent && spaces > 0 && cap > 0 && !(maxLines > 0 && lines.Count + 1 >= maxLines);
                if (candidate <= maxWidth + Rounding || (!lineHasContent && !opensWithSpaces))
                {
                    lineWidth = candidate;
                    lineHasContent = true;
                }
                else
                {
                    // Wrap. If the NEXT line would exceed maxLines, ellipsize this one instead (spec A8).
                    if (maxLines > 0 && lines.Count + 1 >= maxLines)
                    {
                        lineWidth = MathF.Min(lineWidth + EllipsisAdvance * size, cap);
                        CommitLine(to, ellipsized: true);
                        return;
                    }
                    CommitLine(start);
                    lineWidth = wordWidth;
                    lineHasContent = true;
                }
                if (!BreakWord(start, i, wordWidth)) return;
                spaces = 0;
            }
            if (i < to) spaces += spaceWidth;
            start = i + 1;
        }

        if (spaces > 0)
        {
            lineWidth = MathF.Min(lineWidth + spaces, cap);
            lineHasContent = true;
        }
        if (lineHasContent || from == to) CommitLine(to);
    }

    /// <summary>How far two sums of the same widths differ by rounding alone.</summary>
    private const float Rounding = 0.01f;

    private static float WordWidth(ReadOnlySpan<char> word, float size, float tracking)
    {
        var width = 0f;
        foreach (var c in word) width += Advance(c, size) + tracking;
        return width;
    }

    private static float Advance(char c, float size) => size * (c switch
    {
        ' ' => 0.30f,
        'i' or 'j' or 'l' or 'I' or '.' or ',' or ':' or ';' or '\'' or '!' or '|' or '(' or ')' => NarrowAdvance,
        'm' or 'w' or 'M' or 'W' or '@' => WideAdvance,
        _ => DefaultAdvance,
    });
}
