using System.Text;

namespace eQuantic.UI.Web.Tests.Coverage.Repetition;

/// <summary>
/// Finds the code that is written in more than one place: a window of <see cref="WindowSize"/>
/// consecutive lines of code (the lines <see cref="ICodeLines"/> yields, so blank lines, comments and
/// imports are not between them) that appears twice, in two files or twice in one at least a window
/// apart.
/// <para>
/// Two windows are the same when their tokens are, line by line, as written, whitespace aside, OR
/// when they are once a token the file declares as a local (see <see cref="CodeToken.IsLocal"/>) is
/// read by the order it first appears in the window, not by its spelling, so renaming a variable does
/// not hide a copy. Both readings are tried because a name is a local where the file declares it
/// anywhere and the reading is per file: a property that one file also uses as a parameter's name
/// would otherwise differ from the same property in a file that does not. That is all the
/// normalization there is.
/// </para>
/// <para>
/// <see cref="RepeatedPair.Windows"/> counts the windows of the first file that are written again
/// in the second (or, for a file with itself, later in it).
/// </para>
/// </summary>
public sealed class RepeatedWindows
{
    public const int WindowSize = 6;

    public IReadOnlyList<RepeatedPair> Find(IReadOnlyDictionary<string, IReadOnlyList<CodeLine>> files)
    {
        var paths = files.Keys.OrderBy(path => path, StringComparer.Ordinal).ToArray();
        var matches = new SortedDictionary<(int A, int B), SortedDictionary<int, int>>();
        foreach (var places in Index(files, paths, normalize: false).Values.Concat(Index(files, paths, normalize: true).Values))
        {
            if (places.Count < 2) continue;
            foreach (var inA in places.GroupBy(place => place.File))
            {
                var others = places.Where(place => place.File > inA.Key).GroupBy(place => place.File);
                foreach (var inB in others)
                    foreach (var place in inA)
                        Record(matches, inA.Key, inB.Key, place.Index, inB.First().Index);

                foreach (var place in inA)
                {
                    var later = inA.Where(other => other.Index >= place.Index + WindowSize).Select(other => (int?)other.Index).FirstOrDefault();
                    if (later is not null) Record(matches, inA.Key, inA.Key, place.Index, later.Value);
                }
            }
        }

        return matches.Select(pair => new RepeatedPair(
                paths[pair.Key.A], paths[pair.Key.B], pair.Value.Count,
                Blocks(paths[pair.Key.A], files[paths[pair.Key.A]], paths[pair.Key.B], files[paths[pair.Key.B]], pair.Value)))
            .ToList();
    }

    /// <summary>Every window of every file, by its key, in file and line order.</summary>
    private static Dictionary<string, List<(int File, int Index)>> Index(
        IReadOnlyDictionary<string, IReadOnlyList<CodeLine>> files, string[] paths, bool normalize)
    {
        var seen = new Dictionary<string, List<(int File, int Index)>>(StringComparer.Ordinal);
        for (var file = 0; file < paths.Length; file++)
        {
            var lines = files[paths[file]];
            for (var index = 0; index + WindowSize <= lines.Count; index++)
            {
                var key = KeyOf(lines, index, normalize);
                if (!seen.TryGetValue(key, out var places)) seen[key] = places = [];
                places.Add((file, index));
            }
        }

        return seen;
    }

    private static void Record(SortedDictionary<(int A, int B), SortedDictionary<int, int>> matches,
        int a, int b, int indexA, int indexB)
    {
        if (!matches.TryGetValue((a, b), out var windows)) matches[(a, b)] = windows = [];
        if (!windows.TryGetValue(indexA, out var known) || indexB < known) windows[indexA] = indexB;
    }

    /// <summary>The window's key: its tokens, line by line, and with <paramref name="normalize"/> each local named by where it first appears in the window.</summary>
    private static string KeyOf(IReadOnlyList<CodeLine> lines, int start, bool normalize)
    {
        var key = new StringBuilder();
        var locals = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = start; i < start + WindowSize; i++)
        {
            foreach (var token in lines[i].Tokens)
            {
                if (normalize && token.IsLocal)
                {
                    if (!locals.TryGetValue(token.Text, out var order)) locals[token.Text] = order = locals.Count;
                    key.Append('$').Append(order);
                }
                else key.Append(token.Text);

                key.Append(' ');
            }

            key.Append('\n');
        }

        return key.ToString();
    }

    /// <summary>Joins windows that are neighbours in both files into one block.</summary>
    private static IReadOnlyList<RepeatedBlock> Blocks(string pathA, IReadOnlyList<CodeLine> linesA,
        string pathB, IReadOnlyList<CodeLine> linesB, SortedDictionary<int, int> matches)
    {
        var blocks = new List<RepeatedBlock>();
        foreach (var (indexA, indexB) in matches)
        {
            if (matches.TryGetValue(indexA - 1, out var before) && before == indexB - 1) continue;
            var run = 1;
            while (matches.TryGetValue(indexA + run, out var after) && after == indexB + run) run++;
            var last = WindowSize - 1 + run - 1;
            blocks.Add(new RepeatedBlock(
                pathA, linesA[indexA].Number, linesA[indexA + last].Number,
                pathB, linesB[indexB].Number, linesB[indexB + last].Number));
        }

        return blocks;
    }
}
