// The developer surface's shape, read from the built assemblies, for the architecture review
// (.claude/skills/architecture-review, #2355).
//
// PublicAPI.Shipped.txt holds every public signature and is the review's list of WHAT an app reaches. It does not say
// how a type may be used: whether a class is sealed, whether an app can derive from it, what it could override, what it
// may change after construction. This reads that from the metadata of the assemblies the build wrote, with nothing
// loaded, and writes it as Markdown:
//
// - the classes and records an app can derive from although they declare nothing to override and nothing here derives
//   from them, the candidates to seal;
// - the types open for derivation on purpose, with the members a subclass overrides or uses, and what derives from them;
// - the types left unsealed that no app can derive from, because no constructor of theirs is reachable outside;
// - the interfaces, and how many types here implement each;
// - the properties an app may set after construction, with the named arguments of attributes and the DOM escape hatch
//   apart, the setters interfaces declare, and the static state an app can write;
// - the async members that take no CancellationToken, the signatures that hold a tuple, and the extension methods,
//   grouped by the type they extend;
// - per assembly, the public types no sample, template or wiki page for app authors names.
//
// An assembly is read when the build stamped it [assembly: AssemblyMetadata("eQuantic.Surface", "contract")]
// (Directory.Build.targets), or "experimental" too with --experimental. Every assembly built from this repository's src/
// is read for derivations and implementations, so a class one of our own assemblies derives from is not a candidate.
// Every project under src/ is found by its *.csproj and its assembly by the name the project gives it, never by the
// folder's: three icon packs live in folders named otherwise (#2355).
//
// What registering the SDK's services does is not read here: scripts/registration-probe.cs calls them and says.
//
// A project's output is read in the target framework the project names, and refused when a source file of the project
// is newer than it: a stale build would describe a surface that is no longer there.
//
// This file declares the types it needs after the program: a file-based program is the unit `dotnet run` compiles, so
// nothing beside it can hold them. CLAUDE.md's one type per file governs src/, whose files a project compiles together.
// scripts/registration-probe.cs finds the projects with a copy of the same code, kept the same.
//
// usage, inside the repository, after a build in that configuration, with MSBUILDDISABLENODEREUSE=1 set:
//   python3 scripts/one-build-at-a-time.py -- dotnet run scripts/surface-inventory.cs -p:UseSharedCompilation=false --
//     [--configuration Debug|Release] [--experimental] [--out <file>]
// Compiling this file is a build, and so is asking MSBuild about a project, so the run takes the host's build lock.
// With --out the reading is written to that file
// (the review keeps it beside its report, docs/architecture-review/<version>/inventory.md, so the next review diffs it);
// without it, to the standard output. The wiki is the clone beside the repository, equantic-ui.wiki, or the directory
// EQ_WIKI_DIR names.
//
// It fails, naming them, when a project that declares a public API in a class it reads was not built or is stale, when a
// built one carries no surface class, or when the wiki is not there: a review that missed an assembly or a page would
// read as complete. It exits 2 on a wrong argument.
#:property PublishAot=false
#:property UseSharedCompilation=false
using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

var configuration = "Debug";
var classes = new HashSet<string>(StringComparer.Ordinal) { "contract" };
string? outPath = null;
for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--configuration" when i + 1 < args.Length && args[i + 1] is "Debug" or "Release":
            configuration = args[++i];
            break;
        case "--experimental":
            classes.Add("experimental");
            break;
        case "--out" when i + 1 < args.Length:
            outPath = Path.GetFullPath(args[++i]);
            break;
        default:
            Console.Error.WriteLine("usage: surface-inventory.cs [--configuration Debug|Release] [--experimental] [--out <file>]");
            return 2;
    }
}

var root = Directory.GetCurrentDirectory();
while (!File.Exists(Path.Combine(root, "Directory.Build.props")))
{
    root = Path.GetDirectoryName(root) ?? throw new InvalidOperationException("run it inside the repository");
}

var failures = new List<string>();

// Every project under src/, by its file, and its assembly by the name the project gives it: the file's name unless it
// sets <AssemblyName>. A project whose output is not where that says is asked MSBuild, which knows the name and the path
// whatever sets them.
var assemblies = new List<Assembly>();
foreach (var project in Directory.GetFiles(Path.Combine(root, "src"), "*.csproj", SearchOption.AllDirectories)
    .Where(path => !Segments(root, path).Any(segment => segment is "bin" or "obj"))
    .Order(StringComparer.Ordinal))
{
    var directory = Path.GetDirectoryName(project)!;
    var declaresApi = File.Exists(Path.Combine(directory, "PublicAPI.Shipped.txt"));
    var named = DeclaredAssemblyName(project);
    var built = named is null ? null : Built(project, configuration, named);
    if (built is null)
    {
        // A project that declares no API ships no assembly of its own an app compiles against: a tool, a template, a
        // package of content. Directory.Build.targets fails the build of one that ships an assembly without the files.
        if (!declaresApi) continue;
        var asked = Ask(project, configuration);
        if (asked?.TargetPath is { Length: > 0 } target && File.Exists(target))
        {
            built = target;
        }
        else
        {
            if (asked?.Surface is null || classes.Contains(asked.Surface))
                failures.Add(asked is null
                    ? $"{Relative(root, project)} was not built, and MSBuild could not say its surface class"
                    : $"{asked.AssemblyName} ({asked.Surface ?? "no surface class"}) was not built in {configuration}");
            continue;
        }
    }

    var assembly = Assembly.Read(built);
    if (declaresApi && assembly.Surface is null)
        failures.Add($"{assembly.Name} carries no surface class: it was built before Directory.Build.targets wrote one, so build it again");
    else if (declaresApi && classes.Contains(assembly.Surface!) && Stale(project, built) is { } newer)
    {
        failures.Add($"{assembly.Name} is older than {Relative(root, newer)}: build it again");
        continue;
    }
    assemblies.Add(assembly);
}

var surface = assemblies.Where(assembly => assembly.Surface is { } kind && classes.Contains(kind))
    .OrderBy(assembly => assembly.Name, StringComparer.Ordinal).ToList();
var everyType = assemblies.SelectMany(assembly => assembly.Types).ToList();
var byKey = everyType.GroupBy(type => type.Key, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
var derived = everyType.Where(type => type.BaseType is not null)
    .GroupBy(type => type.BaseType!, StringComparer.Ordinal)
    .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
var implemented = everyType.SelectMany(type => type.Interfaces.Select(contract => (contract, type.Key)))
    .GroupBy(pair => pair.contract, StringComparer.Ordinal)
    .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

// Whether a type is, or derives from, one of these, through the types read here; past them the base's own name says it.
bool DerivesFrom(TypeShape type, Func<string, bool> isRoot)
{
    for (var key = type.Key; key is not null; key = byKey.TryGetValue(key, out var next) ? next.BaseType : null)
    {
        if (isRoot(key)) return true;
        if (!byKey.ContainsKey(key)) return false;
    }
    return false;
}

bool IsAttribute(TypeShape type) => DerivesFrom(type, key => key == "System.Attribute" || (!byKey.ContainsKey(key) && key.EndsWith("Attribute", StringComparison.Ordinal)));

// The DOM escape hatch (CLAUDE.md, "Styling System"): the web's transcription of HTML and CSS, and whatever derives from it.
string[] escapeHatch = ["eQuantic.UI.Web.HtmlNode", "eQuantic.UI.Web.HtmlElement", "eQuantic.UI.Web.HtmlStyle"];
bool InEscapeHatch(TypeShape type) => DerivesFrom(type, key => escapeHatch.Contains(key, StringComparer.Ordinal));

var visible = surface.SelectMany(assembly => assembly.Types.Where(type => type.Visible)).ToList();
var classLike = visible.Where(type => type.Kind is "class" or "record").ToList();
var unsealed = classLike.Where(type => !type.Sealed && !type.Static).ToList();

var nothingToOverride = unsealed.Where(type => type.Derivable && !type.Abstract && type.ExtensionPoints.Count == 0 && !derived.ContainsKey(type.Key))
    .Select(type => $"`{type.Display}` ({type.Kind})").ToList();
var onPurpose = unsealed.Where(type => type.Derivable && (type.Abstract || type.ExtensionPoints.Count > 0 || derived.ContainsKey(type.Key)))
    .Select(type =>
    {
        var members = type.ExtensionPoints.Count == 0 ? "no member of its own" : string.Join(", ", type.ExtensionPoints.Select(member => $"`{member}`"));
        var by = derived.TryGetValue(type.Key, out var count) ? $"; derived here by {count}" : "";
        return $"`{type.Display}`{(type.Abstract ? " (abstract)" : "")}: {members}{by}";
    }).ToList();
var closed = unsealed.Where(type => !type.Derivable)
    .Select(type => $"`{type.Display}`{(type.Abstract ? " (abstract)" : "")}: {type.ConstructorAccess}{(derived.TryGetValue(type.Key, out var count) ? $"; derived here by {count}" : "")}")
    .ToList();
var interfaces = visible.Where(type => type.Kind == "interface")
    .Select(type => $"`{type.Display}`: implemented by {implemented.GetValueOrDefault(type.Key)}").ToList();

static string Properties(IEnumerable<string> names) => string.Join(", ", names.Select(name => $"`{name}`"));
var withSetters = visible.Where(type => type.Kind != "interface" && type.SettableProperties.Count > 0).ToList();
var settable = withSetters.Where(type => !IsAttribute(type) && !InEscapeHatch(type))
    .Select(type => $"`{type.Display}`: {Properties(type.SettableProperties)}").ToList();
var namedArguments = withSetters.Where(IsAttribute)
    .Select(type => $"`{type.Display}`: {Properties(type.SettableProperties)}").ToList();
var escapeHatchSetters = withSetters.Where(type => !IsAttribute(type) && InEscapeHatch(type))
    .Select(type => $"`{type.Display}` ({type.SettableProperties.Count}): {Properties(type.SettableProperties)}").ToList();
var interfaceSetters = visible.Where(type => type.Kind == "interface" && type.SettableProperties.Count > 0)
    .Select(type => $"`{type.Display}`: {Properties(type.SettableProperties)}").ToList();
var staticState = visible.SelectMany(type => type.WritableStatics.Select(member => $"`{type.Display}.{member}`")).ToList();

var asyncMembers = visible.SelectMany(type => type.Members.Where(member => member.ReturnsTask).Select(member => (type, member))).ToList();
var uncancellable = asyncMembers.Where(pair => !pair.member.TakesCancellationToken)
    .Select(pair => $"`{pair.type.Display}.{pair.member.Signature}`").ToList();
var tuples = visible.SelectMany(type => type.Members.Where(member => member.HoldsTuple).Select(member => $"`{type.Display}.{member.Signature}`")
        .Concat(type.TupleBases.Select(contract => $"`{type.Display}` derives from or implements `{contract}`")))
    .ToList();
var extensions = visible.SelectMany(type => type.ExtensionMethods.Select(method => (method.Extended, Holder: type.Display, method.Name)))
    .GroupBy(method => method.Extended, StringComparer.Ordinal)
    .Select(group => $"`{group.Key}`: " + string.Join("; ", group.GroupBy(method => method.Holder, StringComparer.Ordinal)
        .OrderBy(holder => holder.Key, StringComparer.Ordinal)
        .Select(holder => $"`{holder.Key}` ({string.Join(", ", holder.Select(method => method.Name).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).Select(name => $"`{name}`"))})")))
    .ToList();

// The names an app author meets: the samples, the templates, and the wiki's pages for app authors.
var corpus = new HashSet<string>(StringComparer.Ordinal);
void Words(string text)
{
    foreach (Match word in Regex.Matches(text, "[A-Za-z_][A-Za-z0-9_]*")) corpus.Add(word.Value);
}

var codeRead = 0;
foreach (var folder in new[] { Path.Combine(root, "samples"), Path.Combine(root, "src", "eQuantic.UI.Templates") })
{
    if (!Directory.Exists(folder)) { failures.Add($"{Relative(root, folder)} is not there"); continue; }
    foreach (var file in Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories)
        .Where(path => !Segments(root, path).Any(segment => segment is "bin" or "obj")))
    {
        Words(File.ReadAllText(file));
        codeRead++;
    }
}

var wiki = WikiDirectory(root, out var wikiProblem);
var pagesRead = new List<string>();
if (wiki is null)
{
    failures.Add(wikiProblem!);
}
else
{
    foreach (var page in AppAuthorPages(Path.Combine(wiki, "_Sidebar.md")))
    {
        var file = Path.Combine(wiki, page + ".md");
        if (!File.Exists(file)) { failures.Add($"the wiki's sidebar lists {page}, and {page}.md is not in {wiki}"); continue; }
        Words(File.ReadAllText(file));
        pagesRead.Add(page);
    }
    if (pagesRead.Count == 0) failures.Add($"no page for app authors was found in {wiki}'s _Sidebar.md");
}

// A type is named when its own name is written; an attribute also by its name without the suffix, as [Page] writes
// PageAttribute; a static class also by one of its methods, as AddUI names UIExtensions and Text names the factories.
bool Named(TypeShape type) =>
    corpus.Contains(type.Simple)
    || (IsAttribute(type) && type.Simple.EndsWith("Attribute", StringComparison.Ordinal) && corpus.Contains(type.Simple[..^"Attribute".Length]))
    || (type.Static && type.StaticMethodNames.Any(corpus.Contains));
var unnamed = surface.Select(assembly =>
    {
        var types = assembly.Types.Where(type => type.Visible).ToList();
        return (assembly.Name, Total: types.Count, Unnamed: types.Where(type => !Named(type)).Select(type => type.Display).Order(StringComparer.Ordinal).ToList());
    }).ToList();

var output = new StringBuilder();
void Line(string text = "") => output.Append(text).Append('\n');

Line($"# The developer surface, read from the {configuration} build");
Line();
if (Commit(root) is { } commit) Line($"Commit: `{commit}`.");
Line();
Line($"Assemblies read ({surface.Count}): {string.Join(", ", surface.Select(assembly => $"{assembly.Name} ({assembly.Surface})"))}.");
Line();
Line($"Public types read: {visible.Count}. {Totals(visible)}");
if (failures.Count > 0)
{
    Line();
    Line("**This reading is incomplete:**");
    Line();
    foreach (var failure in failures) Line($"- {failure}");
}

var sections = new List<(string Title, string What, List<string> Lines)>
{
    ("Open to derivation, with nothing to override",
        "Public classes and records that are neither sealed, abstract nor static, that an app can derive from (a constructor of theirs is public or protected), that declare no virtual, abstract or protected member of their own (a method, a property, an event, a field or a nested type), and that no assembly here derives from. Each is a candidate to seal: an app can derive from it today, and sealing it after 1.0 is a break. A record's copy constructor, which the compiler writes, is not counted as a way in.",
        nothingToOverride),
    ("Open to derivation on purpose",
        "Public types an app can derive from that are abstract, declare members a subclass overrides or uses, or that something here derives from, with those members. Each is an extension point the review confirms or closes. Constructors are not listed, since an abstract type's protected constructor says nothing by itself, and neither are finalizers and overrides, whose base declared the slot.",
        onPurpose),
    ("Closed to an app by its constructors",
        "Public classes and records left unsealed that no app can derive from, because none of their constructors is public, protected or protected internal: each is private, internal or private protected. Derivation stays inside the assembly.",
        closed),
    ("Interfaces",
        "Every public interface, with how many types across this repository's assemblies implement it. One with no implementation here is a contract only an app fills; one implemented once may be a seam nobody else needs.",
        interfaces),
    ("Settable after construction",
        "Public instance properties with a public setter that is not init-only, and public instance fields that are not read-only, on public classes, structs, records and record structs, but for the attributes and the DOM escape hatch, which follow. Each is state an app can change after it built the value; the review decides whether it should be an init or a constructor argument.",
        settable),
    ("Named arguments of attributes",
        "The settable properties of public attributes: an app writes them as named arguments, `[Page(\"/\", Title = \"…\")]`.",
        namedArguments),
    ("Settable on the DOM escape hatch",
        "The settable properties of `HtmlNode`, `HtmlElement` and `HtmlStyle`, which transcribe the DOM on purpose, and of every type here that derives from them, with how many each has.",
        escapeHatchSetters),
    ("Setters declared on interfaces",
        "Public interfaces that declare a property with a setter that is not init-only: every implementation must accept the write, and every caller may make it.",
        interfaceSetters),
    ("Static state an app can write",
        "Public static fields that are neither read-only nor constant, and public static properties with a public setter. Each is state one part of an app changes for every other.",
        staticState),
    ("Async members without a CancellationToken",
        $"Public members, and protected members of types an app can derive from, that return `Task`, `ValueTask` or their generic forms and take no `CancellationToken`: {uncancellable.Count} of the {asyncMembers.Count} async members read. Overrides are left out, since their base decides their shape.",
        uncancellable),
    ("Tuples in public signatures",
        "Public members, and protected members of types an app can derive from, whose parameters, result or type holds a tuple (`ValueTuple` or `Tuple`), and the types that derive from or implement a type that holds one. A tuple's element names are not read: the signature shows the types.",
        tuples),
    ("Extension methods, by the type they extend",
        "Public extension methods of public static classes, grouped by the type of their first parameter, with the class that holds them, whose namespace an app must import.",
        extensions),
};

Line();
Line("| Reading | Count |");
Line("|---|---|");
foreach (var (title, _, lines) in sections) Line($"| {title} | {lines.Count} |");
Line($"| Public types no sample, template or wiki page names | {unnamed.Sum(assembly => assembly.Unnamed.Count)} |");

foreach (var (title, what, lines) in sections)
{
    Line();
    Line($"## {title} ({lines.Count})");
    Line();
    Line(what);
    Line();
    foreach (var line in lines.Order(StringComparer.Ordinal)) Line($"- {line}");
}

Line();
Line($"## Public types no sample, template or wiki page names ({unnamed.Sum(assembly => assembly.Unnamed.Count)})");
Line();
Line($"Per assembly, the public types whose name appears in none of the {codeRead} C# files of the samples and the templates, "
    + $"nor in the {pagesRead.Count} wiki pages its sidebar lists for app authors (every section but \"How it works\", \"Internals\" and \"Releases\"). "
    + "An attribute counts as named by its name without the suffix, and a static class by one of its methods too. "
    + "A name is matched as a word, so a type named by a common word (`Row`, `Column`, `Text`, `Image`) counts as named wherever the word is written, and the count of types named nowhere is lower than the truth. "
    + "A type nobody names is evidence that an app does not need it, not proof: it may be a seam an app never writes, or a gap in the documentation.");
Line();
Line($"Wiki pages read: {string.Join(", ", pagesRead)}.");
Line();
Line("| Assembly | Public types | Named nowhere |");
Line("|---|---|---|");
foreach (var (name, total, names) in unnamed) Line($"| {name} | {total} | {names.Count} |");
foreach (var (name, _, names) in unnamed.Where(assembly => assembly.Unnamed.Count > 0))
{
    Line();
    Line($"<details><summary>{name} ({names.Count})</summary>");
    Line();
    foreach (var type in names) Line($"- `{type}`");
    Line();
    Line("</details>");
}

if (outPath is null)
{
    Console.Write(output.ToString());
}
else
{
    Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
    File.WriteAllText(outPath, output.ToString());
    Console.Error.WriteLine($"surface-inventory: wrote {Relative(root, outPath)}");
}

foreach (var failure in failures) Console.Error.WriteLine($"surface-inventory: {failure}");
return failures.Count == 0 ? 0 : 1;

// The classes and records split by how they may be derived from, then the other kinds.
static string Totals(IReadOnlyList<TypeShape> types)
{
    string Split(string kind, string plural)
    {
        var of = types.Where(type => type.Kind == kind).ToList();
        var parts = new List<string> { $"sealed {of.Count(type => type.Sealed)}", $"abstract {of.Count(type => type.Abstract)}" };
        if (kind == "class") parts.Add($"static {of.Count(type => type.Static)}");
        parts.Add($"open {of.Count(type => !type.Sealed && !type.Abstract && !type.Static)}");
        var closedToApps = of.Count(type => !type.Sealed && !type.Static && !type.Derivable);
        return $"{of.Count} {plural} ({string.Join(", ", parts)}; {closedToApps} of the abstract and open ones closed to an app by their constructors)";
    }

    var others = types.Where(type => type.Kind is not ("class" or "record"))
        .GroupBy(type => type.Kind).OrderBy(group => group.Key, StringComparer.Ordinal)
        .Select(group => $"{group.Count()} {group.Key}s");
    return $"{Split("class", "classes")}; {Split("record", "records")}; {string.Join(", ", others)}.";
}

static IEnumerable<string> Segments(string root, string path) => Path.GetRelativePath(root, path).Split(Path.DirectorySeparatorChar);

static string Relative(string root, string path) => Path.GetRelativePath(root, path).Replace(Path.DirectorySeparatorChar, '/');

// The <AssemblyName> a project file writes, or its file's name when it writes none; null when it computes one.
static string? DeclaredAssemblyName(string project)
{
    var match = Regex.Match(File.ReadAllText(project), "<AssemblyName>([^<]*)</AssemblyName>");
    if (!match.Success) return Path.GetFileNameWithoutExtension(project);
    return match.Groups[1].Value.Contains("$(", StringComparison.Ordinal) ? null : match.Groups[1].Value.Trim();
}

// A project's own output, bin/<configuration>/<tfm>/<name>.dll: in the target frameworks the project names, the newest
// of them, and anywhere under bin/<configuration> only when it names none. The same as scripts/registration-probe.cs.
static string? Built(string project, string configuration, string name)
{
    var bin = Path.Combine(Path.GetDirectoryName(project)!, "bin", configuration);
    if (!Directory.Exists(bin)) return null;
    var frameworks = Regex.Match(File.ReadAllText(project), "<TargetFrameworks?>([^<$]*)</TargetFrameworks?>") is { Success: true } declared
        ? declared.Groups[1].Value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        : [];
    var candidates = frameworks.Length > 0
        ? frameworks.Select(framework => Path.Combine(bin, framework, name + ".dll")).Where(File.Exists)
        : Directory.GetFiles(bin, name + ".dll", SearchOption.AllDirectories);
    return candidates.OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
}

// The project's newest source file when it is newer than the assembly built from it, or null when the build is current.
// The same as scripts/registration-probe.cs.
static string? Stale(string project, string built)
{
    var directory = Path.GetDirectoryName(project)!;
    var newest = Directory.EnumerateFiles(directory, "*.*", SearchOption.AllDirectories)
        .Where(file => file.EndsWith(".cs", StringComparison.Ordinal) || file.EndsWith(".csproj", StringComparison.Ordinal))
        .Where(file => !Path.GetRelativePath(directory, file).Split(Path.DirectorySeparatorChar).Any(segment => segment is "bin" or "obj"))
        .OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
    return newest is not null && File.GetLastWriteTimeUtc(newest) > File.GetLastWriteTimeUtc(built) ? newest : null;
}

// What MSBuild says of a project in this configuration: its assembly's name, its surface class (_EqSurface,
// Directory.Build.targets) and where its build writes the assembly. Null when it cannot evaluate the project.
static Asked? Ask(string project, string configuration)
{
    var start = new System.Diagnostics.ProcessStartInfo("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true };
    foreach (var argument in new[] { "msbuild", project, "-nologo", $"-p:Configuration={configuration}",
                 "-getProperty:AssemblyName", "-getProperty:_EqSurface", "-getProperty:TargetPath" })
        start.ArgumentList.Add(argument);
    using var process = System.Diagnostics.Process.Start(start)!;
    var errors = process.StandardError.ReadToEndAsync();
    var output = process.StandardOutput.ReadToEnd();
    process.WaitForExit();
    _ = errors.Result;
    if (process.ExitCode != 0) return null;
    try
    {
        var properties = JsonDocument.Parse(output).RootElement.GetProperty("Properties");
        string? Get(string name) => properties.TryGetProperty(name, out var value) && value.GetString() is { Length: > 0 } text ? text : null;
        return new Asked(Get("AssemblyName") ?? Path.GetFileNameWithoutExtension(project), Get("_EqSurface"), Get("TargetPath"));
    }
    catch (JsonException)
    {
        return null;
    }
}

// The wiki's clone, where the docs guards find it (tests/eQuantic.UI.Web.Tests/WikiClone.cs): the directory EQ_WIKI_DIR
// names, or equantic-ui.wiki beside the repository. A directory without Home.md is not the wiki.
static string? WikiDirectory(string root, out string? problem)
{
    var named = Environment.GetEnvironmentVariable("EQ_WIKI_DIR");
    var directory = named ?? Path.Combine(Path.GetDirectoryName(root)!, "equantic-ui.wiki");
    problem = null;
    if (named is { Length: 0 }) problem = "EQ_WIKI_DIR is set and empty: unset it to read the clone beside the repository, or name a checkout of the wiki";
    else if (!Directory.Exists(directory)) problem = $"the wiki is not at {directory}: clone it there, or name a checkout with EQ_WIKI_DIR";
    else if (!File.Exists(Path.Combine(directory, "Home.md"))) problem = $"{directory} has no Home.md, so it is not a checkout of the wiki";
    return problem is null ? Path.GetFullPath(directory) : null;
}

// The English pages the sidebar lists for app authors: every section but how it works, the internals and the releases.
static List<string> AppAuthorPages(string sidebar)
{
    var pages = new List<string>();
    if (!File.Exists(sidebar)) return pages;
    var forAuthors = false;
    foreach (var line in File.ReadLines(sidebar))
    {
        if (Regex.Match(line, @"^\*\*(?<title>.+)\*\*\s*$") is { Success: true } heading)
        {
            var title = heading.Groups["title"].Value;
            forAuthors = !new[] { "How it works", "Internals", "Releases" }.Any(other => title.Contains(other, StringComparison.Ordinal));
            continue;
        }
        if (!forAuthors) continue;
        foreach (Match link in Regex.Matches(line, @"\]\((?<page>[^)#\s]+)(?:#[^)]*)?\)"))
        {
            var page = link.Groups["page"].Value;
            if (!page.Contains("://", StringComparison.Ordinal) && !pages.Contains(page, StringComparer.Ordinal)) pages.Add(page);
        }
    }
    return pages;
}

static string? Commit(string root)
{
    try
    {
        var start = new System.Diagnostics.ProcessStartInfo("git") { RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in new[] { "-C", root, "rev-parse", "--short=9", "HEAD" }) start.ArgumentList.Add(argument);
        using var process = System.Diagnostics.Process.Start(start)!;
        var output = process.StandardOutput.ReadToEnd().Trim();
        process.StandardError.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode == 0 && output.Length > 0 ? output : null;
    }
    catch (System.ComponentModel.Win32Exception)
    {
        return null;
    }
}

/// <summary>What MSBuild answered for a project.</summary>
sealed record Asked(string AssemblyName, string? Surface, string? TargetPath);

/// <summary>One built assembly: its name, its surface class and the types it defines.</summary>
sealed record Assembly(string Name, string? Surface, IReadOnlyList<TypeShape> Types)
{
    public static Assembly Read(string path)
    {
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        var name = reader.GetString(reader.GetAssemblyDefinition().Name);
        var types = reader.TypeDefinitions.Select(handle => TypeShape.Read(reader, handle))
            .Where(type => type is not null).Select(type => type!).ToList();
        return new Assembly(name, Metadata(reader).GetValueOrDefault("eQuantic.Surface"), types);
    }

    /// <summary>The assembly's AssemblyMetadata pairs: the attribute's blob is the prolog and two serialized strings.</summary>
    private static Dictionary<string, string> Metadata(MetadataReader reader)
    {
        var pairs = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var handle in reader.GetAssemblyDefinition().GetCustomAttributes())
        {
            var attribute = reader.GetCustomAttribute(handle);
            if (Names.AttributeName(reader, attribute) != "System.Reflection.AssemblyMetadataAttribute") continue;
            var blob = reader.GetBlobReader(attribute.Value);
            if (blob.ReadUInt16() != 1) continue;
            var key = blob.ReadSerializedString();
            var value = blob.ReadSerializedString();
            if (key is not null && value is not null) pairs[key] = value;
        }
        return pairs;
    }
}

/// <summary>A member's signature as the review reads it, and the three things it asks of it.</summary>
sealed record Member(string Signature, bool ReturnsTask, bool TakesCancellationToken, bool HoldsTuple);

/// <summary>An extension method: the type its first parameter extends, and its name.</summary>
sealed record Extension(string Extended, string Name);

/// <summary>What the review asks of one type: its kind, how it may be derived from, and what an app can change on it.</summary>
sealed record TypeShape(
    string Key,
    string Display,
    string Simple,
    string Kind,
    bool Visible,
    bool Sealed,
    bool Abstract,
    bool Static,
    bool Derivable,
    string ConstructorAccess,
    string? BaseType,
    IReadOnlyList<string> Interfaces,
    IReadOnlyList<string> TupleBases,
    IReadOnlyList<string> ExtensionPoints,
    IReadOnlyList<string> SettableProperties,
    IReadOnlyList<string> WritableStatics,
    IReadOnlyList<Member> Members,
    IReadOnlyList<Extension> ExtensionMethods,
    IReadOnlyList<string> StaticMethodNames)
{
    private static readonly string[] Tasks =
    [
        "System.Threading.Tasks.Task", "System.Threading.Tasks.Task`1",
        "System.Threading.Tasks.ValueTask", "System.Threading.Tasks.ValueTask`1",
    ];

    public static TypeShape? Read(MetadataReader reader, TypeDefinitionHandle handle)
    {
        var definition = reader.GetTypeDefinition(handle);
        var simple = reader.GetString(definition.Name);
        // The module's own <Module> type, and what the compiler writes for lambdas, iterators and extension blocks.
        if (simple == "<Module>" || simple.Contains('<')) return null;

        var attributes = definition.Attributes;
        var methods = definition.GetMethods().Select(method => (Handle: method, Definition: reader.GetMethodDefinition(method))).ToList();
        var isInterface = (attributes & TypeAttributes.Interface) != 0;
        var baseType = definition.BaseType.IsNil ? null : Names.Key(reader, definition.BaseType);
        var isValueType = baseType is "System.ValueType" or "System.Enum";
        var isRecord = methods.Any(method => reader.GetString(method.Definition.Name) == "<Clone>$")
            || (isValueType && methods.Any(method => reader.GetString(method.Definition.Name) == "PrintMembers"));
        var kind = isInterface ? "interface"
            : baseType == "System.Enum" ? "enum"
            : baseType == "System.MulticastDelegate" ? "delegate"
            : isValueType ? (isRecord ? "record struct" : "struct")
            : isRecord ? "record" : "class";
        var sealedFlag = (attributes & TypeAttributes.Sealed) != 0;
        var abstractFlag = (attributes & TypeAttributes.Abstract) != 0;
        var isStatic = sealedFlag && abstractFlag && !isInterface;
        var isSealed = sealedFlag && !abstractFlag;
        var key = Names.Key(reader, handle);
        var context = new GenericNames(definition.GetGenericParameters().Select(parameter => reader.GetString(reader.GetGenericParameter(parameter).Name)).ToImmutableArray(), []);
        var provider = Names.Provider;

        // The accessors, so a property's or an event's methods are written as the property or the event.
        var accessorOf = new Dictionary<MethodDefinitionHandle, (string Owner, string Role)>();
        foreach (var property in definition.GetProperties().Select(reader.GetPropertyDefinition))
        {
            var name = reader.GetString(property.Name);
            var accessors = property.GetAccessors();
            if (!accessors.Getter.IsNil) accessorOf[accessors.Getter] = (name, "get");
            if (!accessors.Setter.IsNil) accessorOf[accessors.Setter] = (name, "set");
        }
        foreach (var @event in definition.GetEvents().Select(reader.GetEventDefinition))
        {
            var name = reader.GetString(@event.Name);
            var accessors = @event.GetAccessors();
            if (!accessors.Adder.IsNil) accessorOf[accessors.Adder] = (name, "event");
            if (!accessors.Remover.IsNil) accessorOf[accessors.Remover] = (name, "event");
        }

        // Whether an app can derive: some instance constructor it reaches, public or protected. A record's copy
        // constructor, which the compiler writes for every unsealed record, is not a way in that anyone chose.
        var constructors = methods.Where(method => reader.GetString(method.Definition.Name) == ".ctor").ToList();
        bool IsCopyConstructor(MethodDefinition constructor)
        {
            if (!isRecord) return false;
            var signature = constructor.DecodeSignature(provider, context);
            return signature.ParameterTypes.Length == 1 && signature.ParameterTypes[0].Raw == key;
        }
        var reachableConstructors = constructors.Where(method => Reachable(method.Definition.Attributes) && !IsCopyConstructor(method.Definition)).ToList();
        var derivable = !isInterface && kind is "class" or "record" && !isSealed && !isStatic && reachableConstructors.Count > 0;
        var constructorAccess = constructors.Count == 0
            ? "no constructor"
            : "constructors " + string.Join(", ", constructors.Where(method => !IsCopyConstructor(method.Definition))
                .Select(method => Access(method.Definition.Attributes)).Distinct().Order(StringComparer.Ordinal));

        // Members an app reaches only by deriving: a virtual it may override that this type declares (a new slot, not
        // final), an abstract one, a protected method, field or nested type. A record's own compiler-written members are
        // its shape, not a decision, and are left out; so are constructors, finalizers and overrides, whose base declared
        // the slot.
        var points = new List<string>();
        var pointAccessors = new Dictionary<string, (string Label, List<string> Roles)>(StringComparer.Ordinal);
        if (!isInterface && kind is "class" or "record")
        {
            foreach (var (methodHandle, method) in methods)
            {
                var name = reader.GetString(method.Name);
                if (name.Contains('<') || name is ".ctor" or ".cctor" or "Finalize" || (isRecord && IsRecordMachinery(name))) continue;
                var flags = method.Attributes;
                if ((flags & MethodAttributes.Virtual) != 0 && (flags & MethodAttributes.NewSlot) == 0) continue;
                var overridable = (flags & MethodAttributes.Virtual) != 0 && (flags & MethodAttributes.Final) == 0
                    && (flags & MethodAttributes.NewSlot) != 0;
                var isProtected = (flags & MethodAttributes.MemberAccessMask) is MethodAttributes.Family or MethodAttributes.FamORAssem;
                if (!Reachable(flags) || !(overridable || isProtected)) continue;
                var label = Access(flags) + ((flags & MethodAttributes.Abstract) != 0 ? " abstract" : overridable ? " virtual" : "");
                if (accessorOf.TryGetValue(methodHandle, out var accessor))
                {
                    if (!pointAccessors.TryGetValue(accessor.Owner, out var entry))
                        pointAccessors[accessor.Owner] = entry = (label, new List<string>());
                    if (!entry.Roles.Contains(accessor.Role)) entry.Roles.Add(accessor.Role);
                }
                else
                {
                    points.Add($"{label} {name}()");
                }
            }
            foreach (var (owner, (label, roles)) in pointAccessors)
                points.Add(roles.Contains("event") ? $"{label} event {owner}" : $"{label} {owner} {{ {string.Join(" ", roles.Select(role => role + ";"))} }}");
            foreach (var field in definition.GetFields().Select(reader.GetFieldDefinition))
            {
                var name = reader.GetString(field.Name);
                var access = field.Attributes & FieldAttributes.FieldAccessMask;
                if (name.Contains('<') || access is not (FieldAttributes.Family or FieldAttributes.FamORAssem)) continue;
                points.Add($"{(access == FieldAttributes.Family ? "protected" : "protected internal")} field {name}");
            }
            foreach (var nested in definition.GetNestedTypes().Select(reader.GetTypeDefinition))
            {
                var name = reader.GetString(nested.Name);
                var access = nested.Attributes & TypeAttributes.VisibilityMask;
                if (name.Contains('<') || access is not (TypeAttributes.NestedFamily or TypeAttributes.NestedFamORAssem)) continue;
                points.Add($"{(access == TypeAttributes.NestedFamily ? "protected" : "protected internal")} nested type {Names.Simple(name)}");
            }
        }

        // What an app can write after construction: instance setters, the static ones apart.
        var settable = new List<string>();
        var statics = new List<string>();
        foreach (var property in definition.GetProperties().Select(reader.GetPropertyDefinition))
        {
            var setter = property.GetAccessors().Setter;
            if (setter.IsNil) continue;
            var set = reader.GetMethodDefinition(setter);
            if ((set.Attributes & MethodAttributes.MemberAccessMask) != MethodAttributes.Public || IsInitOnly(reader, set)) continue;
            if ((set.Attributes & MethodAttributes.Static) != 0) statics.Add(reader.GetString(property.Name));
            else if (kind is not ("enum" or "delegate")) settable.Add(reader.GetString(property.Name));
        }
        if (kind is not ("enum" or "delegate"))
            settable.AddRange(definition.GetFields().Select(reader.GetFieldDefinition)
                .Where(field => (field.Attributes & (FieldAttributes.Static | FieldAttributes.InitOnly | FieldAttributes.Literal | FieldAttributes.SpecialName)) == 0
                    && (field.Attributes & FieldAttributes.FieldAccessMask) == FieldAttributes.Public)
                .Select(field => $"{reader.GetString(field.Name)} (field)"));
        statics.AddRange(definition.GetFields().Select(reader.GetFieldDefinition)
            .Where(field => (field.Attributes & FieldAttributes.Static) != 0
                && (field.Attributes & FieldAttributes.FieldAccessMask) == FieldAttributes.Public
                && (field.Attributes & (FieldAttributes.InitOnly | FieldAttributes.Literal)) == 0)
            .Select(field => reader.GetString(field.Name)));

        // The members an app reaches: public, or protected on a type it can derive from; never an override, whose
        // base decides its shape.
        bool Reaches(MethodAttributes flags) =>
            (flags & MethodAttributes.MemberAccessMask) == MethodAttributes.Public
            || (derivable && (flags & MethodAttributes.MemberAccessMask) is MethodAttributes.Family or MethodAttributes.FamORAssem);
        static bool IsOverride(MethodAttributes flags) => (flags & MethodAttributes.Virtual) != 0 && (flags & MethodAttributes.NewSlot) == 0;

        var members = new List<Member>();
        var extensions = new List<Extension>();
        var staticMethodNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (methodHandle, method) in methods)
        {
            var name = reader.GetString(method.Name);
            var flags = method.Attributes;
            if (name.Contains('<') || (flags & MethodAttributes.SpecialName) != 0 || !Reaches(flags) || IsOverride(flags)) continue;
            if (kind == "delegate" && name != "Invoke") continue;
            if (isStatic && (flags & MethodAttributes.Static) != 0) staticMethodNames.Add(name);

            var methodContext = context with
            {
                Method = method.GetGenericParameters().Select(parameter => reader.GetString(reader.GetGenericParameter(parameter).Name)).ToImmutableArray(),
            };
            var signature = method.DecodeSignature(provider, methodContext);
            var parameterNames = new string?[signature.ParameterTypes.Length];
            foreach (var parameter in method.GetParameters().Select(reader.GetParameter))
                if (parameter.SequenceNumber > 0 && parameter.SequenceNumber <= parameterNames.Length)
                    parameterNames[parameter.SequenceNumber - 1] = reader.GetString(parameter.Name);
            var parameters = string.Join(", ", signature.ParameterTypes.Select((type, index) =>
                parameterNames[index] is { Length: > 0 } parameterName ? $"{type.Text} {parameterName}" : type.Text));
            var generic = methodContext.Method.Length == 0 ? "" : $"<{string.Join(", ", methodContext.Method)}>";
            var written = kind == "delegate"
                ? $"Invoke({parameters}) → {signature.ReturnType.Text}"
                : $"{name}{generic}({parameters}) → {signature.ReturnType.Text}";
            members.Add(new Member(
                written,
                Tasks.Contains(signature.ReturnType.Raw, StringComparer.Ordinal),
                signature.ParameterTypes.Any(type => type.Raw == "System.Threading.CancellationToken"
                    || type.Text is "CancellationToken?"),
                signature.ReturnType.HoldsTuple || signature.ParameterTypes.Any(type => type.HoldsTuple)));

            if (isStatic && signature.ParameterTypes.Length > 0
                && method.GetCustomAttributes().Any(attribute => Names.AttributeName(reader, reader.GetCustomAttribute(attribute)) == "System.Runtime.CompilerServices.ExtensionAttribute"))
                extensions.Add(new Extension(signature.ParameterTypes[0].Text, name));
        }
        foreach (var property in definition.GetProperties().Select(reader.GetPropertyDefinition))
        {
            var accessors = property.GetAccessors();
            var any = new[] { accessors.Getter, accessors.Setter }.Where(accessor => !accessor.IsNil)
                .Select(reader.GetMethodDefinition).Where(accessor => Reaches(accessor.Attributes) && !IsOverride(accessor.Attributes)).ToList();
            if (any.Count == 0) continue;
            var signature = property.DecodeSignature(provider, context);
            var indexer = signature.ParameterTypes.Length == 0 ? "" : $"[{string.Join(", ", signature.ParameterTypes.Select(type => type.Text))}]";
            members.Add(new Member($"{reader.GetString(property.Name)}{indexer} : {signature.ReturnType.Text}", false, false,
                signature.ReturnType.HoldsTuple || signature.ParameterTypes.Any(type => type.HoldsTuple)));
        }
        foreach (var field in definition.GetFields().Select(reader.GetFieldDefinition))
        {
            var access = field.Attributes & FieldAttributes.FieldAccessMask;
            if (!(access == FieldAttributes.Public || (derivable && access is FieldAttributes.Family or FieldAttributes.FamORAssem))) continue;
            if (kind == "enum") continue;
            var type = field.DecodeSignature(provider, context);
            members.Add(new Member($"{reader.GetString(field.Name)} : {type.Text}", false, false, type.HoldsTuple));
        }
        foreach (var @event in definition.GetEvents().Select(reader.GetEventDefinition))
        {
            var adder = @event.GetAccessors().Adder;
            if (adder.IsNil || !Reaches(reader.GetMethodDefinition(adder).Attributes)) continue;
            var type = Names.Decode(reader, @event.Type, context);
            members.Add(new Member($"{reader.GetString(@event.Name)} : event {type.Text}", false, false, type.HoldsTuple));
        }

        var bases = definition.GetInterfaceImplementations().Select(implementation => reader.GetInterfaceImplementation(implementation).Interface).ToList();
        if (!definition.BaseType.IsNil) bases.Insert(0, definition.BaseType);
        var tupleBases = bases.Select(handle => Names.Decode(reader, handle, context)).Where(type => type.HoldsTuple).Select(type => type.Text).ToList();

        return new TypeShape(
            key,
            Names.Display(reader, handle),
            Names.Simple(reader.GetString(definition.Name)),
            kind,
            IsVisible(reader, definition),
            isSealed,
            abstractFlag && !sealedFlag && !isInterface,
            isStatic,
            derivable,
            constructorAccess,
            baseType,
            definition.GetInterfaceImplementations()
                .Select(implementation => Names.Key(reader, reader.GetInterfaceImplementation(implementation).Interface)).ToList(),
            tupleBases,
            points.Distinct(StringComparer.Ordinal).ToList(),
            isInterface || kind is "class" or "struct" or "record" or "record struct" ? settable : [],
            statics,
            members,
            extensions,
            staticMethodNames.Order(StringComparer.Ordinal).ToList());
    }

    /// <summary>Whether an app outside the assembly reaches a member: public, protected, or protected internal.</summary>
    private static bool Reachable(MethodAttributes flags) =>
        (flags & MethodAttributes.MemberAccessMask) is MethodAttributes.Public or MethodAttributes.Family or MethodAttributes.FamORAssem;

    private static string Access(MethodAttributes flags) => (flags & MethodAttributes.MemberAccessMask) switch
    {
        MethodAttributes.Public => "public",
        MethodAttributes.Family => "protected",
        MethodAttributes.FamORAssem => "protected internal",
        MethodAttributes.FamANDAssem => "private protected",
        MethodAttributes.Assembly => "internal",
        _ => "private",
    };

    /// <summary>The members the compiler writes into every record, which no developer declared.</summary>
    private static bool IsRecordMachinery(string name) =>
        name is "get_EqualityContract" or "PrintMembers" or "Equals" or "GetHashCode" or "ToString" or "Deconstruct";

    /// <summary>Whether a setter is init-only: its return type carries the IsExternalInit modifier.</summary>
    private static bool IsInitOnly(MetadataReader reader, MethodDefinition setter)
    {
        var blob = reader.GetBlobReader(setter.Signature);
        blob.ReadSignatureHeader();
        blob.ReadCompressedInteger(); // parameter count
        while (blob.RemainingBytes > 0)
        {
            var code = blob.ReadSignatureTypeCode();
            if (code is not (SignatureTypeCode.RequiredModifier or SignatureTypeCode.OptionalModifier)) return false;
            if (Names.Key(reader, blob.ReadTypeHandle()) == "System.Runtime.CompilerServices.IsExternalInit") return true;
        }
        return false;
    }

    /// <summary>Whether an app sees the type: public, or nested public or protected inside a type it sees.</summary>
    private static bool IsVisible(MetadataReader reader, TypeDefinition definition)
    {
        var visibility = definition.Attributes & TypeAttributes.VisibilityMask;
        if (visibility == TypeAttributes.Public) return true;
        if (visibility is not (TypeAttributes.NestedPublic or TypeAttributes.NestedFamily or TypeAttributes.NestedFamORAssem)) return false;
        return IsVisible(reader, reader.GetTypeDefinition(definition.GetDeclaringType()));
    }
}

/// <summary>The names of a type's and a method's generic parameters, for a signature that refers to them by position.</summary>
sealed record GenericNames(ImmutableArray<string> Type, ImmutableArray<string> Method);

/// <summary>A type in a signature: as C# writes it, its metadata name (<c>System.Threading.Tasks.Task`1</c>, for a
/// constructed one the generic's), and whether a tuple is in it anywhere.</summary>
readonly record struct Sig(string Text, string Raw, bool HoldsTuple);

/// <summary>Names as the review writes them, and as the metadata keys them.</summary>
sealed class Names : ISignatureTypeProvider<Sig, GenericNames>
{
    public static readonly Names Provider = new();

    /// <summary>A type's key, its namespace and any type it is nested in included (<c>+</c> between them), generic
    /// arity kept (<c>List`1</c>), so a base type and its definition compare equal across assemblies.</summary>
    public static string Key(MetadataReader reader, EntityHandle handle) => handle.Kind switch
    {
        HandleKind.TypeDefinition => Key(reader, (TypeDefinitionHandle)handle),
        HandleKind.TypeReference => Reference(reader, (TypeReferenceHandle)handle),
        HandleKind.TypeSpecification => Specification(reader, (TypeSpecificationHandle)handle),
        _ => string.Empty,
    };

    public static string Key(MetadataReader reader, TypeDefinitionHandle handle)
    {
        var definition = reader.GetTypeDefinition(handle);
        var name = reader.GetString(definition.Name);
        var declaring = definition.GetDeclaringType();
        return declaring.IsNil ? Join(reader.GetString(definition.Namespace), name) : $"{Key(reader, declaring)}+{name}";
    }

    private static string Reference(MetadataReader reader, TypeReferenceHandle handle)
    {
        var reference = reader.GetTypeReference(handle);
        var name = reader.GetString(reference.Name);
        return reference.ResolutionScope.Kind == HandleKind.TypeReference
            ? $"{Reference(reader, (TypeReferenceHandle)reference.ResolutionScope)}+{name}"
            : Join(reader.GetString(reference.Namespace), name);
    }

    /// <summary>A constructed generic base or interface (<c>Base&lt;int&gt;</c>) keyed by its definition.</summary>
    private static string Specification(MetadataReader reader, TypeSpecificationHandle handle)
    {
        var blob = reader.GetBlobReader(reader.GetTypeSpecification(handle).Signature);
        return blob.ReadSignatureTypeCode() == SignatureTypeCode.GenericTypeInstance
            && blob.ReadSignatureTypeCode() is SignatureTypeCode.TypeHandle or (SignatureTypeCode)0x11 or (SignatureTypeCode)0x12
                ? Key(reader, blob.ReadTypeHandle())
                : string.Empty;
    }

    /// <summary>A type definition as C# writes it, with its namespace and its generic parameters by name:
    /// <c>eQuantic.UI.Charts.ApexCharts.ApexChart&lt;T&gt;</c>.</summary>
    public static string Display(MetadataReader reader, TypeDefinitionHandle handle)
    {
        var definition = reader.GetTypeDefinition(handle);
        var parameters = definition.GetGenericParameters().Select(parameter => reader.GetString(reader.GetGenericParameter(parameter).Name)).ToList();
        var key = Key(reader, handle);
        var outermost = handle;
        while (!reader.GetTypeDefinition(outermost).GetDeclaringType().IsNil) outermost = reader.GetTypeDefinition(outermost).GetDeclaringType();
        var space = reader.GetString(reader.GetTypeDefinition(outermost).Namespace);
        var path = space.Length == 0 ? key : key[(space.Length + 1)..];
        return Join(space, Generic(path, parameters));
    }

    /// <summary>A type's own name as an app writes it: no arity, no type it is nested in.</summary>
    public static string Simple(string name) => Regex.Replace(name, "`[0-9]+$", "");

    /// <summary>A nested path (<c>Outer`1+Inner`1</c>) with its generic arguments in place: <c>Outer&lt;A&gt;.Inner&lt;B&gt;</c>.</summary>
    private static string Generic(string path, IReadOnlyList<string> arguments)
    {
        var used = 0;
        var segments = new List<string>();
        foreach (var segment in path.Split('+'))
        {
            var match = Regex.Match(segment, "^(?<name>.*)`(?<arity>[0-9]+)$");
            if (!match.Success) { segments.Add(segment); continue; }
            var arity = int.Parse(match.Groups["arity"].Value);
            var mine = arguments.Skip(used).Take(arity).ToList();
            used += arity;
            segments.Add($"{match.Groups["name"].Value}<{string.Join(", ", mine)}>");
        }
        return string.Join(".", segments);
    }

    /// <summary>A type handle met outside a signature blob (a base type, an interface, an event's type), decoded.</summary>
    public static Sig Decode(MetadataReader reader, EntityHandle handle, GenericNames context) => handle.Kind switch
    {
        HandleKind.TypeDefinition => Provider.GetTypeFromDefinition(reader, (TypeDefinitionHandle)handle, 0),
        HandleKind.TypeReference => Provider.GetTypeFromReference(reader, (TypeReferenceHandle)handle, 0),
        HandleKind.TypeSpecification => reader.GetTypeSpecification((TypeSpecificationHandle)handle).DecodeSignature(Provider, context),
        _ => new Sig("?", "", false),
    };

    private static string Join(string space, string name) => space.Length == 0 ? name : $"{space}.{name}";

    public static string AttributeName(MetadataReader reader, CustomAttribute attribute)
    {
        EntityHandle type = attribute.Constructor.Kind switch
        {
            HandleKind.MemberReference => reader.GetMemberReference((MemberReferenceHandle)attribute.Constructor).Parent,
            HandleKind.MethodDefinition => reader.GetMethodDefinition((MethodDefinitionHandle)attribute.Constructor).GetDeclaringType(),
            _ => default,
        };
        return type.IsNil ? string.Empty : Key(reader, type);
    }

    private static bool IsTuple(string raw) => raw.StartsWith("System.ValueTuple`", StringComparison.Ordinal) || raw.StartsWith("System.Tuple`", StringComparison.Ordinal);

    /// <summary>A named type outside a signature's own syntax: written without its namespace, as code that imports it does.</summary>
    private static Sig Named(string raw)
    {
        var space = raw.LastIndexOf('.', raw.IndexOf('+') is var plus and >= 0 ? plus : raw.Length - 1);
        var path = space < 0 ? raw : raw[(space + 1)..];
        return new Sig(Regex.Replace(path.Replace('+', '.'), "`[0-9]+", ""), raw, IsTuple(raw));
    }

    public Sig GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind) => Named(Key(reader, handle));

    public Sig GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind) => Named(Reference(reader, handle));

    public Sig GetTypeFromSpecification(MetadataReader reader, GenericNames context, TypeSpecificationHandle handle, byte rawTypeKind) =>
        reader.GetTypeSpecification(handle).DecodeSignature(this, context);

    public Sig GetGenericInstantiation(Sig generic, ImmutableArray<Sig> arguments)
    {
        var holdsTuple = generic.HoldsTuple || arguments.Any(argument => argument.HoldsTuple);
        if (generic.Raw == "System.Nullable`1") return new Sig(arguments[0].Text + "?", generic.Raw, holdsTuple);
        if (generic.Raw.StartsWith("System.ValueTuple`", StringComparison.Ordinal))
        {
            var elements = arguments.Select(argument => argument.Text).ToList();
            // The eighth argument of a long tuple is the tuple of the rest.
            if (elements.Count == 8 && arguments[7].Raw.StartsWith("System.ValueTuple`", StringComparison.Ordinal))
                elements[7] = arguments[7].Text[1..^1];
            return new Sig($"({string.Join(", ", elements)})", generic.Raw, true);
        }
        var space = generic.Raw.LastIndexOf('.', generic.Raw.IndexOf('+') is var plus and >= 0 ? plus : generic.Raw.Length - 1);
        var path = space < 0 ? generic.Raw : generic.Raw[(space + 1)..];
        return new Sig(Generic(path, arguments.Select(argument => argument.Text).ToList()), generic.Raw, holdsTuple);
    }

    public Sig GetGenericMethodParameter(GenericNames context, int index) =>
        new(index < context.Method.Length ? context.Method[index] : $"TMethod{index}", $"!!{index}", false);

    public Sig GetGenericTypeParameter(GenericNames context, int index) =>
        new(index < context.Type.Length ? context.Type[index] : $"T{index}", $"!{index}", false);

    public Sig GetArrayType(Sig element, ArrayShape shape) => element with { Text = $"{element.Text}[{new string(',', shape.Rank - 1)}]", Raw = element.Raw + "[]" };

    public Sig GetSZArrayType(Sig element) => element with { Text = element.Text + "[]", Raw = element.Raw + "[]" };

    public Sig GetByReferenceType(Sig element) => element with { Text = "ref " + element.Text };

    public Sig GetPointerType(Sig element) => element with { Text = element.Text + "*", Raw = element.Raw + "*" };

    public Sig GetPinnedType(Sig element) => element;

    public Sig GetModifiedType(Sig modifier, Sig unmodified, bool isRequired) => unmodified;

    public Sig GetFunctionPointerType(MethodSignature<Sig> signature) =>
        new($"delegate*<{string.Join(", ", signature.ParameterTypes.Append(signature.ReturnType).Select(type => type.Text))}>", "delegate*",
            signature.ReturnType.HoldsTuple || signature.ParameterTypes.Any(type => type.HoldsTuple));

    public Sig GetPrimitiveType(PrimitiveTypeCode code) => new(code switch
    {
        PrimitiveTypeCode.Boolean => "bool",
        PrimitiveTypeCode.Byte => "byte",
        PrimitiveTypeCode.SByte => "sbyte",
        PrimitiveTypeCode.Char => "char",
        PrimitiveTypeCode.Int16 => "short",
        PrimitiveTypeCode.UInt16 => "ushort",
        PrimitiveTypeCode.Int32 => "int",
        PrimitiveTypeCode.UInt32 => "uint",
        PrimitiveTypeCode.Int64 => "long",
        PrimitiveTypeCode.UInt64 => "ulong",
        PrimitiveTypeCode.Single => "float",
        PrimitiveTypeCode.Double => "double",
        PrimitiveTypeCode.IntPtr => "nint",
        PrimitiveTypeCode.UIntPtr => "nuint",
        PrimitiveTypeCode.Object => "object",
        PrimitiveTypeCode.String => "string",
        PrimitiveTypeCode.Void => "void",
        _ => code.ToString(),
    }, $"System.{code}", false);
}
