using System.IO.Compression;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// What a change itself added to the served runtime (#1922): the bundle this checkout serves, against the bundle
/// of the commit the change is measured from, built from that commit's sources with the embedded bun and the
/// arguments the Server's <c>BundleRuntime</c> builds its own with. The base and the deltas only say what the
/// runtime may weigh, so growth under their 1% margin passed unrecorded, and the first change to cross it was
/// handed everyone else's bytes: #1913, whose own growth was 106 bytes, met a ceiling 3,907 bytes of others' growth
/// had brought down to it.
/// </summary>
internal static partial class ChangeGrowth
{
    private const string Runtime = "src/eQuantic.UI.Runtime";
    private const string Resources = "src/eQuantic.UI.Sdk/Resources";
    private const string Server = "src/eQuantic.UI.Server/eQuantic.UI.Server.csproj";

    /// <summary>
    /// The commit a change is measured from: the one <paramref name="variable"/> names; on a named branch, where it leaves
    /// <c>origin/main</c>; anywhere else, the checkout's first parent, which is <c>main</c> in a pull request's
    /// merge ref, what the queue already holds in a merge queue's run, and the commit before on <c>main</c>. Null
    /// where none can be read, a checkout of one commit with no parent (CI's test job fetches two).
    /// </summary>
    public static string? Base(string root, string variable = "EQ_RUNTIME_BASE")
    {
        if (Environment.GetEnvironmentVariable(variable) is { Length: > 0 } given) return Commit(root, given);
        if (ChangeDelta.ChangeName(root) is not null && Git(root, "merge-base", "HEAD", "origin/main") is { } forked)
            return forked;
        return Commit(root, "HEAD^1");
    }

    /// <summary>
    /// The files a page downloads of <paramref name="commit"/>'s runtime, built as the Server's BundleRuntime builds it: its one
    /// <c>runtime.js</c> where the commit bundles the runtime whole, and the core's closure, the entry and the chunks it imports,
    /// where the commit holds the runtime's set (#2196). The set is built by the commit's OWN eqc (<see cref="EqcAt"/>), as it is
    /// bundled by the commit's own bun: a change to how eqc builds the set is a change to the runtime, measured like any other.
    /// </summary>
    public static IReadOnlyList<byte[]> BundleAt(string root, string commit)
    {
        var work = TemporaryFolder("eq-runtime-base-");
        try
        {
            // The commit's own bun too, so a change that moves the bun is measured by what the new one writes: with this
            // checkout's bun on both sides, an upgrade's bytes passed unrecorded (found by the review).
            var zip = EmbeddedBun.Archive(root);
            zip.Should().NotBeNull("the SDK ships a bun for this machine, which bundles the base as it bundles the runtime");
            var archive = Path.Combine(work, "sources.zip");
            var (archived, _, archiveError) = ChildProcess.Git(
                ["-C", root, "archive", "--format=zip", "-o", archive, commit, Runtime, Resources, Server,
                    Path.GetRelativePath(root, zip!).Replace('\\', '/')], TimeSpan.FromMinutes(2));
            archived.Should().Be(0, $"git archives {commit}'s runtime and its bun: {archiveError}");
            ZipFile.ExtractToDirectory(archive, work);

            var bun = EmbeddedBun.Program(work);
            bun.Should().NotBeNull($"{commit} carries this machine's bun");
            var server = Path.Combine(work, Path.GetDirectoryName(Server)!);
            if (File.Exists(Path.Combine(work, Runtime, "src", "shared", "components", "modules.generated.json")))
                return SetClosureAt(root, work, bun!, commit);
            var (code, output, error) = ChildProcess.Run(bun!, BundleArguments(Path.Combine(work, Server)),
                TimeSpan.FromMinutes(5), workingDirectory: server);
            code.Should().Be(0, $"bun bundles {commit}'s runtime: {output}{error}");
            return [File.ReadAllBytes(Path.Combine(server, "wwwroot", "runtime.js"))];
        }
        finally
        {
            Directory.Delete(work, recursive: true);
        }
    }

    /// <summary>The core's closure of the set the commit's own eqc builds from the sources extracted into <paramref name="work"/>.</summary>
    private static IReadOnlyList<byte[]> SetClosureAt(string root, string work, string bun, string commit)
    {
        var eqc = EqcAt(root, work, commit);
        var output = Path.Combine(work, "set");
        var source = Path.Combine(work, Runtime, "src");
        var (code, said, error) = ChildProcess.Run("dotnet",
            [eqc!, "runtime-set", "--bun", bun, "--runtime-source", source, "--boot", Path.Combine(work, Resources, "boot.ts"),
                "--boot-dev", Path.Combine(work, Resources, "boot.dev.ts"), "--modules", Path.Combine(source, "shared", "components", "modules.generated.json"),
                "--output", output, "--scratch", Path.Combine(work, Runtime, "obj", "runtime-set"), "--names-from", Path.Combine(work, "src")],
            TimeSpan.FromMinutes(5));
        code.Should().Be(0, $"eqc builds {commit}'s runtime set: {said}{error}");
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(output, "runtime.modules.json")));
        return manifest.RootElement.GetProperty("closure").EnumerateArray()
            .Select(file => File.ReadAllBytes(Path.Combine(output, file.GetString()!))).ToList();
    }

    /// <summary>The project eqc is built from.</summary>
    private const string EqcProject = "src/eQuantic.Build/eQuantic.Build.csproj";

    /// <summary>
    /// The eqc of <paramref name="commit"/>: this checkout's, when the files it is built from are the commit's, and otherwise the
    /// commit's own, built from the commit's files under <paramref name="work"/>. With this checkout's eqc on both sides, a change
    /// to how eqc builds the set measured the commit's sources as a set the commit never served: the third change of #2196 builds
    /// no barrel, and main's sources, which still had one, measured 371,440 bytes against the 366,910 main serves, so no delta
    /// satisfied both this guard and the budget.
    /// </summary>
    private static string EqcAt(string root, string work, string commit)
    {
        var files = EqcFiles(root, commit);
        var (_, changed, _) = ChildProcess.Git(["-C", root, "status", "--porcelain", "--", .. files], TimeSpan.FromMinutes(1));
        if (changed.Trim().Length == 0
            && files.All(path => Git(root, "rev-parse", $"{commit}:{path}") == Git(root, "rev-parse", $"HEAD:{path}")))
        {
            var own = new[] { "Debug", "Release" }
                .Select(configuration => Path.Combine(root, Path.GetDirectoryName(EqcProject)!, "bin", configuration, "net10.0", "eqc.dll"))
                .Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
            own.Should().NotBeNull("the Server's build built eqc, which builds the runtime's set");
            return own!;
        }

        var tree = Path.Combine(work, "eqc");
        var archive = Path.Combine(work, "eqc.zip");
        var (archived, _, archiveError) = ChildProcess.Git(["-C", root, "archive", "--format=zip", "-o", archive, commit, .. files],
            TimeSpan.FromMinutes(2));
        archived.Should().Be(0, $"git archives the files {commit}'s eqc is built from: {archiveError}");
        ZipFile.ExtractToDirectory(archive, tree);
        var project = Path.Combine(tree, EqcProject);
        var (built, output, error) = ChildProcess.Dotnet(["build", project, "-c", "Release", "-nologo", "-v:q"], TimeSpan.FromMinutes(5));
        built.Should().Be(0, $"{commit}'s eqc builds: {output}{error}");
        return Path.Combine(Path.GetDirectoryName(project)!, "bin", "Release", "net10.0", "eqc.dll");
    }

    /// <summary>
    /// The paths <paramref name="commit"/>'s eqc is built from, read from the commit: the files at the repository's root (the
    /// build's props and targets, the SDK's version, the package sources), the folder of every project eqc's project reaches by
    /// reference, and every folder outside its own that one of them takes a file from.
    /// </summary>
    private static IReadOnlyList<string> EqcFiles(string root, string commit)
    {
        var (listed, top, listError) = ChildProcess.Git(["-C", root, "ls-tree", commit], TimeSpan.FromMinutes(1));
        listed.Should().Be(0, $"git lists {commit}'s root: {listError}");
        var paths = top.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.Split('\t'))
            .Where(entry => entry[0].Contains(" blob ", StringComparison.Ordinal)).Select(entry => entry[1])
            .ToHashSet(StringComparer.Ordinal);
        var pending = new Stack<string>([EqcProject]);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        while (pending.Count > 0)
        {
            var project = pending.Pop();
            if (!seen.Add(project)) continue;
            var folder = Path.GetDirectoryName(project)!.Replace('\\', '/');
            paths.Add(folder);
            var text = Git(root, "show", $"{commit}:{project}");
            text.Should().NotBeNull($"{commit} holds {project}");
            foreach (System.Text.RegularExpressions.Match include in OutsideInclude().Matches(text!))
            {
                var path = WithoutParentSteps(folder + "/" + include.Groups["path"].Value.Replace('\\', '/'));
                if (path.EndsWith(".csproj", StringComparison.Ordinal)) pending.Push(path);
                else paths.Add(Path.GetDirectoryName(path)!.Replace('\\', '/'));
            }
        }
        return paths.Order(StringComparer.Ordinal).ToList();
    }

    /// <summary>An item a project names by a path that leaves its own folder.</summary>
    [GeneratedRegex(@"Include=""(?<path>\.\.[/\\][^""]+)""", RegexOptions.CultureInvariant)]
    private static partial Regex OutsideInclude();

    /// <summary>
    /// A new temporary folder, named by the path the file system resolves it to, with no link on the way (#2438). On macOS
    /// the temporary folder is <c>/var/folders</c>, a link to <c>/private/var/folders</c>: a build started on a project
    /// through the link has its references resolved to <c>/private</c>, NuGet's restore no longer joins them to the
    /// project, and the restore of eqc's project held none, so the packages its reference to the Compiler brings
    /// (Roslyn) never reached it and the base commit's eqc did not compile.
    /// </summary>
    internal static string TemporaryFolder(string prefix) =>
        Resolved(Directory.CreateTempSubdirectory(prefix).FullName, links: 0);

    /// <summary>
    /// <paramref name="path"/> with every link on it resolved, from its root down, a link's own target resolved the same
    /// way, since it may run through a link itself. Past 40 links, the limit the operating systems put on a chain, what
    /// is left is taken as it is written. The rule <c>GoogleFontFetch.Canonical</c> resolves a font's lock by, without
    /// the case folding a lock's name needs and a path to build does not.
    /// </summary>
    internal static string Resolved(string path, int links = 0)
    {
        var full = Path.GetFullPath(path);
        var root = Path.GetPathRoot(full)!;
        var resolved = root;
        foreach (var part in full[root.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            var next = Path.Combine(resolved, part);
            FileSystemInfo entry = Directory.Exists(next) ? new DirectoryInfo(next) : new FileInfo(next);
            resolved = entry.LinkTarget is { } target && links < 40
                ? Resolved(Path.GetFullPath(target, resolved), links + 1)
                : next;
        }
        return resolved;
    }

    /// <summary>A repository path with its <c>..</c> steps taken.</summary>
    private static string WithoutParentSteps(string path)
    {
        var parts = new List<string>();
        foreach (var part in path.Split('/'))
        {
            if (part == "..") parts.RemoveAt(parts.Count - 1);
            else if (part is not ("" or ".")) parts.Add(part);
        }
        return string.Join('/', parts);
    }

    /// <summary>
    /// The bytes the change records for itself: what it moved the budget, the base and every delta, by since
    /// <paramref name="basis"/>. A delta another change recorded and this one kept moves nothing; one this change
    /// removes, reverting what added it, is taken off; and a release's fold, which moves the deltas into the base,
    /// moves nothing. Read per surviving file, a revert that deleted another change's delta recorded nothing, and a
    /// negative delta recorded for it took the bytes off twice (found by the review).
    /// </summary>
    public static long RecordedSince(string root, string basis) => RuntimeBudget.Load(root).Bytes - BudgetAt(root, basis);

    /// <summary>The budget as <paramref name="commit"/> recorded it: its base and every delta it held.</summary>
    private static long BudgetAt(string root, string commit)
    {
        long budget = 0;
        if (Git(root, "show", $"{commit}:{RuntimeBudget.BaseFile}") is { } held)
        {
            using var record = JsonDocument.Parse(held);
            budget = record.RootElement.GetProperty("gzipBytes").GetInt64();
        }
        var deltas = Git(root, "ls-tree", "--name-only", $"{commit}:{RuntimeBudget.DeltaFolder}") ?? "";
        foreach (var name in deltas.Split('\n', StringSplitOptions.RemoveEmptyEntries).Where(name => name.EndsWith(".json", StringComparison.Ordinal)))
            if (Git(root, "show", $"{commit}:{RuntimeBudget.DeltaFolder}/{name}") is { } delta)
                budget += Bytes(delta);
        return budget;
    }

    /// <summary>
    /// What is wrong with a change that moved the runtime by <paramref name="grown"/> and records
    /// <paramref name="recorded"/> for itself, or null: growth, however small, records a delta of its own, and so
    /// does a shrink, whose bytes the budget would otherwise keep as headroom until a later shrink met its floor
    /// with a record that cannot reach it; and the one it records stays within <paramref name="noise"/> of what it
    /// moved, the 1% the budget keeps for measurement noise, as a change measured on an older <c>main</c> meets the
    /// newer one's neighbours.
    /// </summary>
    public static string? Owed(long grown, long recorded, long noise)
    {
        if (grown != 0 && recorded == 0)
            return $"this change {(grown > 0 ? "grows" : "shrinks")} the served runtime by {RuntimeBudget.Text(Math.Abs(grown))} "
                + "bytes gzipped and records no delta of its own: record it with EQ_UPDATE_RUNTIME_BUDGET=1 and "
                + "EQ_RUNTIME_BOUGHT saying what the bytes bought or saved, however small (#1922)";
        if (recorded != 0 && Math.Abs(recorded - grown) > noise)
            return $"this change records {RuntimeBudget.Text(recorded)} bytes for itself and grows the served runtime by "
                + $"{RuntimeBudget.Text(grown)}, more than the {RuntimeBudget.Text(noise)} the budget keeps for noise apart: "
                + "measure it again with EQ_UPDATE_RUNTIME_BUDGET=1";
        return null;
    }

    /// <summary>The arguments BundleRuntime hands bun, read from the Server's project, in its order.</summary>
    private static IReadOnlyList<string> BundleArguments(string project)
    {
        var arguments = new List<string>();
        foreach (var item in XDocument.Load(project).Descendants("_EqBundleArgument"))
        {
            if (item.Attribute("Option")?.Value is { } option) arguments.Add(option);
            arguments.Add(item.Attribute("Value")!.Value);
        }
        arguments.Should().NotBeEmpty("the Server's project declares the arguments BundleRuntime hands bun");
        return arguments;
    }

    private static long Bytes(string json)
    {
        using var delta = JsonDocument.Parse(json);
        return delta.RootElement.GetProperty("deltaBytes").GetInt64();
    }

    private static string? Commit(string root, string revision) => Git(root, "rev-parse", "--verify", "--quiet", revision + "^{commit}");

    private static string? Git(string root, params string[] arguments)
    {
        var (code, output, _) = ChildProcess.Git(["-C", root, .. arguments], TimeSpan.FromMinutes(1));
        return code == 0 && output.Trim() is { Length: > 0 } answer ? answer : null;
    }
}
