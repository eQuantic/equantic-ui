namespace eQuantic.UI.Web.Tests.Coverage.Repetition;

/// <summary>
/// The repetition the tree already holds, one line per pair of files: <c>fileA  fileB  windows  reason</c>
/// (two spaces between the fields), the same file twice for a file that repeats itself. A reviewer
/// reads pairs and a count, never a hash. The list may only SHRINK: a pair that is not in it, or
/// that shares more windows than it records, is a copy somebody just wrote.
/// </summary>
public sealed class RepetitionBaseline(string path)
{
    /// <summary>What a fresh entry says until somebody decides: measured, not judged.</summary>
    public const string Unjudged = "not looked at yet";

    /// <summary>How many blocks a failure names; the rest are counted.</summary>
    private const int BlocksShown = 5;

    public IReadOnlyDictionary<(string FileA, string FileB), (int Windows, string Reason)> Entries { get; } = Read(path);

    public RepetitionVerdict Judge(IReadOnlyList<RepeatedPair> measured)
    {
        var now = measured.ToDictionary(pair => (pair.FileA, pair.FileB));
        var unlisted = new List<string>();
        var grown = new List<string>();
        foreach (var pair in measured)
        {
            if (!Entries.TryGetValue((pair.FileA, pair.FileB), out var entry))
                unlisted.Add($"{Describe(pair)} — {pair.Windows} window(s), not in the baseline{Blocks(pair)}");
            else if (pair.Windows > entry.Windows)
                grown.Add($"{Describe(pair)} — {entry.Windows} -> {pair.Windows} window(s){Blocks(pair)}");
        }

        var shrunk = Entries
            .Where(entry => !now.TryGetValue(entry.Key, out var pair) || pair.Windows < entry.Value.Windows)
            .Select(entry => $"{entry.Key.FileA}  {entry.Key.FileB}  {entry.Value.Windows} -> "
                + (now.TryGetValue(entry.Key, out var pair) ? pair.Windows.ToString() : "gone"))
            .Order(StringComparer.Ordinal).ToList();

        var unexplained = Entries.Where(entry => entry.Value.Reason.Length == 0)
            .Select(entry => $"{entry.Key.FileA}  {entry.Key.FileB}")
            .Order(StringComparer.Ordinal).ToList();

        return new RepetitionVerdict(unlisted, grown, shrunk, unexplained);
    }

    /// <summary>
    /// Writes the baseline from the measurement, carrying every reason across. Only a removal may be
    /// written: a pair that is new, or has grown, is a copy to remove, and the regenerator never
    /// writes the sentence that would excuse it.
    /// </summary>
    public void Regenerate(IReadOnlyList<RepeatedPair> measured)
    {
        var verdict = Judge(measured);
        if (!verdict.HoldsNothingNew)
            throw new InvalidOperationException(
                "The baseline is regenerated for a removal only; these are new:\n  "
                + string.Join("\n  ", verdict.Unlisted.Concat(verdict.Grown)));

        var entries = measured.OrderBy(pair => pair.FileA, StringComparer.Ordinal)
            .ThenBy(pair => pair.FileB, StringComparer.Ordinal)
            .Select(pair => $"{pair.FileA}  {pair.FileB}  {pair.Windows}  {Entries[(pair.FileA, pair.FileB)].Reason}");
        File.WriteAllText(path,
            string.Join("\n", File.ReadAllLines(path).TakeWhile(line => line.StartsWith('#')))
            + "\n" + string.Join("\n", entries) + "\n");
    }

    private static string Describe(RepeatedPair pair) =>
        pair.FileA == pair.FileB ? $"{pair.FileA} repeats itself" : $"{pair.FileA} and {pair.FileB}";

    private static string Blocks(RepeatedPair pair) =>
        ":\n    " + string.Join("\n    ", pair.Blocks.Take(BlocksShown))
        + (pair.Blocks.Count > BlocksShown ? $"\n    … and {pair.Blocks.Count - BlocksShown} more block(s)" : "");

    private static Dictionary<(string, string), (int, string)> Read(string path)
    {
        var entries = new Dictionary<(string, string), (int, string)>();
        foreach (var line in File.ReadAllLines(path))
        {
            if (line.Length == 0 || line.StartsWith('#')) continue;
            var fields = line.Split("  ", 4, StringSplitOptions.TrimEntries);
            entries[(fields[0], fields[1])] = (int.Parse(fields[2]), fields.Length > 3 ? fields[3] : "");
        }

        return entries;
    }
}
