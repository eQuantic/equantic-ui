using System.Text.RegularExpressions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// ONE FAMILY'S BASELINE of the looks no slot moves (#2567), <c>Coverage/catalog-look/&lt;family&gt;.baseline.txt</c>. The
/// families are those of <c>CatalogCustomizationTests</c>, read from the <c>catalog-customization/</c> files' <c># owns:</c>
/// lines, so a component has one owner and that ownership is stated once. A file may also say <c># slots:</c>, the slot
/// records no component's <c>Style</c> names (the control ladder, the spreadsheet's, the sortable's) that this family owns.
/// <para>
/// A line is <c>Component  Node.Member  Value  reason</c>, <c>Component  draws no look  reason</c> or
/// <c>Record.Member  moves nothing  reason</c>, two spaces apart. The reason is the issue of the slice that moves it
/// (<c>#N</c>), or <c>kept:</c> and why the look is the component's own. The list may ONLY SHRINK: a line is written by
/// hand, and the update drops the lines the census no longer finds and never writes one.
/// </para>
/// </summary>
internal sealed class LookFamily
{
    /// <summary>A decided reason, from its first character: the issue that moves the look (<c>#N</c>), or <c>kept:</c> and why.</summary>
    public static readonly Regex Decided = new(@"^(kept: \S|#\d+(?:[: ]|$))", RegexOptions.CultureInvariant);

    private const string OwnsPrefix = "# owns:";
    private const string SlotsPrefix = "# slots:";

    private static readonly string[] Silences = ["moves nothing", "draws no look"];

    private LookFamily(string name, string path, HashSet<string> owns)
    {
        Name = name;
        Path = path;
        Owns = owns;
    }

    /// <summary>The file's name, which is the customization family's.</summary>
    public string Name { get; }

    /// <summary>The baseline file.</summary>
    public string Path { get; }

    /// <summary>The components the family owns, read from the customization baseline of the same name.</summary>
    public HashSet<string> Owns { get; }

    /// <summary>The slot records the file declares for the family.</summary>
    public HashSet<string> Slots { get; } = new(StringComparer.Ordinal);

    /// <summary>The lines by what they name.</summary>
    public Dictionary<string, LookLine> Lines { get; } = new(StringComparer.Ordinal);

    /// <summary>Lines that repeat a line above them.</summary>
    public List<string> Repeated { get; } = [];

    /// <summary>The folder of the customization baselines, whose files are the families.</summary>
    public static string Customization() =>
        System.IO.Path.Combine(ShrinkingBaseline.RepositoryRoot(), "tests", "eQuantic.UI.Web.Tests", "Coverage", "catalog-customization");

    /// <summary>The folder of these baselines.</summary>
    public static string Folder() =>
        System.IO.Path.Combine(ShrinkingBaseline.RepositoryRoot(), "tests", "eQuantic.UI.Native.Engine.Tests", "Coverage", "catalog-look");

    /// <summary>Every family: one per customization baseline, with the file of its looks, or none yet.</summary>
    public static IReadOnlyList<LookFamily> ReadAll(string? customization = null, string? looks = null) =>
        Directory.EnumerateFiles(customization ?? Customization(), "*.baseline.txt").Order(StringComparer.Ordinal)
            .Select(path => Read(path, looks ?? Folder())).ToList();

    private static LookFamily Read(string customization, string folder)
    {
        var name = System.IO.Path.GetFileName(customization);
        var owns = File.ReadLines(customization).Where(line => line.StartsWith(OwnsPrefix, StringComparison.Ordinal))
            .SelectMany(line => line[OwnsPrefix.Length..].Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .ToHashSet(StringComparer.Ordinal);
        var family = new LookFamily(name, System.IO.Path.Combine(folder, name), owns);
        if (!File.Exists(family.Path)) return family;

        var lines = File.ReadAllLines(family.Path);
        for (var index = 0; index < lines.Length; index++)
        {
            var line = lines[index];
            if (line.StartsWith(SlotsPrefix, StringComparison.Ordinal))
            {
                foreach (var record in line[SlotsPrefix.Length..].Split(' ', StringSplitOptions.RemoveEmptyEntries)) family.Slots.Add(record);
                continue;
            }
            if (line.Length == 0 || line.StartsWith('#')) continue;
            var parsed = Parse(line, index + 1);
            if (!family.Lines.TryAdd(parsed.Key, parsed)) family.Repeated.Add($"{name}:{index + 1}  {parsed.Key}");
        }
        return family;
    }

    /// <summary>A line's key, which is two fields when the second says what is silent and three otherwise, and its reason.</summary>
    public static LookLine Parse(string line, int number)
    {
        var fields = line.Split("  ", 4, StringSplitOptions.TrimEntries);
        var silent = fields.Length > 1 && Silences.Contains(fields[1]);
        var keyLength = silent ? 2 : 3;
        return new LookLine(string.Join("  ", fields.Take(keyLength)), string.Join("  ", fields.Skip(keyLength)), number);
    }

    /// <summary>Removes the lines whose key is not in <paramref name="found"/>, keeping every other line and its reason where it
    /// was. It never writes a line: the sentence that would justify one is the author's.</summary>
    public void Shrink(IReadOnlySet<string> found)
    {
        if (!File.Exists(Path)) return;
        var kept = File.ReadAllLines(Path)
            .Where(line => line.Length == 0 || line.StartsWith('#') || found.Contains(Parse(line, 0).Key));
        File.WriteAllText(Path, string.Join("\n", kept) + "\n");
    }
}
