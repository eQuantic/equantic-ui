using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Framework;

/// <summary>
/// The lines a field of several draws its text on, as the platform broke them at the field's width. The paint draws by
/// them, and the host finds by them the character under a press, where an arrow leads and where the caret is, so all of
/// them read one break of the text.
/// <para>
/// The last ones drawn are kept on the field's position. A key may arrive before the frame that shows the one before it,
/// and <see cref="Drawn"/> breaks the text the field holds by then at the width and in the type it was drawn in.
/// </para>
/// </summary>
internal sealed class FieldLines
{
    private readonly TypeStyle _style;
    private readonly TypeScale _typeScale;
    private readonly float _width;
    private readonly ITextMeasurer _measurer;
    private readonly TextMeasurement _measured;

    private FieldLines(string text, TypeStyle style, TypeScale typeScale, float width, ITextMeasurer measurer)
    {
        (Text, _style, _typeScale, _width, _measurer) = (text, style, typeScale, width, measurer);
        _measured = measurer.Measure(text, style, typeScale, width, maxLines: 0);
    }

    /// <summary>
    /// Whether <paramref name="entry"/> draws its text on several lines. One that hides what is typed never does: its dots
    /// stand for the letters and its breaks alike, and no platform has such a field.
    /// </summary>
    public static bool Takes(TextEntry entry) => entry.Lines > 1 && !entry.Obscure;

    /// <summary>The lines of <paramref name="text"/>, kept on the field at <paramref name="at"/> as the ones it is drawn
    /// on. A frame that draws the same text the same way measures nothing.</summary>
    public static FieldLines Draw(Element? at, string text, TypeStyle style, TypeScale typeScale, float width,
        ITextMeasurer measurer)
    {
        var state = NodeStates.Find<FieldTextState>(at);
        if (state?.Lines is { } kept && kept.Text == text && kept._style == style && kept._typeScale == typeScale
            && kept._width == width && ReferenceEquals(kept._measurer, measurer)) return kept;
        var lines = new FieldLines(text, style, typeScale, width, measurer);
        if (state is not null) state.Lines = lines;
        return lines;
    }

    /// <summary>The lines <paramref name="text"/> takes in the field at <paramref name="at"/> as it was last drawn, or null
    /// for one no frame has drawn on several lines.</summary>
    public static FieldLines? Drawn(Element? at, string text) =>
        NodeStates.Find<FieldTextState>(at)?.Lines is not { } kept ? null
        : kept.Text == text ? kept
        : new FieldLines(text, kept._style, kept._typeScale, kept._width, kept._measurer);

    public string Text { get; }

    public int Count => _measured.Lines.Count;

    public MeasuredLine this[int line] => _measured.Lines[line];

    public float LineHeight => _measured.LineHeight;

    /// <summary>How tall the lines are, one under the other.</summary>
    public float Height => Count * LineHeight;

    public string TextOf(int line) => Text[this[line].Start..this[line].End];

    /// <summary>
    /// The line a caret at <paramref name="index"/> stands on. Where a wrap parts two lines, that index is the end of one
    /// and the start of the next, and it stands on the next unless it is <paramref name="upstream"/>: End leads there, and
    /// so does a press past the end of a wrapped line.
    /// </summary>
    public int LineAt(int index, bool upstream)
    {
        var line = Count - 1;
        while (line > 0 && this[line].Start > index) line--;
        return upstream && line > 0 && this[line].Start == index && this[line - 1].End == index ? line - 1 : line;
    }

    /// <summary>The line under <paramref name="y"/>, a distance from the top of the first one: the first above them all, and
    /// the last below.</summary>
    public int LineUnder(float y) => Math.Clamp((int)MathF.Floor(y / LineHeight), 0, Count - 1);

    /// <summary>
    /// The place in <paramref name="line"/> nearest to <paramref name="x"/>, a distance from its start, and whether it
    /// belongs to this line where a wrap ends it (<see cref="LineAt"/>).
    /// </summary>
    public (int Index, bool Upstream) IndexAt(int line, float x)
    {
        var stretch = this[line];
        var index = stretch.Start + Nearest(TextOf(line), x, Advance);
        return (index, Wraps(line) && index == stretch.End && index > stretch.Start);
    }

    /// <summary>Whether <paramref name="line"/> ends where the width did, and not at a break or at the text's end.</summary>
    public bool Wraps(int line) => line + 1 < Count && this[line + 1].Start == this[line].End;

    /// <summary>How far from the start of its line the caret at <paramref name="index"/> of <paramref name="line"/>
    /// stands.</summary>
    public float Across(int line, int index) =>
        Advance(Text[this[line].Start..Math.Clamp(index, this[line].Start, this[line].End)]);

    private float Advance(string text) => text.Length == 0
        ? 0 : _measurer.Measure(text, _style, _typeScale, float.PositiveInfinity, 1).Lines[0].Width;

    /// <summary>
    /// The boundary between two characters of <paramref name="text"/>, one line of it, NEAREST to <paramref name="x"/>, so a
    /// press on the right half of a letter lands after it, which is what every text field does and what makes a press feel
    /// aimed rather than approximate. Never inside a character of several code units (<see cref="TextElements"/>).
    /// </summary>
    /// <param name="text">The line's text.</param>
    /// <param name="x">The distance from the line's start, dp.</param>
    /// <param name="advance">How wide a stretch from the line's start is.</param>
    public static int Nearest(string text, float x, Func<string, float> advance)
    {
        if (text.Length == 0 || x <= 0) return 0;
        if (x >= advance(text)) return text.Length;

        // Binary search over prefix widths: proportional glyphs make "iii" and "WWW" different
        // widths at equal length, so a ratio of the total would land in the wrong place.
        var low = 0;
        var high = text.Length;
        while (low < high)
        {
            var mid = (low + high) / 2;
            if (advance(text[..(mid + 1)]) <= x) low = mid + 1;
            else high = mid;
        }
        // Nearest boundary rather than the one before: half a glyph either way.
        var before = advance(text[..low]);
        var after = advance(text[..Math.Min(low + 1, text.Length)]);
        var index = x - before > after - x && low < text.Length ? low + 1 : low;
        if (index == 0 || index == text.Length || TextElements.At(text, index) is var (start, end) && start == index) return index;
        return x - advance(text[..start]) > advance(text[..end]) - x ? end : start;
    }
}
