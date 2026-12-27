using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using eQuantic.UI.Codegen;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// Builds the runtime's set (#2196): the core, the dev runtime and the modules the core does not carry, in ONE bun
/// build with splitting, so what two of them share is a chunk of its own and a module is one copy with one state. It
/// writes the files, composes each map down to the C# the SDK's twins come from, and writes <c>runtime.modules.json</c>
/// from what the bundler exported, never from a list of names: the manifest eqc imports by, the set's hash the server
/// serves it under and the core's closure.
/// <para>
/// The entries are <c>runtime</c> and <c>runtime.dev</c> (the boot, and the boot with the dev loop installed), one for
/// each entry the library's modules file names (an engine's assembly, a component type), one for each module that
/// owns a deferred lowering, and one for each hand-written module the runtime keeps out of the core
/// (<c>standalone-modules.ts</c>, the regex translator among them). The library has no barrel: what the core carries of it is what a hand-written module of the
/// core imports from its file, and the bundler places the rest by what the entries share. The modules file is written by
/// the test that writes the twins, so it says what the library holds and cannot drift from it.
/// </para>
/// </summary>
public sealed class RuntimeSetBuild
{
    /// <summary>The set's own name for the manifest, in the folder it is written to.</summary>
    internal const string ManifestFile = "runtime.modules.json";

    /// <summary>The bundler's metafile of the set, kept beside it for the tests that hold the core to what it reaches.</summary>
    internal const string MetafileName = "runtime.meta.json";

    private const string Core = "runtime";
    private const string Dev = "runtime.dev";

    private readonly RuntimeSetOptions _options;
    private readonly TextWriter _log;

    /// <summary>A build of the set from <paramref name="options"/>.</summary>
    public RuntimeSetBuild(RuntimeSetOptions options, TextWriter? log = null)
    {
        _options = options;
        _log = log ?? Console.Out;
    }

    /// <summary>Writes the set and its manifest.</summary>
    /// <exception cref="InvalidOperationException">The bundler refused the build, or wrote no entry the manifest needs.</exception>
    public RuntimeModules Run()
    {
        var plan = Plan.Read(_options.ModulesFile);
        var served = Path.GetFullPath(_options.OutputDirectory);
        var scratch = Path.GetFullPath(_options.Scratch);
        var compressed = _options.Compressed is { } folderOfCopies ? Path.GetFullPath(folderOfCopies) : null;
        // Each folder is held by this build alone while it writes it (#2473), and they are taken in one order, the
        // lock files', so two builds never each hold one and wait for the other.
        var held = new List<RuntimeSetLock>();
        try
        {
            // By the lock file, never the path: one folder named two ways, through a link, is one lock, taken once.
            foreach (var folder in new[] { served, scratch, compressed }.OfType<string>().DistinctBy(RuntimeSetLock.FileFor, StringComparer.Ordinal)
                         .OrderBy(RuntimeSetLock.FileFor, StringComparer.Ordinal))
                held.Add(RuntimeSetLock.Take(folder, _log, Patience));
            return Write(plan, served, scratch, compressed);
        }
        finally
        {
            foreach (var folder in held) folder.Dispose();
        }
    }

    /// <summary>
    /// How long a build waits for another one writing the same set before it gives up (#2473). Measured on a Mac, a run of
    /// the set takes 2 to 6 seconds, and the slowest step seen beside it, eqc compiling cold in a merge queue's run at a load
    /// average of 286, took 85 seconds. Ten minutes is seven times that, so a slow but healthy holder never fails the other
    /// build, while a holder that hangs fails it with a message naming the folder and its holder, never a frozen build.
    /// </summary>
    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(10);

    /// <summary>Writes the set and its manifest, and its modules' compressed copies where they are asked for, every folder
    /// held.</summary>
    private RuntimeModules Write(Plan plan, string served, string scratch, string? compressed)
    {
        if (Directory.Exists(scratch)) Directory.Delete(scratch, recursive: true);
        Directory.CreateDirectory(scratch);
        // The set is built whole in the scratch folder, and written into the served one file by file (Mirror): a build
        // that changed nothing changes no file there (#2416).
        var output = Path.Combine(scratch, StagingFolder);
        Directory.CreateDirectory(output);

        var entries = WriteEntries(plan, scratch);
        var metafile = Path.Combine(scratch, MetafileName);
        Bundle(entries, output, metafile);
        File.WriteAllText(Path.Combine(output, MetafileName), Canonical(File.ReadAllText(metafile)));

        // Each map leads to the TypeScript the bundler read, and a twin's to the C# it was written from (#1108), through the
        // twin's map the runtime's project wrote (#2164).
        foreach (var map in Directory.GetFiles(output, "*.js.map", SearchOption.AllDirectories))
        {
            NamedFromItsOwnFolder(map, output);
            SourceMapComposer.ComposeFile(map, _options.NamesFrom, _options.TwinMaps is { } twinMaps
                ? (Path.Combine(_options.RuntimeSource, "shared", "components"), twinMaps)
                : null);
        }

        var graph = Graph.Read(metafile);
        var core = graph.ExportsOf(Core).ToHashSet(StringComparer.Ordinal);
        var named = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in entries.Where(entry => entry is not (Core or Dev)))
            foreach (var name in graph.ExportsOf(entry)) named[name] = entry;
        // An interface's twin is a type and has no module to export it: a page that names it imports the name, and the
        // bundler drops an import no value uses, so the entry it names is never fetched.
        foreach (var name in plan.TypeOnly.Where(name => !core.Contains(name))) named.TryAdd(name, plan.EntryOf[name]);

        var set = Hash(output);
        var closure = graph.Closure(Core);
        var devClosure = graph.Closure(Dev);
        File.WriteAllText(Path.Combine(output, ManifestFile), JsonWriter.Document(json =>
        {
            json.String("set", set);
            json.Strings("core", core.Order(StringComparer.Ordinal));
            json.Object("entries", entriesJson =>
            {
                foreach (var (name, entry) in named.OrderBy(pair => pair.Key, StringComparer.Ordinal))
                    entriesJson.String(name, entry);
            });
            json.Strings("closure", closure);
            json.Strings("devClosure", devClosure);
            // The set's own graph, so an app's build follows a page's import of an entry to every chunk it reaches (#2196).
            json.Object("imports", importsJson =>
            {
                foreach (var file in graph.Files.Order(StringComparer.Ordinal))
                    importsJson.Strings(file, graph.ImportsOf(file));
            });
            // What a browser answers of the SDK's capabilities, so eqc writes the class a page asks for (#2340), and the file
            // of the set that holds each, so it knows which modules of the library ask for one themselves (#2967).
            json.Object("capabilities", capabilitiesJson =>
            {
                foreach (var (capability, realization) in plan.Capabilities.OrderBy(pair => pair.Key, StringComparer.Ordinal))
                    capabilitiesJson.Object(capability, answerJson =>
                    {
                        answerJson.String("class", realization);
                        answerJson.String("file", graph.FileHolding(plan.Standalone.Single(module => module.Entry == realization).Module));
                    });
            });
        }));
        var modules = Directory.GetFiles(output, "*.js", SearchOption.AllDirectories).Length;
        var (written, removed) = Mirror(output, served);
        _log.WriteLine($"eqc: the runtime's set {set}: {entries.Count} entries, {modules} modules, the core's closure {closure.Count} files, {written} files written, {removed} removed");
        if (compressed is not null)
            _log.WriteLine($"eqc: the set's modules compressed once: {CompressedRuntimeSet.Write(served, compressed)} copies written");
        return RuntimeModules.Read(Path.Combine(served, ManifestFile));
    }

    /// <summary>The folder of the scratch one the set is built whole in, before it is written into the served folder.</summary>
    private const string StagingFolder = "set";

    /// <summary>
    /// The set built in <paramref name="built"/> written into <paramref name="served"/>, the folder the Server embeds and
    /// serves, file by file: a file of the same bytes is left as it was, a new or a changed one is written, and only then is
    /// a file the set no longer holds removed, with a folder left empty, so the served manifest never names a chunk that is
    /// already gone. Returns how many files it wrote and how many it removed (#2416).
    /// <para>
    /// The served folder was emptied and written again on every build of the Server, which hot reload's start runs, since its
    /// compiler asks MSBuild for eqc's arguments. Every file was deleted and created again, and dotnet watch, which watches
    /// the Server's project in the source tree, read a build that changed nothing as files deleted and added, and reloaded the
    /// projects: hot reload degraded after it, and before #2403 dotnet watch crashed there.
    /// </para>
    /// <para>
    /// A scratch folder inside the served one is removed with the rest of what the set does not hold, after its files have
    /// been written, as it was when the served folder was emptied first.
    /// </para>
    /// </summary>
    private static (int Written, int Removed) Mirror(string built, string served)
    {
        Directory.CreateDirectory(served);
        var files = Directory.GetFiles(built, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(built, file))
            .ToHashSet(StringComparer.Ordinal);
        var written = 0;
        foreach (var file in files.Order(StringComparer.Ordinal))
        {
            var from = Path.Combine(built, file);
            var to = Path.Combine(served, file);
            if (File.Exists(to) && File.ReadAllBytes(to).AsSpan().SequenceEqual(File.ReadAllBytes(from))) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Copy(from, to, overwrite: true);
            written++;
        }
        var removed = 0;
        foreach (var stale in Directory.GetFiles(served, "*", SearchOption.AllDirectories)
                     .Where(file => !files.Contains(Path.GetRelativePath(served, file))))
        {
            File.Delete(stale);
            removed++;
        }
        foreach (var folder in Directory.GetDirectories(served, "*", SearchOption.AllDirectories).OrderByDescending(folder => folder.Length))
            if (!Directory.EnumerateFileSystemEntries(folder).Any()) Directory.Delete(folder);
        return (written, removed);
    }

    /// <summary>
    /// The bundler's metafile with every object's members in order of their names: bun writes its inputs in the order it
    /// read them, which moves from one build to the next, so the same set wrote another metafile each time (#2416).
    /// </summary>
    private static string Canonical(string json)
    {
        static System.Text.Json.Nodes.JsonNode? Sorted(System.Text.Json.Nodes.JsonNode? node) => node switch
        {
            System.Text.Json.Nodes.JsonObject members => new System.Text.Json.Nodes.JsonObject(members
                .OrderBy(member => member.Key, StringComparer.Ordinal)
                .Select(member => KeyValuePair.Create(member.Key, Sorted(member.Value)))),
            System.Text.Json.Nodes.JsonArray items => new System.Text.Json.Nodes.JsonArray(items.Select(Sorted).ToArray()),
            _ => node?.DeepClone(),
        };
        return Sorted(System.Text.Json.Nodes.JsonNode.Parse(json))!.ToJsonString();
    }

    /// <summary>Writes each entry's module into the scratch folder, and returns their names.</summary>
    private List<string> WriteEntries(Plan plan, string scratch)
    {
        var names = new List<string>();
        void Write(string name, RuntimeEntryWriter writer)
        {
            File.WriteAllText(Path.Combine(scratch, name + ".ts"), writer.ToString());
            names.Add(name);
        }

        Write(Core, new RuntimeEntryWriter(scratch).ReExportAll(Path.GetFullPath(_options.Boot)));
        Write(Dev, new RuntimeEntryWriter(scratch).ReExportAll(Path.GetFullPath(_options.BootDev)));

        var source = Path.GetFullPath(_options.RuntimeSource);
        var twins = Path.Combine(source, "shared", "components");
        // An entry holds its twins, and the module that owns a lowering where the entry is that module's: the function
        // that builds a node rides with the node's class, so a page that calls it loads the lowering with it.
        var writers = new SortedDictionary<string, RuntimeEntryWriter>(StringComparer.Ordinal);
        RuntimeEntryWriter WriterOf(string entry) => writers.TryGetValue(entry, out var writer) ? writer : writers[entry] = new RuntimeEntryWriter(scratch);
        foreach (var name in plan.EntryOf.Keys.Where(name => !plan.TypeOnly.Contains(name) && !plan.Owners.Any(owner => owner.Exports.Contains(name))).Order(StringComparer.Ordinal))
            WriterOf(plan.EntryOf[name]).ReExport(name, Path.Combine(twins, name));
        foreach (var owner in plan.Owners) WriterOf(owner.Entry).ReExportAll(Path.Combine(source, owner.Module));
        // A hand-written module of its own (standalone-modules.ts, #1131): its entry is the module, whole. It reaches the
        // aggregator besides, as every twin does: the bundler puts together what the same entries reach, so an entry that
        // reached two or three modules of the core alone took them out of the core's chunk into one of their own, and every
        // page of every app made one request more. A page has the core before it asks for an entry, so it fetches nothing new.
        var aggregator = Path.Combine(source, "shared", "runtime-exports");
        foreach (var module in plan.Standalone) WriterOf(module.Entry).Reach(aggregator).ReExportAll(Path.Combine(source, module.Module));
        foreach (var (entry, writer) in writers) Write(entry, writer);
        return names;
    }

    /// <summary>The one bun build, with the arguments the runtime has always been minified with.</summary>
    private void Bundle(IReadOnlyList<string> entries, string output, string metafile)
    {
        var start = new ProcessStartInfo(_options.BunPath)
        {
            WorkingDirectory = Path.GetFullPath(_options.Scratch),
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.ArgumentList.Add("build");
        // Each entry by its name in the scratch folder, where bun runs. Named by its whole path, the line grew with every entry
        // times the folder's depth, and Windows starts no program whose line passes 32,767 characters.
        foreach (var entry in entries) start.ArgumentList.Add($"./{entry}.ts");
        foreach (var argument in new[]
                 {
                     "--outdir", output, "--splitting", "--entry-naming", "[name].[ext]",
                     "--chunk-naming", "chunks/[name]-[hash].[ext]", "--sourcemap=external",
                     // Every local is renamed short, and every class and function keeps its name: a component's identity
                     // and the hydration registry read `name`, and a stack trace names the runtime's functions (#2195).
                     "--minify-syntax", "--minify-whitespace", "--minify-identifiers", "--keep-names",
                     $"--metafile={metafile}",
                 })
            start.ArgumentList.Add(argument);
        using var process = BusyProgram.StartedOnceLetGo(() => Process.Start(start)) ?? throw new InvalidOperationException("bun did not start.");
        var said = process.StandardOutput.ReadToEndAsync();
        var complained = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"bun refused to build the runtime's set:\n{complained.Result}\n{said.Result}");
    }

    /// <summary>
    /// Bun names every map's sources from the folder the entries are written to, a chunk's too, and the composition resolves a
    /// source from the folder of the map that names it: a chunk's map, a folder down, would name each source one folder too far.
    /// Each source is named here from the map's own folder.
    /// </summary>
    private static void NamedFromItsOwnFolder(string mapFile, string output)
    {
        var folder = Path.GetDirectoryName(Path.GetFullPath(mapFile))!;
        if (Path.TrimEndingDirectorySeparator(folder) == Path.TrimEndingDirectorySeparator(output)) return;
        var map = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(mapFile))!;
        var sources = new System.Text.Json.Nodes.JsonArray();
        foreach (var source in map["sources"]!.AsArray())
            sources.Add(Path.GetRelativePath(folder, Path.GetFullPath(Path.Combine(output, source!.GetValue<string>()))).Replace('\\', '/'));
        map["sources"] = sources;
        File.WriteAllText(mapFile, map.ToJsonString());
    }

    /// <summary>The hash of the set's modules: each path and each byte, in the order of the paths.</summary>
    private static string Hash(string output)
    {
        using var hash = SHA256.Create();
        foreach (var file in Directory.GetFiles(output, "*.js", SearchOption.AllDirectories)
                     .Select(file => (Path: Path.GetRelativePath(output, file).Replace('\\', '/'), File: file))
                     .OrderBy(file => file.Path, StringComparer.Ordinal))
        {
            var path = Encoding.UTF8.GetBytes(file.Path + "\n");
            hash.TransformBlock(path, 0, path.Length, null, 0);
            var bytes = File.ReadAllBytes(file.File);
            hash.TransformBlock(bytes, 0, bytes.Length, null, 0);
        }
        hash.TransformFinalBlock([], 0, 0);
        return Convert.ToHexString(hash.Hash!)[..16].ToLowerInvariant();
    }

    /// <summary>What the library's modules file says.</summary>
    private sealed class Plan
    {
        public required IReadOnlyDictionary<string, string> EntryOf { get; init; }
        public required IReadOnlySet<string> TypeOnly { get; init; }
        public required IReadOnlyList<Owner> Owners { get; init; }
        public required IReadOnlyList<Owner> Standalone { get; init; }
        public required IReadOnlyDictionary<string, string> Capabilities { get; init; }

        public static Plan Read(string path)
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            var root = document.RootElement;
            return new Plan
            {
                EntryOf = root.GetProperty("entries").EnumerateObject()
                    .ToDictionary(entry => entry.Name, entry => entry.Value.GetString()!, StringComparer.Ordinal),
                TypeOnly = root.GetProperty("typeOnly").EnumerateArray().Select(name => name.GetString()!)
                    .ToHashSet(StringComparer.Ordinal),
                Owners = Modules(root.GetProperty("owners")),
                Standalone = Modules(root.GetProperty("standalone")),
                Capabilities = root.GetProperty("capabilities").EnumerateObject()
                    .ToDictionary(capability => capability.Name, capability => capability.Value.GetString()!, StringComparer.Ordinal),
            };
        }

        private static List<Owner> Modules(JsonElement list) => list.EnumerateArray()
            .Select(owner => new Owner(owner.GetProperty("module").GetString()!, owner.GetProperty("entry").GetString()!,
                owner.GetProperty("exports").EnumerateArray().Select(name => name.GetString()!).ToList()))
            .ToList();

        public sealed record Owner(string Module, string Entry, IReadOnlyList<string> Exports);
    }

    /// <summary>The bundler's metafile: each output's exports and static imports, and the sources written into it. Every import
    /// of the set is the set's own: its build names no external, so the metafile's record of an output lists all it imports.</summary>
    private sealed class Graph
    {
        private readonly Dictionary<string, (List<string> Exports, List<string> Imports, List<string> Sources)> _outputs;

        private Graph(Dictionary<string, (List<string> Exports, List<string> Imports, List<string> Sources)> outputs) => _outputs = outputs;

        public static Graph Read(string metafile)
        {
            using var document = JsonDocument.Parse(File.ReadAllText(metafile));
            var outputs = new Dictionary<string, (List<string>, List<string>, List<string>)>(StringComparer.Ordinal);
            foreach (var output in document.RootElement.GetProperty("outputs").EnumerateObject())
            {
                var exports = output.Value.TryGetProperty("exports", out var exported)
                    ? exported.EnumerateArray().Select(name => name.GetString()!).ToList()
                    : [];
                var imports = output.Value.GetProperty("imports").EnumerateArray()
                    .Where(import => import.GetProperty("kind").GetString() == "import-statement")
                    .Select(import => Normal(import.GetProperty("path").GetString()!))
                    .ToList();
                var sources = output.Value.TryGetProperty("inputs", out var written)
                    ? written.EnumerateObject().Select(source => source.Name.Replace('\\', '/')).ToList()
                    : [];
                outputs[Normal(output.Name)] = (exports, imports, sources);
            }
            return new Graph(outputs);
        }

        private static string Normal(string path) => path.StartsWith("./", StringComparison.Ordinal) ? path[2..] : path;

        /// <summary>Every module the bundler wrote, by its path in the set's folder.</summary>
        public IEnumerable<string> Files => _outputs.Keys.Where(file => file.EndsWith(".js", StringComparison.Ordinal));

        /// <summary>The modules <paramref name="file"/> imports statically.</summary>
        public IReadOnlyList<string> ImportsOf(string file) => _outputs[file].Imports;

        /// <summary>
        /// The one file of the set <paramref name="module"/>, a path under the runtime's <c>src/</c>, is written into. An
        /// entry of its own holds it only while no other module of the set reaches it: what two entries share is a chunk, and
        /// the entry re-exports it from there.
        /// </summary>
        public string FileHolding(string module) =>
            _outputs.Where(output => output.Value.Sources.Any(source => source.EndsWith($"/{module}.ts", StringComparison.Ordinal)))
                .Select(output => output.Key).ToList() is [var file]
                ? file
                : throw new InvalidOperationException($"the bundler wrote {module}.ts into no file of the set, or into more than one.");

        public IReadOnlyList<string> ExportsOf(string entry) =>
            _outputs.TryGetValue(entry + ".js", out var output)
                ? output.Exports
                : throw new InvalidOperationException($"the bundler wrote no entry {entry}.js.");

        /// <summary>The files an entry reaches by static import, itself first: what a page of it downloads.</summary>
        public IReadOnlyList<string> Closure(string entry)
        {
            var seen = new List<string>();
            var pending = new Stack<string>([entry + ".js"]);
            while (pending.Count > 0)
            {
                var file = pending.Pop();
                if (seen.Contains(file)) continue;
                seen.Add(file);
                foreach (var import in _outputs[file].Imports.AsEnumerable().Reverse()) pending.Push(import);
            }
            return seen;
        }
    }
}
