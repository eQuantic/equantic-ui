// Writes src/eQuantic.UI.Primitives/Text/CldrDayNames.cs, the short day names a calendar heads its
// columns with, from ONE pinned CLDR (#2032). It is that file's only writer: the file is committed and
// never edited by hand, and running this again with the same pins writes it byte for byte.
//
// Why a table at all: .NET answers DateTimeFormatInfo.ShortestDayNames from the HOST's globalization
// data, CLDR's short width on macOS and Linux ("Su", "dom.") and its narrow width on Windows ("S",
// "D"), so the same app headed its calendar two ways depending on where it was served. The SDK now
// carries the one width it means, read from the release pinned below on every host.
//
// The data is the npm packages unicode-org publishes for each CLDR release, pinned by version AND by
// the sha512 integrity npm records for them, and refused on a mismatch:
//   cldr-dates-full  main/<locale>/ca-gregorian.json  dates.calendars.gregorian.days.format.short
//   cldr-core        supplemental/likelySubtags.json  what a name without its script means
// The format context is the one .NET's ICU path reads (UDAT_SHORTER_WEEKDAYS), so a macOS or Linux
// host's header does not change.
//
// The table holds a locale only where it says something its parent does not, the parent being the
// locale with its last subtag removed, which is how CalendarNames looks a culture up. A name .NET uses
// without the script its language implies (zh-TW, which CLDR files as zh-Hant-TW) is added where the
// lookup would otherwise land on the wrong script.
//
// usage: dotnet run scripts/generate-day-names.cs
using System.Formats.Tar;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

const string Version = "49.0.0";
const string DatesIntegrity = "sha512-nnyd2GGvLn83o2wG1PG8yF6SNGGdIWn6csvuZVHir+QEhu41+5YfOVSUQcBWNBo407nMvBlCFAT0YrSDSXPZfg==";
const string CoreIntegrity = "sha512-2Z2dYeDO95AbKIG9dIUdZy6DD4f0hhHjTYnaHZj/9JTQ82pX5EsJlCs2BXPWi4vd1d98MwotOivh4Uthxwri4A==";
string[] days = ["sun", "mon", "tue", "wed", "thu", "fri", "sat"];

var root = Path.GetFullPath(Path.Combine(AppContext.GetData("EntryPointFileDirectoryPath") as string ?? ".", ".."));
var output = Path.Combine(root, "src", "eQuantic.UI.Primitives", "Text", "CldrDayNames.cs");

using var http = new HttpClient();
var dates = await Fetch("cldr-dates-full", DatesIntegrity);
var core = await Fetch("cldr-core", CoreIntegrity);

// Every locale's seven names, Sunday first.
var full = new SortedDictionary<string, string[]>(StringComparer.Ordinal);
foreach (var (name, bytes) in Entries(dates))
{
    var parts = name.Split('/');
    if (parts is not ["package", "main", var locale, "ca-gregorian.json"]) continue;
    using var json = JsonDocument.Parse(bytes);
    var shortDays = json.RootElement.GetProperty("main").GetProperty(locale).GetProperty("dates")
        .GetProperty("calendars").GetProperty("gregorian").GetProperty("days").GetProperty("format").GetProperty("short");
    full[locale] = days.Select(day => shortDays.GetProperty(day).GetString()!).ToArray();
}
if (!full.ContainsKey("en")) throw new InvalidOperationException("cldr-dates-full held no en");

var likely = new Dictionary<string, string>(StringComparer.Ordinal);
foreach (var (name, bytes) in Entries(core))
{
    if (name != "package/supplemental/likelySubtags.json") continue;
    using var json = JsonDocument.Parse(bytes);
    foreach (var pair in json.RootElement.GetProperty("supplemental").GetProperty("likelySubtags").EnumerateObject())
        likely[pair.Name] = pair.Value.GetString()!;
}
if (likely.Count == 0) throw new InvalidOperationException("cldr-core held no likely subtags");

// What the lookup answers in the full table: the longest prefix it holds.
string[]? Resolve(IReadOnlyDictionary<string, string[]> table, string locale)
{
    for (var name = locale; name.Length > 0; name = Parent(name))
        if (table.TryGetValue(name, out var names)) return names;
    return null;
}

// Every locale whose names differ from its parent's, and root.
var kept = new SortedDictionary<string, string[]>(StringComparer.Ordinal);
foreach (var (locale, names) in full)
{
    if (locale is "root" or "und") continue;
    var parent = Parent(locale);
    var inherited = parent.Length > 0 ? Resolve(full, parent) : null;
    if (inherited is null || !inherited.SequenceEqual(names)) kept[locale] = names;
}

// A language and region with no script, where CLDR files the locale under the script the pair implies
// (zh-TW → zh-Hant-TW) and the lookup would land elsewhere (zh, which is Simplified).
foreach (var (from, to) in likely)
{
    var parts = from.Split('-');
    if (parts.Length != 2 || parts[0] == "und" || parts[1].Length != 2 && !parts[1].All(char.IsDigit)) continue;
    if (full.ContainsKey(from)) continue;
    var meant = Resolve(full, to);
    if (meant is null) continue;
    var found = Resolve(kept, from);
    if (found is null || !found.SequenceEqual(meant)) kept[from] = meant;
}

// One array per distinct set of names.
var distinct = new List<string[]>();
var index = new SortedDictionary<string, int>(StringComparer.Ordinal);
foreach (var (locale, names) in kept)
{
    var at = distinct.FindIndex(known => known.SequenceEqual(names));
    if (at < 0)
    {
        at = distinct.Count;
        distinct.Add(names);
    }
    index[locale] = at;
}

var code = new StringBuilder();
code.Append("// <auto-generated>\n");
code.Append($"// Written by scripts/generate-day-names.cs from CLDR {Version} (cldr-dates-full and cldr-core,\n");
code.Append("// pinned by their npm integrity). Never edited by hand: run the script again.\n");
code.Append("// </auto-generated>\n");
code.Append("namespace eQuantic.UI.Primitives;\n\n");
code.Append("/// <summary>\n");
code.Append($"/// CLDR {Version}'s short day names, Sunday first, in the gregorian calendar's format context: what\n");
code.Append("/// <see cref=\"CalendarNames.DayNamesShort\"/> heads a day's column with on every host (#2032). A locale is\n");
code.Append("/// listed where its names differ from those of the locale with its last subtag removed.\n");
code.Append("/// </summary>\n");
code.Append("internal static class CldrDayNames\n{\n");
code.Append($"    /// <summary>The CLDR release the table was read from.</summary>\n");
code.Append($"    public const string Version = \"{Version}\";\n\n");
code.Append("    /// <summary>Each distinct set of names, Sunday first.</summary>\n");
code.Append("    public static readonly string[][] Names =\n    [\n");
foreach (var names in distinct)
    code.Append("        [").Append(string.Join(", ", names.Select(Literal))).Append("],\n");
code.Append("    ];\n\n");
code.Append("    /// <summary>Each locale, by its CLDR name, and the index of its names.</summary>\n");
code.Append("    public static readonly Dictionary<string, int> Locales = new(StringComparer.OrdinalIgnoreCase)\n    {\n");
foreach (var (locale, at) in index)
    code.Append($"        [{Literal(locale)}] = {at},\n");
code.Append("    };\n}\n");

await File.WriteAllTextAsync(output, code.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
Console.WriteLine($"{Path.GetRelativePath(root, output)}: CLDR {Version}, {index.Count} locales, {distinct.Count} distinct sets of names");
return 0;

static string Parent(string locale)
{
    var dash = locale.LastIndexOf('-');
    return dash < 0 ? "" : locale[..dash];
}

static string Literal(string text)
{
    var escaped = new StringBuilder("\"");
    foreach (var c in text)
        escaped.Append(c switch
        {
            '"' => "\\\"",
            '\\' => "\\\\",
            _ when char.IsControl(c) || char.IsWhiteSpace(c) && c != ' ' => $"\\u{(int)c:X4}",
            _ => c.ToString(),
        });
    return escaped.Append('"').ToString();
}

async Task<byte[]> Fetch(string package, string integrity)
{
    var url = $"https://registry.npmjs.org/{package}/-/{package}-{Version}.tgz";
    var bytes = await http.GetByteArrayAsync(url);
    var actual = "sha512-" + Convert.ToBase64String(SHA512.HashData(bytes));
    if (actual != integrity)
        throw new InvalidOperationException($"{url} is {actual}, and the pin is {integrity}: refused");
    return bytes;
}

static IEnumerable<(string Name, byte[] Bytes)> Entries(byte[] tgz)
{
    using var gzip = new GZipStream(new MemoryStream(tgz), CompressionMode.Decompress);
    using var tar = new TarReader(gzip);
    while (tar.GetNextEntry() is { } entry)
    {
        if (entry.DataStream is null) continue;
        using var copy = new MemoryStream();
        entry.DataStream.CopyTo(copy);
        yield return (entry.Name, copy.ToArray());
    }
}
