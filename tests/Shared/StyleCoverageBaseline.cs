using System.Text.RegularExpressions;

namespace eQuantic.UI.Tests;

/// <summary>
/// The members one realizer does not draw, in a file that may ONLY SHRINK (#2527): one entry a line, a member's path
/// or a path ending in <c>.*</c> for everything under it, then two spaces and the reason, which opens with its kind:
/// <list type="bullet">
/// <item><c>fence #N:</c> the SDK does not draw it yet, and issue N closes it;</item>
/// <item><c>ladder:</c> the target's platform cannot, with the evidence in the same line;</item>
/// <item><c>unprobed:</c> a node of rule 3 the suite has no stage for yet.</item>
/// </list>
/// A line is written by hand. The update (<c>EQ_UPDATE_STYLE_COVERAGE=1</c>) keeps the reasons of the lines that
/// still occur, drops the rest, and never writes one.
/// </summary>
internal sealed partial class StyleCoverageBaseline
{
    private readonly string _path;
    private readonly List<string> _header;

    private StyleCoverageBaseline(string path, List<string> header, Dictionary<string, string> entries)
    {
        _path = path;
        _header = header;
        Entries = entries;
    }

    /// <summary>Each entry and its reason, in the file's order.</summary>
    public IReadOnlyDictionary<string, string> Entries { get; }

    /// <summary>The baseline at <paramref name="path"/>; an absent file is an empty baseline.</summary>
    public static StyleCoverageBaseline Read(string path)
    {
        var header = new List<string>();
        var entries = new Dictionary<string, string>(StringComparer.Ordinal);
        if (File.Exists(path))
            foreach (var line in File.ReadLines(path))
            {
                if (line.StartsWith('#'))
                {
                    if (entries.Count == 0) header.Add(line);
                    continue;
                }
                if (line.Length == 0) continue;
                var split = line.IndexOf("  ", StringComparison.Ordinal);
                if (split < 0) entries[line] = "";
                else entries[line[..split]] = line[(split + 2)..];
            }
        return new StyleCoverageBaseline(path, header, entries);
    }

    /// <summary>True when the entry <paramref name="entry"/> covers the member path <paramref name="path"/>: the same
    /// path, or a <c>.*</c> entry whose stem the path starts with, followed by a member, a value, an element or a kind.</summary>
    public static bool Covers(string entry, string path)
    {
        if (!entry.EndsWith(".*", StringComparison.Ordinal)) return entry == path;
        var stem = entry[..^2];
        return path.Length > stem.Length && path.StartsWith(stem, StringComparison.Ordinal) && path[stem.Length] is '.' or '=' or '[' or ':';
    }

    /// <summary>The kind a reason opens with (<c>fence</c>, <c>ladder</c> or <c>unprobed</c>), or null when it opens with
    /// none of them in the form each takes.</summary>
    public static string? KindOf(string reason) => Kind().Match(reason) is { Success: true } match ? match.Groups["kind"].Value : null;

    /// <summary>The file again, with only the entries <paramref name="kept"/>.</summary>
    public void Keep(IReadOnlySet<string> kept) =>
        File.WriteAllLines(_path, _header.Concat(Entries.Where(pair => kept.Contains(pair.Key))
            .Select(pair => $"{pair.Key}  {pair.Value}")));

    [GeneratedRegex(@"^(?<kind>fence) #\d+: \S|^(?<kind>ladder): \S|^(?<kind>unprobed): \S")]
    private static partial Regex Kind();
}
