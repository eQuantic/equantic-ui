using System.Globalization;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Framework;

/// <summary>The two measurements that ask the HOST for metrics — <c>Text</c> and <c>TextEntry</c>,
/// both through <c>ctx.Measurer</c>. Every other node computes its box from numbers the tree already
/// carries, which is what makes this seam the one place a layout depends on the platform.</summary>
internal sealed partial class MeasureVisitor
{
    private LayoutNode MeasureText(Text text, LayoutConstraints constraints, LayoutContext ctx)
    {
        var result = ctx.Node(text);
        var maxW = constraints.MaxWidth;
        // The SAME resolver the realizers use. This built the merge by hand and therefore measured
        // without the theme's code face while PhotonRealizer rasterized with it — wrapping, widths
        // and a caret column computed against one face and drawn in another.
        // A size that follows the window is measured at THIS window, as the emit pass paints it.
        // Under the look the boxes above it state (#1577): a text that names no role, no line
        // limit, is measured in theirs, exactly as the emit pass paints it.
        var look = text.Under(_content);
        var original = text.Resolve(ctx.Theme, _faces, _content);
        var style = original.AtWindow(ctx.WindowWidth, ctx.TypeScale);
        var maxLines = LineCap(look.MaxLines, constraints);
        if (text.Spans is { Count: > 0 } spans)
        {
            MeasureRuns(result, text, spans, style, original, maxW, maxLines, ctx);
        }
        else
        {
            var measurement = ctx.Measurer.Measure(text.PlainContent, style, ctx.TypeScale, maxW, maxLines);
            result.Text = measurement;
            result.Bounds = new Rect(0, 0, measurement.Width, measurement.Height);
        }
        // The width its parent DECIDED, where the parent decided one (#659): a Box's block stretch,
        // a Row's or a Column's cross stretch, the page's body. A Text is a block on the web, which
        // takes the width of a block parent and is stretched as a flex item, and Flutter's takes the
        // width a tight constraint hands it, so its alignment reads across that width rather than
        // across a box as wide as its own longest line. The HEIGHT stays its lines', as a block's
        // does; a stretching Row hands a flex item its height in the arrange pass.
        if (constraints.Width.IsStretched && !constraints.Width.IsUnbounded)
            result.Bounds = result.Bounds with { Width = MathF.Max(result.Bounds.Width, constraints.MaxWidth) };
        return result;
    }

    /// <summary>
    /// How many lines this measurement may use — the text's line limit (its own, else its box's,
    /// <see cref="Text.Under"/>), or AT
    /// LEAST ONE when the parent is cutting it to fit (spec A2: text yields an ellipsis before a
    /// sibling is pushed out).
    /// <para>
    /// The cut used to live in the flex pass, which re-measured the text itself with this same
    /// <c>Max(1, …)</c>. Asking here is what lets the contract cut a WRAPPED text: the pass now
    /// re-measures the ITEM — <c>Pressable(Text(…))</c> and the bare text alike — and the cap
    /// arrives through the wrapper on the constraints, so both take one path instead of one path
    /// and one hand-built copy of it.
    /// </para>
    /// </summary>
    private static int LineCap(int maxLines, LayoutConstraints constraints) =>
        constraints.Truncating ? Math.Max(1, maxLines) : maxLines;

    /// <summary>
    /// A RICH paragraph: the runs are laid out as one flowing line of text, breaking between WORDS,
    /// inside a word only where it is wider than the line, and never between runs. That distinction is the whole reason runs exist — a Row of Texts
    /// breaks at the run boundaries, so a sentence with three code spans wraps at the spans.
    /// <para>
    /// Each word is measured in its OWN run's style, because that is what decides its advance: bold
    /// is wider, mono is wider still, and a paragraph measured in the base style and drawn in five
    /// overflows its box by however much the emphasis added.
    /// </para>
    /// <para>
    /// The line BOX stays the paragraph's throughout, so a smaller inline code span does not reopen
    /// the leading — the same rule the web's `font-size`-without-`line-height` follows.
    /// </para>
    /// </summary>
    private LayoutNode MeasureRuns(LayoutNode result, Text text, IReadOnlyList<TextRun> spans,
        TypeStyle paragraph, TypeStyle original, float maxW, int maxLines, LayoutContext ctx)
    {
        var lineHeight = paragraph.ScaledLineHeight(ctx.TypeScale);
        // ONLY INFINITY IS UNBOUNDED. A zero-width slot is a real constraint — the flex pass hands
        // one down whenever a row has nothing left to give — and the plain measurer has always
        // honoured it. Reading `<= 0` as "no limit" here is what let a rich paragraph report 170dp
        // into a box of 0. A negative bound floors at zero rather than travelling as a negative
        // width, which is the one place this is stricter than the plain path.
        var limit = float.IsPositiveInfinity(maxW) ? float.PositiveInfinity : MathF.Max(0, maxW);
        var fragments = new List<TextFragment>();
        var lines = new List<MeasuredLine>();

        float x = 0;
        var line = 0;
        float widest = 0;
        var cut = false;
        var lineHasWord = false;
        // The spaces since the line's last word, already among the fragments: the next word on the
        // line takes them, the paragraph's end keeps them, and a break leaves them hanging past the
        // end of its line, out of the width, which is what the plain measurer charges (WrapParagraph)
        // and how CSS hangs them. They stay fragments because a link's name is its fragments joined:
        // dropped, a link wrapped after "alpha" was read as "alphabeta". Added to the line as they
        // came, a break committed the space it fell on, so a paragraph wrapped after "alpha" claimed
        // the width of "alpha "; and skipped at the start of a line, the spaces a paragraph opens with
        // were never charged at all.
        var spaces = 0;
        var spacesWidth = 0f;

        // EVERY line is reported at no more than the room it had, which is what the plain path does
        // with `Min(candidate, maxWidth)` on each line it commits. The runs path clamped none of
        // them: a word wider than the slot reported ITS width, so a paragraph of one long word said
        // 54.4 where the plain one said 10. The glyphs overflow on both and the realizer clips them;
        // the NUMBER is what layout reads, and a node claiming more room than it was given makes its
        // parent grow.
        // Where the piece being laid starts in the paragraph's text, its runs joined, and where the line it is on starts.
        var offset = 0;
        var lineStart = 0;

        void CommitLine(float width, bool ellipsized, int end)
        {
            var reported = MathF.Min(width, limit);
            lines.Add(new MeasuredLine(reported, ellipsized, lineStart, end));
            lineStart = end;
            if (reported > widest) widest = reported;
        }

        // A room of nothing breaks no word: the flex pass hands one down when a row has nothing left to
        // give, and a line per letter there would make the row as tall as the word is long.
        bool Passes(float end) => limit > 0 && end > limit + Rounding;
        bool IsLastLine() => maxLines > 0 && line + 1 >= maxLines;

        foreach (var run in spans)
        {
            if (cut) break;
            var runStyle = run.Resolve(paragraph, original, _faces);

            foreach (var word in Words(run.Content))
            {
                var width = WidthOf(word, runStyle, ctx);
                var fragment = new TextFragment(word, runStyle, x + spacesWidth, line * lineHeight, width, line,
                    run.Color, run.Destination is { Length: > 0 } ? run.Destination : null);
                if (word == " ")
                {
                    fragments.Add(fragment);
                    spaces++;
                    spacesWidth += width;
                    offset++;
                    continue;
                }
                // The spaces a line opens with are something to break after too, as each shell's measurer and
                // CSS's `pre-wrap` break after them, but for the last line, which has nowhere to send the word.
                var opensWithSpaces = !lineHasWord && spaces > 0 && !IsLastLine() && Passes(x + spacesWidth + width);
                if (opensWithSpaces || (lineHasWord && x + spacesWidth + width > limit + Rounding))
                {
                    // A space that lands at a break is never carried to the next line, which is
                    // what keeps a wrapped paragraph's left edge straight.
                    var hanging = spaces;
                    spaces = 0;
                    spacesWidth = 0;
                    // The line is full, and a cap says there is no next one: the paragraph ends
                    // HERE, with the mark inside the measurement, right after the last word.
                    if (IsLastLine())
                    {
                        fragments.RemoveRange(fragments.Count - hanging, hanging);
                        x = Ellipsize(fragments, runStyle, x, limit, line, lineHeight, ctx);
                        cut = true;
                        break;
                    }
                    CommitLine(x, ellipsized: false, offset);
                    line++;
                    x = 0;
                    fragment = fragment with { X = 0, Y = line * lineHeight, Line = line };
                }

                // A word wider than a whole line is broken inside it, on a line of its own, as each shell
                // breaks a plain text's and as the web does (overflow-wrap: break-word, #2912). It ran out of
                // its line, and the realizer clipped what was past the room.
                if (Passes(width) && !IsLastLine())
                {
                    var letters = StringInfo.ParseCombiningCharacters(word);
                    var likely = Likely(letters, width, limit);
                    var from = 0;
                    while (!IsLastLine())
                    {
                        // One letter at least, so a room narrower than it still moves on.
                        var (taken, pieceWidth) = LettersWithin(word, letters, from, likely, runStyle, limit, ctx);
                        if (taken == 0) (taken, pieceWidth) = (1, WidthOf(Letters(word, letters, from, 1), runStyle, ctx));
                        if (from + taken == letters.Length) break;
                        fragments.Add(fragment with { Content = Letters(word, letters, from, taken), Width = pieceWidth });
                        CommitLine(pieceWidth, ellipsized: false, offset + letters[from + taken]);
                        line++;
                        from += taken;
                        fragment = fragment with { Y = line * lineHeight, Line = line };
                    }
                    var rest = word[letters[from]..];
                    width = WidthOf(rest, runStyle, ctx);
                    fragment = fragment with { Content = rest, Width = width };
                }

                fragments.Add(fragment);
                offset += word.Length;
                x += spacesWidth + width;
                // What is still past the end of the last line allowed is cut there, with the mark.
                if (IsLastLine() && Passes(x))
                {
                    x = Ellipsize(fragments, runStyle, x, limit, line, lineHeight, ctx);
                    spacesWidth = 0;
                    cut = true;
                    break;
                }
                spaces = 0;
                spacesWidth = 0;
                lineHasWord = true;
            }
        }

        // The spaces a paragraph ends with are charged, as the plain path charges them.
        CommitLine(x + spacesWidth, cut, cut ? text.PlainContent.Length : offset);

        result.TextRuns = fragments;
        result.Text = new TextMeasurement(widest, lines.Count * lineHeight, lineHeight, lines);
        result.Bounds = new Rect(0, 0, widest, lines.Count * lineHeight);
        return result;
    }

    /// <summary>
    /// Ends a cut line with the mark, INSIDE the width the measurement reports — the promise
    /// <see cref="ITextMeasurer"/> makes and the plain path already keeps.
    ///
    /// <para>
    /// Trailing words are dropped until the mark fits, which the plain path never has to do: there
    /// a cut line is a NUMBER and the rasterizer re-wraps from the string, while here every word
    /// carries the rectangle it will be drawn in. Clamping the reported width without dropping them
    /// would leave glyphs positioned past the box the width promised.
    /// </para>
    ///
    /// <para>
    /// DROPPING never goes below one word: a line that dropped its way to nothing would report a
    /// mark standing where a word had been, and an ellipsis alone tells a reader less than a cut
    /// word does. What happens to that last word instead is that it is CUT — its tail trimmed to
    /// leave the mark exactly its width. Only when not one character fits beside the mark does the
    /// fragment go and the mark stand alone, which is the honest answer for a slot narrower than a
    /// single glyph plus an ellipsis.
    /// </para>
    ///
    /// <para>
    /// THE MARK BELONGS TO THE TEXT IT TERMINATES, not to the word that failed to fit. Those are
    /// different runs as often as not — the word that overflowed is usually the first of the NEXT
    /// run, whose face the reader never sees on this line — so it takes the style, the ink and the
    /// link of the last VISIBLE fragment left on the line. The link matters most: an ellipsis is
    /// the tail of the sentence it cut, and one that carried no destination made the end of a
    /// truncated link unpressable on a target that hit-tests per fragment.
    /// </para>
    /// </summary>
    private float Ellipsize(List<TextFragment> fragments, TypeStyle fallback, float x, float limit,
        int line, float lineHeight, LayoutContext ctx)
    {
        const string mark = "\u2026";

        // The last fragment on the line that a reader can SEE. A trailing space is skipped because
        // it carries the next run's face and none of its ink — which is exactly the mismatch this
        // is here to avoid, one fragment further along.
        TextFragment? Tail()
        {
            for (var i = fragments.Count - 1; i >= 0 && fragments[i].Line == line; i--)
                if (!string.IsNullOrWhiteSpace(fragments[i].Content)) return fragments[i];
            return null;
        }

        var tail = Tail();
        var markWidth = MarkWidth();

        while (x + markWidth > limit && HoldsAnEarlierWord())
        {
            x = fragments[^1].X;
            fragments.RemoveAt(fragments.Count - 1);
            // Dropping a word can change which run ends the line, and a narrower face needs less
            // room for the mark — so both are asked again rather than once at the top.
            tail = Tail();
            markWidth = MarkWidth();
        }

        // Dropping stops at one word, so when that word is itself wider than the room the WORD is
        // what gives: its tail is cut to leave exactly the mark's width. That is the operation the
        // plain path's measurer performs inside itself, and without it the mark was placed past the
        // clamped bounds — present in the fragments, invisible behind the realizer's clip, on a
        // line the measurement already called ellipsized.
        if (!float.IsPositiveInfinity(limit) && x + markWidth > limit
            && fragments.Count > 0 && fragments[^1].Line == line)
        {
            var last = fragments[^1];
            var room = limit - markWidth - last.X;
            var letters = StringInfo.ParseCombiningCharacters(last.Content);
            var (kept, keptWidth) = LettersWithin(last.Content, letters, 0, Likely(letters, last.Width, room), last.Style, room, ctx);

            if (kept == 0) fragments.RemoveAt(fragments.Count - 1);
            else fragments[^1] = last with { Content = Letters(last.Content, letters, 0, kept), Width = keptWidth };

            x = MathF.Max(0, MathF.Min(last.X + keptWidth, limit - markWidth));
        }

        fragments.Add(new TextFragment(mark, tail?.Style ?? fallback, x, line * lineHeight,
            markWidth, line, tail?.Color, tail?.Destination));
        return x + markWidth;

        float MarkWidth() => WidthOf(mark, tail?.Style ?? fallback, ctx);

        // Whether a word stands on the line before its last fragment. The spaces a line opens with are none.
        bool HoldsAnEarlierWord()
        {
            for (var i = fragments.Count - 2; i >= 0 && fragments[i].Line == line; i--)
                if (!string.IsNullOrWhiteSpace(fragments[i].Content)) return true;
            return false;
        }
    }

    /// <summary>How far two sums of the same widths differ by rounding alone: a word measured again in the room its own
    /// width made is not wider than it.</summary>
    private const float Rounding = 0.01f;

    /// <summary>The advance of <paramref name="content"/> on one line of its own.</summary>
    private static float WidthOf(string content, TypeStyle style, LayoutContext ctx) =>
        ctx.Measurer.Measure(content, style, ctx.TypeScale, float.PositiveInfinity, 1).Width;

    /// <summary><paramref name="count"/> letters of <paramref name="word"/>, from the one at <paramref name="from"/> on.
    /// <paramref name="letters"/> is where each starts.</summary>
    private static string Letters(string word, int[] letters, int from, int count) =>
        word[letters[from]..(from + count < letters.Length ? letters[from + count] : word.Length)];

    /// <summary>How many letters fill <paramref name="room"/>, were they all as wide as the word's average one: where the search
    /// for how many do starts.</summary>
    private static int Likely(int[] letters, float width, float room) =>
        width > 0 ? (int)Math.Clamp(room / width * letters.Length, 1, letters.Length) : letters.Length;

    /// <summary>
    /// How many letters of <paramref name="word"/>, from the one at <paramref name="from"/> on, measure within
    /// <paramref name="room"/>, and what they measure. None when not one fits.
    ///
    /// <para>
    /// Asked of the MEASURER rather than estimated, because an advance is the measurer's business
    /// and the whole point of that seam is that a real shaper answers differently from the stand-in.
    /// The estimate only says where to start asking: outward from <paramref name="likely"/> by steps that
    /// double, then by halves between a count that fits and one that does not. A URL in a narrow column is
    /// broken over dozens of lines, in every frame, and halving what was left of it for each line measured
    /// the whole of it again each time: 24 ms a frame for 2,000 letters (#2912).
    /// </para>
    ///
    /// <para>
    /// CORRECTNESS DOES NOT ASSUME MONOTONICITY; only optimality does. Every count returned is
    /// one this method measured and saw fit, so a measurer whose widths did not grow with the prefix
    /// could make it settle for a shorter cut, never for one that overflows. The stand-in is
    /// monotonic — each character adds a positive advance and the design system has no negative
    /// tracking — and a shaper's kerning is bounded by the glyph it adds.
    /// </para>
    ///
    /// <para>
    /// The cut falls between two letters as a reader sees them: an emoji of several code points, or a
    /// letter and the accent written after it, stays whole.
    /// </para>
    /// </summary>
    private static (int Count, float Width) LettersWithin(string word, int[] letters, int from, int likely, TypeStyle style,
        float room, LayoutContext ctx)
    {
        var left = letters.Length - from;
        if (room <= 0) return (0, 0);

        var (fits, width) = (0, 0f);
        var past = left + 1;
        var take = Math.Clamp(likely, 1, left);
        for (var step = 1; past - fits > 1; step *= 2)
        {
            var measured = WidthOf(Letters(word, letters, from, take), style, ctx);
            if (measured <= room + Rounding) (fits, width) = (take, MathF.Min(measured, room));
            else past = take;
            take = past > left ? Math.Min(left, fits + step)
                : fits == 0 ? Math.Max(1, past - step)
                : (fits + past) / 2;
        }
        return (fits, width);
    }

    /// <summary>
    /// A run split into the pieces a line can break between: words, with each separating space as a
    /// piece of its own so the break can drop it. Deliberately not a tokenizer — the subset that
    /// matters is "space breaks, everything else does not", the same rule the measurers use.
    /// </summary>
    private List<string> Words(string content)
    {
        var pieces = new List<string>();
        var start = 0;
        for (var i = 0; i < content.Length; i++)
        {
            if (content[i] != ' ') continue;
            if (i > start) pieces.Add(content[start..i]);
            pieces.Add(" ");
            start = i + 1;
        }
        if (start < content.Length) pieces.Add(content[start..]);
        return pieces;
    }

    /// <summary>A text entry is <see cref="TextEntry.Lines"/> lines of its role (1 by default),
    /// filling the available width (the field's editable area) — height from the type scale so forms
    /// lay out identically before and after the real caret/IME land (spec B9's fixed contract). A
    /// multi-line field is exactly that many lines TALL whatever it currently holds: its box must not
    /// grow and shrink as the user types, and what is past it is scrolled to. What it holds is what its position keeps
    /// (<see cref="FieldText"/>), the text the paint draws, so the two never break lines differently.</summary>
    private LayoutNode MeasureTextEntry(TextEntry entry, float maxW, LayoutContext ctx, Element? at)
    {
        var result = ctx.Node(entry);
        var style = entry.Resolve(ctx.Theme, _faces, _content).AtWindow(ctx.WindowWidth, ctx.TypeScale);
        var text = FieldText.Of(at, entry);
        var shown = text.Length > 0 ? text : entry.Placeholder ?? string.Empty;
        var lines = Math.Max(1, entry.Lines);
        var measurement = ctx.Measurer.Measure(shown, style, ctx.TypeScale, maxW, maxLines: lines == 1 ? 1 : 0);
        result.Text = measurement;
        // Lines are broken again at the width the field takes, which a platform may round down.
        var width = float.IsFinite(maxW) ? maxW : lines == 1 ? measurement.Width : MathF.Ceiling(measurement.Width);
        var height = measurement.LineHeight * lines;
        result.Bounds = new Rect(0, 0, width, height);
        return result;
    }
}
