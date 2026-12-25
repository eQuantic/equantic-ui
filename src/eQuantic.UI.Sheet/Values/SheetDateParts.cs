using System.Globalization;

namespace eQuantic.UI.Sheet;

/// <summary>
/// A date's text taken apart (#2212): its numbers, its words, and what stands between them.
/// </summary>
internal sealed class SheetDateParts
{
    /// <summary>What stands after each number and each word, in the text's order.</summary>
    private readonly List<string> _marks = new();

    private string _lead = "";

    private SheetDateParts()
    {
    }

    /// <summary>The runs of digits.</summary>
    public List<string> Numbers { get; } = new();

    /// <summary>The runs of letters.</summary>
    public List<string> Words { get; } = new();

    /// <summary>Whether something that is no space stands before the first number or word.</summary>
    public bool HasLead => _lead.Trim().Length > 0;

    /// <summary>How many numbers stand before the last word.</summary>
    public int WordAt { get; private set; }

    /// <summary>What stands after the last number or word, without the spaces around it.</summary>
    public string Tail => _marks.Count == 0 ? "" : _marks[_marks.Count - 1].Trim();

    public static SheetDateParts Of(string text)
    {
        var parts = new SheetDateParts();
        var at = 0;
        while (at < text.Length)
        {
            var from = at;
            if (SheetClock.IsDigit(text[at]))
            {
                var digits = SheetClock.Digits(text, at);
                at += digits.Length;
                parts.Numbers.Add(digits);
            }
            else if (IsOfAWord(text[at]))
            {
                while (at < text.Length && IsOfAWord(text[at])) at++;
                parts.Words.Add(text.Substring(from, at - from));
                parts.WordAt = parts.Numbers.Count;
            }
            from = at;
            while (at < text.Length && !SheetClock.IsDigit(text[at]) && !IsOfAWord(text[at])) at++;
            var mark = text.Substring(from, at - from);
            if (parts.Numbers.Count + parts.Words.Count == 0) parts._lead = mark;
            else parts._marks.Add(mark);
        }
        return parts;
    }

    /// <summary>What stands after the part at <paramref name="index"/>, counted from 0 among the numbers and the words.</summary>
    public string MarkAfter(int index) => _marks[index];

    /// <summary>Whether the parts are a date's: nothing before the first, and one mark of a date between each two, with
    /// spaces around it or none.</summary>
    public bool AreMarked(string separator)
    {
        if (HasLead) return false;
        for (var i = 0; i < _marks.Count - 1; i++)
            if (!IsMark(_marks[i].Trim(), separator)) return false;
        return true;
    }

    /// <summary>Whether <paramref name="mark"/> is one a date is written with: a slash, a hyphen, or the culture's
    /// own.</summary>
    public static bool IsMark(string mark, string separator) =>
        mark == "/" || mark == "-" || mark == Plain(separator).Trim();

    /// <summary>Whether <paramref name="c"/> is of a word: a letter, or a sign written over, under or beside one, as the
    /// vowels of Hindi, Tamil and Khmer are.</summary>
    public static bool IsOfAWord(char c) =>
        char.IsLetter(c) || char.GetUnicodeCategory(c) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;

    /// <summary><paramref name="text"/> without the marks nobody sees that say which way it runs, which Arabic's short date
    /// holds, and with the space a line does not break at, which many a culture writes, as the space a person types.</summary>
    public static string Plain(string text) => text
        .Replace("\u200E", "").Replace("\u200F", "").Replace("\u061C", "")
        .Replace('\u00A0', ' ').Replace('\u202F', ' ');
}
