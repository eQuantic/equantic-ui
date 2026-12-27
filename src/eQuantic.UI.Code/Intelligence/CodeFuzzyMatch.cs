namespace eQuantic.UI.Code;

/// <summary>
/// How well a typed PATTERN matches a WORD, and which of the word's characters it matched: the
/// filter of a completion list, and of anything else that narrows a list as a person types (a
/// command palette, a file picker). Written once, so a page and an IDE on Photon rank the same list
/// the same way.
/// <para>
/// The pattern's characters must appear in the word in order, case aside, and the first of them
/// where a part of the word starts: its first character, a character after a separator, or the
/// capital that begins a part of a camel-cased name. So <c>col</c> finds <c>Column</c>, <c>bc</c>
/// finds <c>BarChart</c>, <c>xh</c> finds <c>XmlHttp</c>, and <c>lum</c> finds nothing.
/// </para>
/// <para>
/// Of every way the pattern can be laid over the word, the best one counts. Each matched character
/// scores 1, one more when it is in the case it was typed in, 8 more on the word's first character,
/// 6 more where a part of the word starts, and 5 more right after the character matched before it;
/// each gap between two matched characters costs 3. So a run beats the same characters apart
/// (<c>col</c> ranks <c>Column</c> over <c>CopyLine</c>), and since the search goes through every
/// pattern character against every word character, <c>cou</c> over <c>ConsoleOutput</c> takes the
/// <c>Ou</c> that starts a part, not the first <c>o</c>.
/// </para>
/// <para>
/// A word typed whole is the word meant. It scores over any longer one the same characters lie on, whatever parts they start:
/// <c>if</c> is <c>if</c> before it is <c>IFormattable</c>. Of two that differ in case alone, the one in the case typed is first.
/// </para>
/// </summary>
public sealed record CodeFuzzyMatch(int Score, IReadOnlyList<int> Positions)
{
    // The search's two tables (see Of), kept between calls and grown when one needs more: a list
    // runs the search over its entries on every keystroke, and two new tables per entry were most of
    // what filtering allocated. One pair per thread, since a provider may filter off the UI thread;
    // every cell a call reads, it wrote first.
    [ThreadStatic] private static int[]? _score;
    [ThreadStatic] private static int[]? _from;

    /// <summary>
    /// The best way <paramref name="pattern"/> lies over <paramref name="word"/>, or null when it does
    /// not. An empty pattern matches every word, scoring nothing. With
    /// <paramref name="anywhere"/>, the first character may land anywhere: what a list uses to mark
    /// a label that was not the text it matched.
    /// </summary>
    public static CodeFuzzyMatch? Of(string pattern, string word, bool anywhere = false)
    {
        var m = pattern.Length;
        var n = word.Length;
        if (m == 0) return new CodeFuzzyMatch(0, []);
        if (m > n || !InOrder(pattern, word)) return null;
        if (m == n) return Whole(pattern, word);

        // score[i * n + j]: the best score of pattern[0..i] with pattern[i] on word[j], or -1 where it
        // cannot be. from[i * n + j]: where pattern[i - 1] lies on that best way.
        if (_score is null || _from is null || _score.Length < m * n)
        {
            _score = new int[m * n];
            _from = new int[m * n];
        }
        var score = _score;
        var from = _from;
        for (var i = 0; i < m; i++)
        {
            var typed = pattern[i];
            var lower = char.ToLowerInvariant(typed);
            // The best of the row above at least two characters back, and where: the match before
            // this one with a gap between them.
            var best = -1;
            var bestAt = -1;
            for (var j = 0; j < n; j++)
            {
                var at = i * n + j;
                score[at] = -1;
                from[at] = -1;
                if (i > 0 && j >= 2 && score[(i - 1) * n + j - 2] > best)
                {
                    best = score[(i - 1) * n + j - 2];
                    bestAt = j - 2;
                }
                if (j < i || char.ToLowerInvariant(word[j]) != lower) continue;

                var start = j == 0 || StartsPart(word, j);
                var gain = 1 + (word[j] == typed ? 1 : 0) + (j == 0 ? 8 : start ? 6 : 0);
                if (i == 0)
                {
                    if (start || anywhere) score[at] = gain;
                    continue;
                }
                var adjacent = j > 0 ? score[(i - 1) * n + j - 1] : -1;
                if (adjacent >= 0)
                {
                    score[at] = adjacent + gain + 5;
                    from[at] = j - 1;
                }
                if (best >= 0 && best + gain - 3 > score[at])
                {
                    score[at] = best + gain - 3;
                    from[at] = bestAt;
                }
            }
        }

        var last = (m - 1) * n;
        var end = -1;
        for (var j = m - 1; j < n; j++)
        {
            if (score[last + j] >= 0 && (end < 0 || score[last + j] > score[last + end])) end = j;
        }
        if (end < 0) return null;

        var positions = new int[m];
        var on = end;
        for (var i = m - 1; i >= 0; i--)
        {
            positions[i] = on;
            on = from[i * n + on];
        }
        return new CodeFuzzyMatch(score[last + end], positions);
    }

    /// <summary>The match of a word typed whole: one more than the most its characters score over a longer word, where each of
    /// them starts a part right after the one before, and one more for each in the case typed.</summary>
    private static CodeFuzzyMatch Whole(string pattern, string word)
    {
        var positions = new int[word.Length];
        var score = 10 + 13 * (word.Length - 1) + 1;
        for (var i = 0; i < word.Length; i++)
        {
            positions[i] = i;
            if (word[i] == pattern[i]) score++;
        }
        return new CodeFuzzyMatch(score, positions);
    }

    /// <summary>
    /// Whether <paramref name="pattern"/>, laid over <paramref name="word"/> by this match, is short for it: it begins the word
    /// and goes on character by character, or at the start of another part, as <c>Cons</c> and <c>bc</c> are for <c>Console</c>
    /// and <c>BarChart</c>. A pattern with a capital is in the case it was meant in, so <c>Named</c> is not short for
    /// <c>named</c>. It is what tells a word somebody shortened from another word whose characters are somewhere in this one.
    /// </summary>
    internal bool IsShort(string pattern, string word)
    {
        var cased = pattern.Any(char.IsUpper);
        for (var i = 0; i < Positions.Count; i++)
        {
            var at = Positions[i];
            if (cased && word[at] != pattern[i]) return false;
            if (i == 0 ? at != 0 : at != Positions[i - 1] + 1 && !StartsPart(word, at)) return false;
        }
        return true;
    }

    /// <summary>Whether the pattern's characters appear in the word in order, case aside: the cheap
    /// test that turns most of a long list away before the search costs anything.</summary>
    private static bool InOrder(string pattern, string word)
    {
        var i = 0;
        for (var j = 0; j < word.Length && i < pattern.Length; j++)
        {
            if (char.ToLowerInvariant(word[j]) == char.ToLowerInvariant(pattern[i])) i++;
        }
        return i == pattern.Length;
    }

    /// <summary>
    /// Whether a part of the word starts at <paramref name="j"/> (never 0, which is the word's own
    /// start): a letter or digit after a separator, a capital after a lower-case letter or a digit,
    /// or the last capital of a run that a lower-case letter follows (the <c>H</c> of
    /// <c>XMLHttp</c>).
    /// </summary>
    private static bool StartsPart(string word, int j)
    {
        var before = word[j - 1];
        var at = word[j];
        if (!char.IsLetterOrDigit(before)) return char.IsLetterOrDigit(at);
        if (!char.IsUpper(at)) return false;
        return !char.IsUpper(before) || (j + 1 < word.Length && char.IsLower(word[j + 1]));
    }
}
