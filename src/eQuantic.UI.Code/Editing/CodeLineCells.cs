using System.Globalization;

namespace eQuantic.UI.Code;

/// <summary>
/// Where one line of code lands on the grid, element by element. A document COLUMN is an offset in
/// the line's UTF-16 text, and a CELL is one advance of the mono face on screen. They are the same
/// number only while every character is one unit long and one cell wide, which a tab, a wide
/// character, an emoji or a combining mark is not:
/// <list type="bullet">
/// <item>a tab runs to the next stop, a multiple of the indent width;</item>
/// <item>an East Asian wide or fullwidth character, and an emoji, takes two cells;</item>
/// <item>Hangul takes two for each block it is drawn as, a whole syllable or a letter that joins none;</item>
/// <item>a text element (an extended grapheme cluster, UAX #29) is never split: its marks, joiners,
/// modifiers and the second half of a surrogate pair take no cell of their own, and no caret stops
/// inside it.</item>
/// </list>
/// What a language service says inside the line (<see cref="CodeInlayHint"/>, #1124) takes cells and no column: it stands
/// between two elements, the text after it is drawn that much further, and no caret stops in it. So a boundary has a cell
/// where the text before it ends (<see cref="EndOf"/>), one where the text after it begins (<see cref="StartOf"/>), and one
/// the caret stands at (<see cref="CellOf"/>). With no hint there the three are one.
/// <para>
/// The engine places carets and selections through this, the block draws the cells it names, and a
/// click is its inverse, so the three agree (defect 12 of <c>docs/CODE-EDITOR-PLAN.md</c>).
/// </para>
/// </summary>
public sealed class CodeLineCells
{
    /// <summary>Where each element begins, and the line's length last.</summary>
    private readonly int[] _columns;

    /// <summary>The cell each element begins at, and the line's width last.</summary>
    private readonly int[] _cells;

    /// <summary>The cell the text before each element ends at: <see cref="_cells"/> itself with no hint.</summary>
    private readonly int[] _ends;

    /// <summary>The cell a caret before each element stands at: <see cref="_cells"/> itself with no hint.</summary>
    private readonly int[] _carets;

    /// <summary>Maps <paramref name="text"/>, with the <paramref name="hints"/> that stand in it, in the order of their
    /// columns.</summary>
    public CodeLineCells(string text, int tabSize, IReadOnlyList<CodeInlayHint>? hints = null)
    {
        Text = text;
        TabSize = Math.Max(1, tabSize);
        Hints = hints ?? [];
        var starts = StringInfo.ParseCombiningCharacters(text);
        var hinted = Hints.Count > 0;
        _columns = new int[starts.Length + 1];
        _cells = new int[starts.Length + 1];
        _ends = hinted ? new int[starts.Length + 1] : _cells;
        _carets = hinted ? new int[starts.Length + 1] : _cells;
        // The text's own cells, which its tab stops are counted in, and the ones the hints so far took.
        var cell = 0;
        var said = 0;
        var next = 0;
        for (var i = 0; i <= starts.Length; i++)
        {
            var start = i < starts.Length ? starts[i] : text.Length;
            _columns[i] = start;
            _ends[i] = cell + said;
            _carets[i] = cell + said;
            // One at a column inside an element stands after it.
            while (next < Hints.Count && Hints[next].Position.Column <= start)
            {
                said += Hints[next].Cells;
                if (Hints[next].IsAboutWhatFollows(start > 0 ? text[start - 1] : ' ', start < text.Length ? text[start] : ' '))
                    _carets[i] = cell + said;
                next++;
            }
            _cells[i] = cell + said;
            if (i < starts.Length)
                cell += ElementWidth(text, start, i + 1 < starts.Length ? starts[i + 1] : text.Length, cell);
        }
    }

    /// <summary>The line this maps.</summary>
    public string Text { get; }

    /// <summary>How many cells apart the tab stops are.</summary>
    public int TabSize { get; }

    /// <summary>What stands in the line that is no text of it, in the order of the columns.</summary>
    public IReadOnlyList<CodeInlayHint> Hints { get; }

    /// <summary>The same line with no hint in it: what an indent and a column a person types are counted on.</summary>
    public CodeLineCells WithoutHints => Hints.Count == 0 ? this : new CodeLineCells(Text, TabSize);

    /// <summary>How many cells the whole line takes, its hints among them.</summary>
    public int Width => _cells[_cells.Length - 1];

    /// <summary>How many text elements the line has.</summary>
    public int Count => _columns.Length - 1;

    /// <summary>The element at <paramref name="index"/>, its columns and its cells.</summary>
    public CodeCell ElementAt(int index) =>
        new(_columns[index], _columns[index + 1], _cells[index], _ends[index + 1] - _cells[index]);

    /// <summary>
    /// The cell a caret before <paramref name="column"/> sits at. A column inside an element, which
    /// no caret should hold, counts as the element's start, and past the end is the line's end. Where hints stand, the caret
    /// is by the text they are about: after the last one about the text that follows, and before them all when none is.
    /// </summary>
    public int CellOf(int column) => At(_carets, column);

    /// <summary>The cell the character at <paramref name="column"/> begins at, past any hint before it: where a stretch of
    /// the line that starts there starts to be drawn.</summary>
    public int StartOf(int column) => At(_cells, column);

    /// <summary>The cell the character before <paramref name="column"/> ends at, short of any hint after it: where a stretch
    /// of the line that ends there stops being drawn.</summary>
    public int EndOf(int column) => At(_ends, column);

    private int At(int[] cells, int column)
    {
        if (column >= Text.Length) return cells[cells.Length - 1];
        return cells[column <= 0 ? 0 : IndexOf(column)];
    }

    /// <summary>
    /// The column nearest to <paramref name="cell"/>, always on an element's boundary: a point in
    /// the left half of an element lands before it, in the right half after it, so a click on a tab
    /// or a wide character goes to the nearer of its two sides. A point on a hint lands on the hint's
    /// own column. Past the end, the end.
    /// </summary>
    public int ColumnAt(float cell)
    {
        if (cell <= 0) return 0;
        for (var i = 0; i < Count; i++)
        {
            var from = _cells[i];
            var to = _ends[i + 1];
            if (cell < from) return _columns[i];
            if (cell < to) return cell - from <= (to - from) / 2f ? _columns[i] : _columns[i + 1];
        }
        return Text.Length;
    }

    /// <summary>
    /// The column of the text element drawn on <paramref name="cell"/>, or -1 on a hint and past the line's last cell:
    /// what a pointer resting there is over. A click asks the nearer side of an element instead
    /// (<see cref="ColumnAt"/>), because a caret goes between characters and a hover is about one.
    /// </summary>
    public int ColumnUnder(float cell)
    {
        if (cell < 0) return -1;
        for (var i = 0; i < Count; i++)
            if (cell < _ends[i + 1]) return cell < _cells[i] ? -1 : _columns[i];
        return -1;
    }

    /// <summary>The boundary after <paramref name="column"/>: where → and Delete go.</summary>
    public int Next(int column)
    {
        if (column >= Text.Length) return Text.Length;
        if (column < 0) return 0;
        return _columns[IndexOf(column) + 1];
    }

    /// <summary>The boundary before <paramref name="column"/>: where ← and Backspace go.</summary>
    public int Previous(int column)
    {
        if (column <= 0) return 0;
        if (column > Text.Length) return Text.Length;
        var index = IndexOf(column);
        return _columns[index] == column ? _columns[Math.Max(0, index - 1)] : _columns[index];
    }

    /// <summary>
    /// How many cells <paramref name="text"/> takes, without building its map when it does not have
    /// to: a line of ASCII and tabs, which is nearly every line of code, is counted as it is read,
    /// and only a line with anything else is segmented. A block measures the widest line of the whole
    /// FILE on every build, which is why this is not simply <c>new CodeLineCells(...).Width</c>.
    /// </summary>
    public static int WidthOf(string text, int tabSize)
    {
        var stop = Math.Max(1, tabSize);
        var cell = 0;
        foreach (var c in text)
        {
            if (c == '\t') cell += stop - cell % stop;
            else if (c < (char)0x80) cell++;
            else return new CodeLineCells(text, tabSize).Width;
        }
        return cell;
    }

    /// <summary>The element <paramref name="column"/> falls in: the last one beginning at or before
    /// it, so a column inside an element names that element.</summary>
    public int IndexOf(int column)
    {
        var low = 0;
        var high = Count;
        while (low < high)
        {
            var middle = (low + high + 1) / 2;
            if (_columns[middle] <= column) low = middle;
            else high = middle - 1;
        }
        return Math.Min(low, Count - 1);
    }

    /// <summary>
    /// How many cells the element from <paramref name="start"/> to <paramref name="end"/> takes when
    /// it begins at <paramref name="cell"/> (a tab's width depends on where it begins). The width is
    /// the CLUSTER's: a skin tone, an emoji presentation selector or a second regional indicator
    /// makes the element an emoji, drawn two cells wide whatever its first character is alone. It was
    /// read from the first character, so ✌🏻 took one cell and drew two.
    /// </summary>
    private int ElementWidth(string text, int start, int end, int cell)
    {
        var first = text[start];
        if (first == '\t') return TabSize - cell % TabSize;
        // A pair, read as one code point; anything else, as the unit it is. A lone high surrogate
        // before a mark is one element to .NET, and reading a pair from the two threw.
        var codePoint = start + 1 < end && char.IsSurrogatePair(first, text[start + 1])
            ? char.ConvertToUtf32(first, text[start + 1])
            : (int)first;
        // An element that BEGINS with a mark (at the start of a line, or after a tab) has no advance
        // of its own when the mark is nonspacing or enclosing: it combines with whatever is drawn
        // before it. A spacing mark has one, by definition. Asked before the wide table, which takes
        // in the marks of the blocks it spans (the voiced sound mark is East Asian Wide).
        if (codePoint >= 0x0300)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(codePoint);
            if (category is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark) return 0;
        }
        if (IsHangul(codePoint)) return 2 * HangulBlocks(text, start, end);
        if (IsWide(codePoint)) return 2;
        for (var i = start + 1; i < end; i++)
        {
            var c = text[i];
            if (c == '\uFE0F') return 2;                                  // emoji presentation
            if (c == '\uD83C' && i + 1 < end && text[i + 1] >= '\uDFFB' && text[i + 1] <= '\uDFFF')
                return 2;                                                 // U+1F3FB..U+1F3FF, a skin tone
        }
        if (codePoint >= 0x1F1E6 && codePoint <= 0x1F1FF && end - start >= 4) return 2;   // a flag
        return IsZeroWidth(codePoint) ? 0 : 1;
    }

    /// <summary>Whether a character is Hangul an element is built of: a syllable, or one of its conjoining letters.</summary>
    private static bool IsHangul(int codePoint) =>
        IsLeading(codePoint) || IsVowel(codePoint) || IsFinal(codePoint) || IsSyllable(codePoint);

    private static bool IsLeading(int codePoint) => codePoint is (>= 0x1100 and <= 0x115F) or (>= 0xA960 and <= 0xA97C);

    private static bool IsVowel(int codePoint) => codePoint is (>= 0x1160 and <= 0x11A7) or (>= 0xD7B0 and <= 0xD7C6);

    private static bool IsFinal(int codePoint) => codePoint is (>= 0x11A8 and <= 0x11FF) or (>= 0xD7CB and <= 0xD7FB);

    private static bool IsSyllable(int codePoint) => codePoint is >= 0xAC00 and <= 0xD7A3;

    /// <summary>
    /// How many blocks the Hangul from <paramref name="start"/> to <paramref name="end"/> is drawn as. Unicode makes one
    /// element of every run of conjoining letters, and a font joins only a syllable's: one consonant, one vowel after it and
    /// one final after that. Each letter that joins no syllable is drawn alone, as wide as a syllable: between 1 and 1.82
    /// cells of the face on macOS, Windows and Linux, in Chromium and in Firefox (#860), so each block takes two. The vowel
    /// filler (U+1160) is drawn as nothing, and one with no consonant before it is no block.
    /// </summary>
    private static int HangulBlocks(string text, int start, int end)
    {
        var blocks = 0;
        var takesVowel = false;
        var takesFinal = false;
        for (var i = start; i < end; i++)
        {
            var c = (int)text[i];
            if (!IsHangul(c)) continue;   // a mark on it, or a joiner
            var joinsAsVowel = takesVowel && IsVowel(c);
            var joinsAsFinal = takesFinal && IsFinal(c);
            if (!joinsAsVowel && !joinsAsFinal && c != 0x1160) blocks++;
            takesVowel = IsLeading(c);
            takesFinal = joinsAsVowel || (IsSyllable(c) && (c - 0xAC00) % 28 == 0);
        }
        return blocks;
    }

    /// <summary>
    /// Whether a character takes two cells: East Asian Wide and Fullwidth, which since Unicode 9 takes
    /// in every emoji drawn as an emoji by default. Neither .NET nor JavaScript exposes the property,
    /// so it is written here, as terminals and editors write it, and <c>CellWidthOracleTests</c>
    /// compares it with the SDK's own embedded Bun (<c>Bun.stringWidth</c>) for every assigned
    /// character: a range bridges only characters that never begin an element (unassigned, marks,
    /// private use). It follows the Unicode that Bun does, 17 since Bun 1.4.3, which made the Yijing
    /// and Tai Xuan Jing symbols and the counting rods wide and added the newest emoji. The block
    /// draws a wide element in a box two cells wide, so a font that disagrees by a little cannot move
    /// the rest of the line off the grid.
    /// </summary>
    public static bool IsWide(int codePoint) =>
        codePoint is
        (>= 0x1100 and <= 0x115F) or (>= 0x231A and <= 0x231B) or (>= 0x2329 and <= 0x232A)
        or (>= 0x23E9 and <= 0x23EC) or 0x23F0 or 0x23F3 or (>= 0x25FD and <= 0x25FE)
        or (>= 0x2614 and <= 0x2615) or (>= 0x2630 and <= 0x2637) or (>= 0x2648 and <= 0x2653)
        or 0x267F or (>= 0x268A and <= 0x268F) or 0x2693 or 0x26A1
        or (>= 0x26AA and <= 0x26AB) or (>= 0x26BD and <= 0x26BE) or (>= 0x26C4 and <= 0x26C5)
        or 0x26CE or 0x26D4 or 0x26EA or (>= 0x26F2 and <= 0x26F3) or 0x26F5 or 0x26FA or 0x26FD
        or 0x2705 or (>= 0x270A and <= 0x270B) or 0x2728 or 0x274C or 0x274E
        or (>= 0x2753 and <= 0x2755) or 0x2757 or (>= 0x2795 and <= 0x2797) or 0x27B0 or 0x27BF
        or (>= 0x2B1B and <= 0x2B1C) or 0x2B50 or 0x2B55 or (>= 0x2E80 and <= 0x303E)
        or (>= 0x3041 and <= 0x31E5) or (>= 0x31EF and <= 0x3247) or (>= 0x3250 and <= 0xA4C6)
        or (>= 0xA960 and <= 0xA97C) or (>= 0xAC00 and <= 0xD7A3)
        or (>= 0xF900 and <= 0xFAD9) or (>= 0xFE10 and <= 0xFE6B) or (>= 0xFF01 and <= 0xFF60)
        or (>= 0xFFE0 and <= 0xFFE6) or (>= 0x16FE0 and <= 0x16FE3) or (>= 0x16FF2 and <= 0x16FF6)
        or (>= 0x17000 and <= 0x18CD5) or (>= 0x18CFF and <= 0x18D1E) or (>= 0x18D80 and <= 0x18DF2)
        or (>= 0x1AFF0 and <= 0x1B2FB) or (>= 0x1D300 and <= 0x1D376) or 0x1F004 or 0x1F0CF or 0x1F18E
        or (>= 0x1F191 and <= 0x1F19A) or (>= 0x1F200 and <= 0x1F320)
        or (>= 0x1F32D and <= 0x1F335) or (>= 0x1F337 and <= 0x1F37C)
        or (>= 0x1F37E and <= 0x1F393) or (>= 0x1F3A0 and <= 0x1F3CA)
        or (>= 0x1F3CF and <= 0x1F3D3) or (>= 0x1F3E0 and <= 0x1F3F0) or 0x1F3F4
        or (>= 0x1F3F8 and <= 0x1F43E) or 0x1F440 or (>= 0x1F442 and <= 0x1F4FC)
        or (>= 0x1F4FF and <= 0x1F53D) or (>= 0x1F54B and <= 0x1F54E)
        or (>= 0x1F550 and <= 0x1F567) or 0x1F57A or (>= 0x1F595 and <= 0x1F596) or 0x1F5A4
        or (>= 0x1F5FB and <= 0x1F64F) or (>= 0x1F680 and <= 0x1F6C5) or 0x1F6CC
        or (>= 0x1F6D0 and <= 0x1F6D2) or (>= 0x1F6D5 and <= 0x1F6D8)
        or (>= 0x1F6DC and <= 0x1F6DF) or (>= 0x1F6EB and <= 0x1F6EC)
        or (>= 0x1F6F4 and <= 0x1F6FC) or (>= 0x1F7E0 and <= 0x1F7F0)
        or (>= 0x1F90C and <= 0x1F93A) or (>= 0x1F93C and <= 0x1F945)
        or (>= 0x1F947 and <= 0x1F9FF) or (>= 0x1FA70 and <= 0x1FAF8) or (>= 0x20000 and <= 0x33479);

    /// <summary>
    /// Whether a character takes NO cell: the zero-width space and joiners, the direction marks, the
    /// directional embeddings, overrides and isolates, the word joiner and invisible operators, the
    /// byte-order mark, the soft hyphen, the Hangul vowel filler, and the format characters that are
    /// drawn only as part of what follows them. Compared with the same oracle as
    /// <see cref="IsWide"/>, which parts from this in one place: it counts every Hangul vowel and
    /// final as no cell. That is what one takes after its consonant, and Hangul is counted by its
    /// blocks before this is asked.
    /// </summary>
    public static bool IsZeroWidth(int codePoint) =>
        codePoint is
        0xAD or (>= 0x600 and <= 0x605) or 0x61C or 0x6DD or 0x70F or 0x8E2 or 0x1160 or 0x180E
        or (>= 0x200B and <= 0x200F) or (>= 0x202A and <= 0x202E) or (>= 0x2060 and <= 0x206F)
        or 0xFEFF or (>= 0x1BCA0 and <= 0x1BCA3) or (>= 0x1D173 and <= 0x1D17A)
        or (>= 0xE0001 and <= 0xE007F);
}
