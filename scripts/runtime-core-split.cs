// What the runtime's core is made of, measured (#2297).
//
// The core is what every page downloads before it is interactive: `runtime.js` and the chunks it
// imports statically. The Server's BundleRuntime keeps the bundler's metafile beside the set
// (`runtime.meta.json`), which says which source module each output carries and how many bytes of it
// (`bytesInOutput`). This groups those modules by area and prints, for each area:
//
//   - its raw bytes, the metafile's own count;
//   - what removing it would save on the wire, with Brotli at quality 11 and gzip at level 9: the output
//     compressed whole, minus the output compressed without that area's bytes. The source map of each
//     output says which byte came from which module. Compression shares a window across modules, so an
//     area's saving is its MARGINAL one, and the savings of all areas do not add up to the total.
//     The map ties a module's bytes within about a tenth of the metafile's count (a minified line's separators
//     go to a neighbour), measured on 2026-12-14; the raw column stays the metafile's own.
//
// It also prints each core file as the browser receives it today, at Brotli quality 1, which is what the
// Server's on-the-fly compression (CompressionLevel.Fastest) writes. Then, for the biggest modules, the
// module of the core that imports each one, so a cut starts from the reason a page downloads it.
//
// usage: dotnet run scripts/runtime-core-split.cs -- [runtime set folder]
//        (default: src/eQuantic.UI.Server/wwwroot/runtime, which a build of the Server writes)
// A measurement run by hand, not a gate: no CI job runs it, and a module of the core that no source map
// names fails it, so a change of the metafile's or the maps' shape shows the next time it runs.
#:property PublishAot=false
using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;

// The figures are read in issues and pull requests: one way of writing a number, whatever the machine's culture.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

var folder = args.Length > 0 ? args[0] : Path.Combine("src", "eQuantic.UI.Server", "wwwroot", "runtime");
var metafilePath = Path.Combine(folder, "runtime.meta.json");
if (!File.Exists(metafilePath))
{
    Console.Error.WriteLine($"no metafile at {metafilePath}: build src/eQuantic.UI.Server first, or pass the set's folder");
    return 2;
}

using var metafile = JsonDocument.Parse(File.ReadAllText(metafilePath));
var outputs = metafile.RootElement.GetProperty("outputs");
var inputs = metafile.RootElement.GetProperty("inputs");

// The core: runtime.js and every output it reaches through a static import.
var core = new List<string>();
var pending = new Stack<string>(["./runtime.js"]);
while (pending.Count > 0)
{
    var output = pending.Pop();
    if (core.Contains(output)) continue;
    if (!outputs.TryGetProperty(output, out var record))
    {
        Console.Error.WriteLine($"the metafile has no output {output}");
        return 1;
    }
    core.Add(output);
    foreach (var import in record.GetProperty("imports").EnumerateArray())
        if (import.GetProperty("kind").GetString() == "import-statement")
            pending.Push(import.GetProperty("path").GetString()!);
}

// Each core output's modules, by a name relative to src/, and their raw bytes.
var raw = new Dictionary<string, long>(StringComparer.Ordinal);
foreach (var output in core)
    foreach (var input in outputs.GetProperty(output).GetProperty("inputs").EnumerateObject())
        raw[Module.FromMetafile(input.Name)] = raw.GetValueOrDefault(Module.FromMetafile(input.Name))
            + input.Value.GetProperty("bytesInOutput").GetInt64();

// Which byte of each output came from which module, from the output's source map. A transpiled twin's map is composed
// back to its C# source, so a `.cs` name is read as the twin of that name the metafile lists.
var twins = new Twins(raw.Keys);
var files = new List<CoreFile>();
foreach (var output in core)
{
    var bytes = File.ReadAllBytes(Path.Combine(folder, output));
    var owners = SourceMap.Owners(Path.Combine(folder, output + ".map"), File.ReadAllText(Path.Combine(folder, output)), twins.Resolve);
    if (owners.Length != bytes.Length)
    {
        Console.Error.WriteLine($"{output}: the map's walk counts {owners.Length:N0} bytes where the file has {bytes.Length:N0}");
        return 1;
    }
    files.Add(new CoreFile(output, bytes, owners));
}

// The two sources of names must agree both ways, or a saving reads short while the report looks right.
var mapped = files.SelectMany(file => file.Owners).OfType<string>().ToHashSet(StringComparer.Ordinal);
var unnamed = raw.Where(pair => pair.Value > 0 && !mapped.Contains(pair.Key)).Select(pair => pair.Key).Order(StringComparer.Ordinal).ToList();
var unknown = mapped.Where(name => !raw.ContainsKey(name)).Order(StringComparer.Ordinal).ToList();
if (unnamed.Count > 0 || unknown.Count > 0)
{
    Console.Error.WriteLine($"names no longer match: {unnamed.Count} module(s) of the metafile have no byte in any map, "
        + $"and the maps name {unknown.Count} module(s) the metafile does not");
    foreach (var module in unnamed.Concat(unknown).Take(10)) Console.Error.WriteLine($"  {module}");
    return 1;
}

var report = new StringBuilder();
report.AppendLine("## The core's files").AppendLine();
report.AppendLine("| File | Raw | Brotli 1 (served today) | Brotli 11 | gzip 9 |");
report.AppendLine("|---|---:|---:|---:|---:|");
var totals = new long[4];
foreach (var file in files.OrderByDescending(file => file.Bytes.Length))
{
    long[] row = [file.Bytes.Length, Compress.Brotli(file.Bytes, 1), Compress.Brotli(file.Bytes, 11), Compress.Gzip(file.Bytes)];
    for (var i = 0; i < 4; i++) totals[i] += row[i];
    report.AppendLine($"| `{file.Name.TrimStart('.', '/')}` | {row[0]:N0} | {row[1]:N0} | {row[2]:N0} | {row[3]:N0} |");
}
report.AppendLine($"| **all** | **{totals[0]:N0}** | **{totals[1]:N0}** | **{totals[2]:N0}** | **{totals[3]:N0}** |").AppendLine();

report.AppendLine("## By area").AppendLine();
report.AppendLine("Raw is the metafile's `bytesInOutput`. A saving is what the core would weigh less, compressed, without that area.").AppendLine();
report.AppendLine("| Area | Raw | Share | Saving, Brotli 11 | Saving, gzip 9 |");
report.AppendLine("|---|---:|---:|---:|---:|");
var rawTotal = raw.Values.Sum();
var byArea = raw.GroupBy(pair => Area.Of(pair.Key)).Select(group => (Area: group.Key, Raw: group.Sum(pair => pair.Value),
    Modules: group.Select(pair => pair.Key).ToHashSet(StringComparer.Ordinal))).OrderByDescending(area => area.Raw).ToList();
foreach (var area in byArea)
{
    long brotli = 0, gzip = 0;
    foreach (var file in files)
    {
        var kept = file.Without(area.Modules);
        if (kept.Length == file.Bytes.Length) continue;
        brotli += Compress.Brotli(file.Bytes, 11) - Compress.Brotli(kept, 11);
        gzip += Compress.Gzip(file.Bytes) - Compress.Gzip(kept);
    }
    report.AppendLine($"| {area.Area} | {area.Raw:N0} | {100.0 * area.Raw / rawTotal:F1}% | {brotli:N0} | {gzip:N0} |");
}
report.AppendLine();

report.AppendLine("## The biggest modules, and what brings each into the core").AppendLine();
report.AppendLine("| Module | Raw | Area | Imported by (in the core) |");
report.AppendLine("|---|---:|---|---|");
var importers = Module.Importers(inputs, raw.Keys.ToHashSet(StringComparer.Ordinal));
foreach (var (module, bytes) in raw.OrderByDescending(pair => pair.Value).Take(40))
{
    var by = importers.GetValueOrDefault(module) ?? [];
    var list = by.Count == 0 ? "the boot" : string.Join(", ", by.Take(3).Select(name => $"`{Module.Short(name)}`")) + (by.Count > 3 ? $" and {by.Count - 3} more" : "");
    report.AppendLine($"| `{Module.Short(module)}` | {bytes:N0} | {Area.Of(module)} | {list} |");
}

var unmapped = files.Sum(file => file.Unmapped);
report.AppendLine().AppendLine($"Bytes of the core's files the source maps tie to no module: {unmapped:N0} of {totals[0]:N0}.");
Console.Write(report.ToString());
return 0;

/// <summary>One file of the core, and the module each of its bytes came from (null where the map names none).</summary>
sealed record CoreFile(string Name, byte[] Bytes, string?[] Owners)
{
    public long Unmapped => Owners.Count(owner => owner is null);

    public byte[] Without(HashSet<string> modules)
    {
        var kept = new List<byte>(Bytes.Length);
        for (var i = 0; i < Bytes.Length; i++)
            if (Owners[i] is not { } owner || !modules.Contains(owner)) kept.Add(Bytes[i]);
        return kept.ToArray();
    }
}

/// <summary>Module names: the metafile's paths are relative to the bundler's folder, the maps' to src/.</summary>
static class Module
{
    private static readonly string[] Projects = ["eQuantic.UI.Runtime/src/", "eQuantic.UI.Sdk/"];

    /// <summary>A path cut at the project it lives in, however deep the bundler's folder is: the metafile's paths are
    /// relative to that folder, and the maps' to src/. A path in neither project is the set's generated entry.</summary>
    public static string FromMetafile(string path) => Cut(path);

    public static string FromSourceMap(string path) => Cut(path);

    private static string Cut(string path)
    {
        path = path.Replace('\\', '/');
        foreach (var project in Projects)
        {
            var at = path.IndexOf(project, StringComparison.Ordinal);
            if (at >= 0) return path[at..];
        }
        // The bundler runs inside the runtime's project, so its own modules come as `../…/src/…`, at any depth.
        while (path.StartsWith("../", StringComparison.Ordinal) || path.StartsWith("./", StringComparison.Ordinal))
            path = path[(path.IndexOf('/') + 1)..];
        return path.StartsWith("src/", StringComparison.Ordinal) ? "eQuantic.UI.Runtime/" + path : Entry + Path.GetFileName(path);
    }

    private const string Entry = "(entry)/";

    public static string Short(string module) => module.StartsWith("eQuantic.UI.Runtime/src/", StringComparison.Ordinal)
        ? module["eQuantic.UI.Runtime/src/".Length..]
        : module.StartsWith(Entry, StringComparison.Ordinal) ? "the set's generated entry" : module;

    /// <summary>For every module of the core, the modules of the core that import it.</summary>
    public static Dictionary<string, List<string>> Importers(JsonElement inputs, HashSet<string> core)
    {
        var importers = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var input in inputs.EnumerateObject())
        {
            var from = FromMetafile(input.Name);
            if (!core.Contains(from) || !input.Value.TryGetProperty("imports", out var imports)) continue;
            foreach (var import in imports.EnumerateArray())
            {
                // Only a static import puts a module in the core, so only one explains why it is there.
                if (import.GetProperty("kind").GetString() != "import-statement") continue;
                var to = FromMetafile(import.GetProperty("path").GetString()!);
                if (!core.Contains(to)) continue;
                if (!importers.TryGetValue(to, out var list)) importers[to] = list = [];
                if (!list.Contains(from)) list.Add(from);
            }
        }
        return importers;
    }
}

/// <summary>The areas #2297 names, by the module's path. The first rule that matches decides.</summary>
static class Area
{
    private static readonly (string Name, Func<string, bool> Holds)[] Rules =
    [
        ("Boot, core and component base", path => path.StartsWith("eQuantic.UI.Sdk/", StringComparison.Ordinal) || Under(path, "core/")
            || path is "eQuantic.UI.Runtime/src/eq.ts" or "eQuantic.UI.Runtime/src/index.ts" or "eQuantic.UI.Runtime/src/runtime.ts"),
        ("Router", path => Under(path, "router/")),
        ("Reconciler and DOM", path => Under(path, "dom/")),
        ("Lowering", path => Under(path, "shared/lowering/")),
        ("Element engine (transpiled twins)", path => Under(path, "shared/components/")),
        ("Devices and server events", path => Under(path, "shared/devices/") || Named(path, "shared/upload")),
        ("Atomic style engine", path => Named(path, "shared/style-atomizer") || Named(path, "shared/css-") || Named(path, "utils/style-")),
        ("Theme and design system", path => Named(path, "shared/theme-") || Named(path, "shared/design-system") || Named(path, "shared/color-")),
        ("Surfaces: table, canvas, code, sheet", path => Named(path, "shared/table-") || Named(path, "shared/canvas-")
            || Named(path, "shared/code-") || Named(path, "shared/sheet-")),
        (".NET semantics: dates, numbers and culture", path => Named(path, "utils/date") || Named(path, "utils/culture")
            || Named(path, "utils/format") || Named(path, "utils/number") || Named(path, "utils/decimal") || Named(path, "utils/dotnet-math")
            || Named(path, "utils/long") || Named(path, "utils/time") || Named(path, "shared/culture-") || Named(path, "shared/calendar-")),
        (".NET semantics: collections and LINQ", path => Named(path, "utils/collections") || Named(path, "utils/list")
            || Named(path, "utils/sorted") || Named(path, "utils/hash-set") || Named(path, "utils/query") || Named(path, "utils/dictionary")
            || Named(path, "utils/linq")),
        (".NET semantics: strings", path => Named(path, "utils/string")),
        (".NET semantics: the rest", path => Under(path, "utils/")),
        ("Vocabulary, values and nodes", path => Named(path, "shared/vocabulary") || Named(path, "shared/value-") || path.EndsWith("-node.ts", StringComparison.Ordinal)),
        ("Shared: the rest", path => Under(path, "shared/")),
    ];

    public static string Of(string module) => Rules.FirstOrDefault(rule => rule.Holds(module)).Name ?? "Outside the runtime's source";

    private static bool Under(string path, string folder) => path.StartsWith("eQuantic.UI.Runtime/src/" + folder, StringComparison.Ordinal);

    private static bool Named(string path, string prefix) => path.StartsWith("eQuantic.UI.Runtime/src/" + prefix, StringComparison.Ordinal);
}

/// <summary>Source map v3: which module each byte of the generated file came from.</summary>
static class SourceMap
{
    public static string?[] Owners(string mapPath, string code, Func<string, string> resolve)
    {
        using var map = JsonDocument.Parse(File.ReadAllText(mapPath));
        var sources = map.RootElement.GetProperty("sources").EnumerateArray().Select(source => resolve(source.GetString()!)).ToArray();
        var mappings = map.RootElement.GetProperty("mappings").GetString()!;
        var lines = code.Split('\n');
        var owners = new List<string?>(Encoding.UTF8.GetByteCount(code));
        var source = 0;
        var mappingLines = mappings.Split(';');
        for (var line = 0; line < lines.Length; line++)
        {
            var text = lines[line];
            var segments = new List<(int Column, int? Source)>();
            var column = 0;
            if (line < mappingLines.Length && mappingLines[line].Length > 0)
                foreach (var segment in mappingLines[line].Split(','))
                {
                    var fields = Vlq.Decode(segment);
                    column += fields[0];
                    int? owner = null;
                    if (fields.Count >= 4) { source += fields[1]; owner = source; }
                    segments.Add((column, owner));
                }
            // A column counts UTF-16 units; the owners are per UTF-8 byte, as the file is sent. The segments of a line
            // come in column order, so one cursor walks them beside the text.
            var at = -1;
            for (var i = 0; i < text.Length; i++)
            {
                while (at + 1 < segments.Count && segments[at + 1].Column <= i) at++;
                string? owner = null;
                if (at >= 0 && segments[at].Source is { } index) owner = sources[index];
                var width = char.IsHighSurrogate(text[i]) && i + 1 < text.Length ? 2 : 1;
                var bytes = Encoding.UTF8.GetByteCount(text.AsSpan(i, width));
                for (var b = 0; b < bytes; b++) owners.Add(owner);
                i += width - 1;
            }
            if (line < lines.Length - 1) owners.Add(owners.Count > 0 ? owners[^1] : null);
        }
        return owners.ToArray();
    }
}

/// <summary>The transpiled twins the metafile lists, found again from the C# file a composed map names. One C# file can
/// be several twins (a type and its extension members, `ChildSlots` and `ChildSlots$everyArm`): its bytes go to the one
/// named exactly like it, or else to the first that starts with its name and a `$`. Every one of them is in the same area,
/// so an area's figures hold, and only a module's own line can share its bytes with its siblings.</summary>
sealed class Twins(IEnumerable<string> modules)
{
    private const string Folder = "eQuantic.UI.Runtime/src/shared/components/";

    private readonly string[] _twins = modules.Where(module => module.StartsWith(Folder, StringComparison.Ordinal))
        .Order(StringComparer.Ordinal).ToArray();

    public string Resolve(string source)
    {
        if (!source.EndsWith(".cs", StringComparison.Ordinal)) return Module.FromSourceMap(source);
        var name = Path.GetFileNameWithoutExtension(source);
        return _twins.FirstOrDefault(twin => Path.GetFileNameWithoutExtension(twin) == name)
            ?? _twins.FirstOrDefault(twin => Path.GetFileName(twin).StartsWith(name + "$", StringComparison.Ordinal))
            ?? "(C#)/" + source;
    }
}

static class Vlq
{
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";

    public static List<int> Decode(string segment)
    {
        var values = new List<int>();
        int value = 0, shift = 0;
        foreach (var character in segment)
        {
            var digit = Alphabet.IndexOf(character);
            value += (digit & 31) << shift;
            if ((digit & 32) != 0) { shift += 5; continue; }
            values.Add((value & 1) == 1 ? -(value >> 1) : value >> 1);
            value = 0;
            shift = 0;
        }
        return values;
    }
}

static class Compress
{
    public static long Brotli(byte[] data, int quality)
    {
        using var encoder = new BrotliEncoder(quality, 22);
        var buffer = new byte[BrotliEncoder.GetMaxCompressedLength(data.Length)];
        var status = encoder.Compress(data, buffer, out _, out var written, isFinalBlock: true);
        if (status != System.Buffers.OperationStatus.Done) throw new InvalidOperationException($"Brotli stopped with {status}");
        return written;
    }

    public static long Gzip(byte[] data)
    {
        using var stream = new MemoryStream();
        using (var gzip = new GZipStream(stream, CompressionLevel.SmallestSize, leaveOpen: true)) gzip.Write(data);
        return stream.Length;
    }
}
