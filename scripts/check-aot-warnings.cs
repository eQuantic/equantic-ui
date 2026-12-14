// Holds the trimming and ahead-of-time warnings of a Native AOT publish against a baseline (#2204).
//
// A publish with PublishAot runs the trimmer and then the native compiler (ILC), and each of them says what it
// could not prove safe as a warning with an IL2xxx (trimming) or IL3xxx (ahead-of-time) code. A warning is a
// place where the native image can differ from the program that was written: a type the trimmer removed that
// the code reaches by reflection, a call that needs the JIT. They are never an error here, since the repository
// builds with TreatWarningsAsErrors and a published app that meets one should still PUBLISH, so a publish
// that grows one is invisible unless something counts them.
//
// This reads the MSBuild log of the publish (a file logger's, `-flp:logfile=…;verbosity=normal`), collects every
// IL2xxx/IL3xxx warning, counts them per code and per source, and compares them with the committed baseline,
// which may only SHRINK:
//
//   - a (code, source) that is not in the baseline, or is above its count, FAILS, naming both;
//   - a baseline entry that is gone or below its count FAILS too, asking for the baseline to shrink with it,
//     so the list is never left holding room for a warning that has returned.
//
// What a source is: the file a warning names, relative to the repository and without its line (a line moves
// with every edit above it), or the tool that reported it where it names no file (ILLink, ILC). What a warning
// is: its code, its source and its message, so the same warning reported twice by one publish (the log prints
// each once as it happens and once more in its summary) is one. The baseline's count is how many distinct
// warnings a (code, source) holds.
//
// A log with no warning in it is the usual and the best answer, and it is also what a log that captured nothing
// says. So the log must show the native compiler ran ("Generating native code"), or the count is not trusted.
//
// usage:
//   dotnet run scripts/check-aot-warnings.cs -- <publish log> [--baseline <file>] [--root <repository>]
//   EQ_UPDATE_AOT_BASELINE=1 dotnet run scripts/check-aot-warnings.cs -- <publish log>   (a REMOVAL, never a growth)
//   dotnet run scripts/check-aot-warnings.cs -- --self-test
using System.Text;
using System.Text.RegularExpressions;

const string UpdateVariable = "EQ_UPDATE_AOT_BASELINE";
const string NativeCompilerLine = "Generating native code";

if (args is ["--self-test"]) return SelfTest();

string? log = null, baselinePath = null, root = null;
for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--baseline" when i + 1 < args.Length: baselinePath = args[++i]; break;
        case "--root" when i + 1 < args.Length: root = args[++i]; break;
        default: log = args[i]; break;
    }
}

if (log is null || !File.Exists(log))
{
    Console.WriteLine("::error::usage: check-aot-warnings.cs <publish log> [--baseline <file>] [--root <repository>] | --self-test");
    return 2;
}

root = Path.GetFullPath(root ?? Directory.GetCurrentDirectory());
baselinePath ??= Path.Combine(root, "scripts", "aot-warnings.baseline.txt");

var lines = File.ReadAllLines(log);
if (!NativeCompilerRan(lines))
{
    Console.WriteLine($"::error::{log} never says \"{NativeCompilerLine}\", so the native compiler did not run (or its log was not kept) and a count of zero would mean nothing");
    return 1;
}

var measured = Collect(lines, root);
var baseline = File.Exists(baselinePath) ? ReadBaseline(File.ReadAllLines(baselinePath)) : new Dictionary<(string, string), int>();
var counts = Counts(measured);

Console.WriteLine($"IL2xxx/IL3xxx warnings in {Path.GetFileName(log)}: {measured.Count}"
    + (measured.Count == 0 ? "" : ", per code " + string.Join(", ", measured.GroupBy(w => w.Code).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => $"{g.Key} x{g.Count()}"))));
WriteSummary(measured, counts);

var (grown, shrunk) = Compare(counts, baseline);

if (Environment.GetEnvironmentVariable(UpdateVariable) == "1")
{
    if (grown.Count > 0)
    {
        Console.WriteLine($"::error::{UpdateVariable}=1 only lets the baseline shrink, and these warnings are new or more than it holds:");
        foreach (var line in grown) Console.WriteLine($"::error::  {line}");
        return 1;
    }
    File.WriteAllText(baselinePath, WriteBaseline(File.Exists(baselinePath) ? File.ReadAllLines(baselinePath) : [], counts));
    Console.WriteLine($"Baseline rewritten at {baselinePath}: {counts.Count} entry(ies), {counts.Values.Sum()} warning(s).");
    return 0;
}

foreach (var line in grown) Console.WriteLine($"::error::{line}");
if (grown.Count > 0)
{
    foreach (var w in measured.Where(w => grown.Any(g => g.StartsWith($"{w.Code} in {w.Source}:", StringComparison.Ordinal))).OrderBy(w => w.Code).ThenBy(w => w.Source))
        Console.WriteLine($"  {w.Code} {w.Source}: {w.Message}");
}
foreach (var line in shrunk) Console.WriteLine($"::error::{line}");
if (shrunk.Count > 0)
    Console.WriteLine($"::error::the baseline holds warnings this publish no longer reports. Shrink it: {UpdateVariable}=1 dotnet run scripts/check-aot-warnings.cs -- {log}");

if (grown.Count + shrunk.Count == 0)
    Console.WriteLine($"The baseline holds: {counts.Count} (code, source) entry(ies), {counts.Values.Sum()} warning(s), none new.");
return grown.Count + shrunk.Count == 0 ? 0 : 1;

// ---------------------------------------------------------------------------------------------------------------

// The native compiler's own line, which only a publish that got as far as ILC writes.
static bool NativeCompilerRan(IEnumerable<string> lines) =>
    lines.Any(line => line.Contains("Generating native code", StringComparison.Ordinal));

// Every distinct IL warning of the log: (code, source, message).
static HashSet<(string Code, string Source, string Message)> Collect(IEnumerable<string> lines, string root)
{
    var found = new HashSet<(string, string, string)>();
    var warning = new Regex(
        @"^\s*(?:\d+>)?(?<origin>.+?)\s*:\s*(?:(?:Trim|AOT|Single-file) analysis )?warning\s+(?<code>IL[23]\d{3})\s*:\s*(?<message>.*?)(?:\s+\[[^\]]+\])?\s*$");
    foreach (var line in lines)
    {
        var match = warning.Match(line);
        if (!match.Success) continue;
        var message = Regex.Replace(match.Groups["message"].Value, @"\s+", " ").Trim();
        found.Add((match.Groups["code"].Value, SourceOf(match.Groups["origin"].Value.Trim(), message, root), message));
    }
    return found;
}

// The file a warning names, relative to the repository and with no line; or the tool that reported it.
static string SourceOf(string origin, string message, string root)
{
    // A named file ends in `(line)` or `(line,column)`, or is a path itself.
    var file = Regex.Replace(origin, @"\(\d+(?:,\d+)*(?:,\d+)*\)$", "");
    var normalized = file.Replace('\\', '/');
    var normalizedRoot = root.Replace('\\', '/').TrimEnd('/') + "/";
    var looksLikeAPath = normalized.Contains('/') || Regex.IsMatch(normalized, @"\.[A-Za-z]{1,6}$");
    if (looksLikeAPath)
    {
        if (normalized.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase)) return normalized[normalizedRoot.Length..];
        var packages = normalized.IndexOf("/.nuget/packages/", StringComparison.OrdinalIgnoreCase);
        if (packages >= 0) return "nuget:" + normalized[(packages + "/.nuget/packages/".Length)..];
        return normalized;
    }
    // A tool, and for a summary line the assembly it speaks of: "Assembly 'X' produced trim warnings".
    var assembly = Regex.Match(message, @"^Assembly '([^']+)'");
    return assembly.Success ? $"{normalized}:{assembly.Groups[1].Value}" : normalized;
}

static SortedDictionary<(string Code, string Source), int> Counts(IEnumerable<(string Code, string Source, string Message)> warnings)
{
    var counts = new SortedDictionary<(string, string), int>(Comparer<(string, string)>.Create((a, b) =>
    {
        var byCode = string.CompareOrdinal(a.Item1, b.Item1);
        return byCode != 0 ? byCode : string.CompareOrdinal(a.Item2, b.Item2);
    }));
    foreach (var w in warnings)
        counts[(w.Code, w.Source)] = counts.GetValueOrDefault((w.Code, w.Source)) + 1;
    return counts;
}

static Dictionary<(string Code, string Source), int> ReadBaseline(IEnumerable<string> lines)
{
    var entries = new Dictionary<(string, string), int>();
    foreach (var raw in lines)
    {
        var line = raw.Trim();
        if (line.Length == 0 || line.StartsWith('#')) continue;
        // `CODE  source  count`, split on runs of spaces: a source holds none (a path or a tool's name).
        var parts = Regex.Split(line, @"\s{2,}|\t+");
        if (parts.Length < 3 || !int.TryParse(parts[2], out var count) || !Regex.IsMatch(parts[0], @"^IL[23]\d{3}$"))
            throw new InvalidDataException($"a baseline line is not `CODE  source  count`: {raw}");
        entries[(parts[0], parts[1])] = count;
    }
    return entries;
}

// Failures, as sentences that name the code and the source. `grown`: new, or above the baseline. `shrunk`: below it.
static (List<string> Grown, List<string> Shrunk) Compare(
    IReadOnlyDictionary<(string Code, string Source), int> measured,
    IReadOnlyDictionary<(string Code, string Source), int> baseline)
{
    var grown = new List<string>();
    var shrunk = new List<string>();
    foreach (var ((code, source), count) in measured.OrderBy(e => e.Key.Code, StringComparer.Ordinal).ThenBy(e => e.Key.Source, StringComparer.Ordinal))
    {
        if (!baseline.TryGetValue((code, source), out var allowed))
            grown.Add($"{code} in {source}: {count} new warning(s), and the baseline has none for it");
        else if (count > allowed)
            grown.Add($"{code} in {source}: {count} warning(s), and the baseline allows {allowed}");
    }
    foreach (var ((code, source), allowed) in baseline.OrderBy(e => e.Key.Code, StringComparer.Ordinal).ThenBy(e => e.Key.Source, StringComparer.Ordinal))
    {
        var count = measured.GetValueOrDefault((code, source));
        if (count < allowed)
            shrunk.Add($"{code} in {source}: the baseline allows {allowed} and the publish reports {count}");
    }
    return (grown, shrunk);
}

// The header of the committed file is kept verbatim, whatever follows it is rewritten.
static string WriteBaseline(IEnumerable<string> previous, IReadOnlyDictionary<(string Code, string Source), int> counts)
{
    var text = new StringBuilder();
    foreach (var line in previous.TakeWhile(line => line.StartsWith('#') || line.Trim().Length == 0))
        text.Append(line).Append('\n');
    foreach (var ((code, source), count) in counts.OrderBy(e => e.Key.Code, StringComparer.Ordinal).ThenBy(e => e.Key.Source, StringComparer.Ordinal))
        text.Append($"{code}  {source}  {count}\n");
    return text.ToString();
}

static void WriteSummary(
    IReadOnlyCollection<(string Code, string Source, string Message)> measured,
    IReadOnlyDictionary<(string Code, string Source), int> counts)
{
    var summary = Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY");
    if (string.IsNullOrEmpty(summary)) return;
    var text = new StringBuilder();
    text.Append("### Native AOT publish: trimming and AOT warnings\n\n");
    if (measured.Count == 0)
    {
        text.Append("No IL2xxx or IL3xxx warning. The native compiler ran.\n");
    }
    else
    {
        text.Append("| code | source | warnings |\n|---|---|---:|\n");
        foreach (var ((code, source), count) in counts)
            text.Append($"| {code} | `{source}` | {count} |\n");
    }
    File.AppendAllText(summary, text.ToString());
}

// ---------------------------------------------------------------------------------------------------------------

int SelfTest()
{
    var failures = 0;
    var cases = 0;
    void Expect(bool holds, string what)
    {
        cases++;
        if (holds) return;
        failures++;
        Console.WriteLine($"FAIL: {what}");
    }

    const string root = "D:/a/equantic-ui/equantic-ui";
    string[] log =
    [
        "  PhotonDesktop -> D:\\a\\equantic-ui\\equantic-ui\\samples\\PhotonDesktop\\bin\\Release\\net10.0\\win-x64\\PhotonDesktop.dll",
        "  Generating native code",
        // The logger prints a warning where it happens, with the node's prefix, and again in its summary.
        "     1>D:\\a\\equantic-ui\\equantic-ui\\samples\\PhotonDesktop\\Program.cs(17): Trim analysis warning IL2026: Program.CreateApp(String[]): Using member 'X' which has 'RequiresUnreferencedCodeAttribute' [D:\\a\\equantic-ui\\equantic-ui\\samples\\PhotonDesktop\\PhotonDesktop.csproj]",
        "     1>D:\\a\\equantic-ui\\equantic-ui\\samples\\PhotonDesktop\\Program.cs(17): AOT analysis warning IL3050: Program.CreateApp(String[]): Using member 'X' which has 'RequiresDynamicCodeAttribute'",
        "        D:\\a\\equantic-ui\\equantic-ui\\samples\\PhotonDesktop\\Program.cs(17): Trim analysis warning IL2026: Program.CreateApp(String[]): Using member 'X' which has 'RequiresUnreferencedCodeAttribute'",
        // The same call on another line of the same file is one warning, and a different call is another.
        "     3>D:\\a\\equantic-ui\\equantic-ui\\src\\eQuantic.UI.Code\\Doc.cs(40,9): warning IL2075: Doc.Find(): 'this' argument does not satisfy",
        "     3>D:\\a\\equantic-ui\\equantic-ui\\src\\eQuantic.UI.Code\\Doc.cs(88,9): warning IL2075: Doc.Walk(): 'this' argument does not satisfy",
        // The tool's own, naming no file.
        "ILC : AOT analysis warning IL3053: Assembly 'Vendor.Lib' produced AOT analysis warnings. [D:\\a\\equantic-ui\\equantic-ui\\samples\\PhotonDesktop\\PhotonDesktop.csproj]",
        "ILLink : Trim analysis warning IL2104: Assembly 'Vendor.Lib' produced trim warnings.",
        // Not an IL warning: a vulnerability, a compiler warning, an error that mentions a code.
        "     1>src/eQuantic.UI.Native.Build/eQuantic.UI.Native.Build.csproj : warning NU1903: Package 'X' has a known high severity vulnerability",
        "Doc.cs(3,3): warning CS8618: Non-nullable property 'IL2026' must contain a non-null value",
        "Doc.cs(3,3): error IL2026: not a warning",
    ];
    var measuredCase = Collect(log, root);
    var counted = Counts(measuredCase);
    Expect(measuredCase.Count == 6, $"expected 6 distinct IL warnings, read {measuredCase.Count}");
    Expect(counted.GetValueOrDefault(("IL2026", "samples/PhotonDesktop/Program.cs")) == 1, "a warning the log prints twice is counted once, at its source with no line");
    Expect(counted.GetValueOrDefault(("IL3050", "samples/PhotonDesktop/Program.cs")) == 1, "an AOT warning is read beside a trim warning at the same place");
    Expect(counted.GetValueOrDefault(("IL2075", "src/eQuantic.UI.Code/Doc.cs")) == 2, "two different calls of one file are two warnings");
    Expect(counted.GetValueOrDefault(("IL3053", "ILC:Vendor.Lib")) == 1 && counted.GetValueOrDefault(("IL2104", "ILLink:Vendor.Lib")) == 1,
        "a tool's own warning is sourced at the tool and the assembly it names");
    Expect(!measuredCase.Any(w => w.Code.StartsWith("NU") || w.Code.StartsWith("CS")), "only IL2xxx and IL3xxx are read");

    // A source outside the repository: the package cache's, and any other path as it is.
    Expect(SourceOf("C:\\Users\\runner\\.nuget\\packages\\vendor.lib\\1.0.0\\lib\\net10.0\\V.dll", "m", root) == "nuget:vendor.lib/1.0.0/lib/net10.0/V.dll", "a package's path keeps what follows the cache");

    // The comparison: equal passes; new, above and below fail, each naming the code and the source.
    var baseline = new Dictionary<(string, string), int>(counted);
    var (grown, shrunk) = Compare(counted, baseline);
    Expect(grown.Count == 0 && shrunk.Count == 0, "the baseline that was measured holds");

    var extra = new Dictionary<(string, string), int>(counted) { [("IL2070", "src/eQuantic.UI.Components/Hydrate.cs")] = 1 };
    (grown, shrunk) = Compare(extra, baseline);
    Expect(grown.Count == 1 && grown[0].Contains("IL2070") && grown[0].Contains("src/eQuantic.UI.Components/Hydrate.cs") && shrunk.Count == 0,
        "a new warning fails and names its code and its source");

    var more = new Dictionary<(string, string), int>(counted) { [("IL2075", "src/eQuantic.UI.Code/Doc.cs")] = 3 };
    (grown, shrunk) = Compare(more, baseline);
    Expect(grown.Count == 1 && grown[0].Contains("IL2075") && grown[0].Contains("allows 2"), "one more warning of a listed source fails");

    var fewer = new Dictionary<(string, string), int>(counted) { [("IL2075", "src/eQuantic.UI.Code/Doc.cs")] = 1 };
    (grown, shrunk) = Compare(fewer, baseline);
    Expect(grown.Count == 0 && shrunk.Count == 1 && shrunk[0].Contains("IL2075"), "a warning fewer fails until the baseline shrinks");

    var gone = new Dictionary<(string, string), int>(counted);
    gone.Remove(("IL3053", "ILC:Vendor.Lib"));
    (grown, shrunk) = Compare(gone, baseline);
    Expect(grown.Count == 0 && shrunk.Count == 1 && shrunk[0].Contains("IL3053"), "a warning that went fails until the baseline shrinks");

    (grown, shrunk) = Compare(new Dictionary<(string, string), int>(), new Dictionary<(string, string), int>());
    Expect(grown.Count == 0 && shrunk.Count == 0, "no warning against an empty baseline holds");

    // The file: comments and blanks are skipped, a line that is not an entry is refused, and the header is kept.
    var read = ReadBaseline(["# header", "", "IL2026  src/A.cs  2", "IL3050  ILC:X  1"]);
    Expect(read.Count == 2 && read[("IL2026", "src/A.cs")] == 2, "a baseline is read");
    var refused = false;
    try { ReadBaseline(["IL2026 src/A.cs"]); } catch (InvalidDataException) { refused = true; }
    Expect(refused, "a baseline line that is not an entry is refused");
    var written = WriteBaseline(["# header", "", "IL2026  src/Old.cs  9"], new Dictionary<(string, string), int> { [("IL2026", "src/A.cs")] = 2 });
    Expect(written == "# header\n\nIL2026  src/A.cs  2\n", "a rewrite keeps the header and replaces the entries");

    // The log that proves nothing: a publish that stopped before the native compiler, with no warning in it.
    Expect(NativeCompilerRan(log) && !NativeCompilerRan(log.Where(line => !line.Contains("Generating native code"))),
        "a log is trusted only by the native compiler's own line");

    if (failures != 0)
    {
        Console.WriteLine($"check-aot-warnings self-test: {failures} of {cases} cases failed");
        return 1;
    }
    Console.WriteLine($"check-aot-warnings self-test: {cases} cases pass");
    return 0;
}
