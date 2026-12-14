// CLI entry point for eQuantic.UI Compiler: it reads its arguments and runs the build the compiler
// library holds (AppBuild), so a test runs the same build the SDK does.
using eQuantic.UI.Compiler.Services;

// The Server's bundle of the runtime holds modules eqc transpiled from the SDK's own C#, each with its
// map: this composes the bundle's map with theirs, so the overlay names an SDK frame by its C# (#1108).
// Named from the source tree and carrying no text, since the map ships in the Server.
// With --maps, the modules under <modules> carry their maps in <maps>: the twins' maps are the build's (#2164).
if (args is ["compose-map", var bundleMap, "--names-from", var namesFrom, ..] composeArgs
    && (composeArgs.Length == 4 || composeArgs is [_, _, _, _, "--maps", _, _]))
{
    try
    {
        SourceMapComposer.ComposeFile(bundleMap, namesFrom,
            composeArgs.Length == 7 ? (composeArgs[5], composeArgs[6]) : null);
        return 0;
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or FormatException
        or System.Text.Json.JsonException)
    {
        Console.Error.WriteLine($"eqc: {bundleMap} could not be composed: {ex.Message}");
        return 1;
    }
}

// The maps of the runtime's twins (#2164): the modules are committed, and their maps are written here, by the build
// that composes the served runtime's map with them, from the same sources and through the same compiler the pinned
// modules were made with (RuntimeTwins). Each map goes into <out> under its module's name, its paths read as if it
// lay beside its module; a map of the folder that no module carries any more is removed.
if (args is ["twin-maps", "--src", var srcRoot, "--refs", var refsFile, "--out", var mapsOut])
{
    try
    {
        var references = File.ReadAllLines(refsFile)
            .Where(line => line.Length > 0)
            .Select(path => (Microsoft.CodeAnalysis.MetadataReference)Microsoft.CodeAnalysis.MetadataReference.CreateFromFile(path))
            .ToList();
        var compilation = RuntimeTwins.Compilation([.. RuntimeTwins.Trees(srcRoot), RuntimeTwins.ImplicitUsingsTree()], references);
        var compiler = RuntimeTwins.Compiler(compilation, srcRoot);
        var maps = new Dictionary<string, string>(StringComparer.Ordinal);
        var failed = false;
        foreach (var source in RuntimeTwins.Sources(srcRoot))
            foreach (var result in compiler.CompileFile(source))
            {
                if (!result.Success)
                {
                    failed = true;
                    foreach (var error in result.Errors) Console.Error.WriteLine($"eqc: {source}: {error.Message}");
                    continue;
                }
                if (result.SourceMap is not null) maps[result.ComponentName] = result.SourceMap;
            }
        if (failed) return 1;
        Directory.CreateDirectory(mapsOut);
        foreach (var stale in Directory.GetFiles(mapsOut, "*.ts.map")
            .Where(path => !maps.ContainsKey(Path.GetFileName(path)[..^".ts.map".Length])))
            File.Delete(stale);
        foreach (var (name, map) in maps)
        {
            var path = Path.Combine(mapsOut, $"{name}.ts.map");
            if (!File.Exists(path) || File.ReadAllText(path) != map) File.WriteAllText(path, map);
        }
        return 0;
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException
        or BadImageFormatException or InvalidOperationException)
    {
        Console.Error.WriteLine($"eqc: the twins' maps could not be written into {mapsOut}: {ex.Message}");
        return 1;
    }
}

// The Server's build writes the runtime's set, which the page loads one module at a time (#2196): the core, the dev
// runtime and the modules the core does not carry, in one bun build, with the manifest eqc imports by.
if (args is ["runtime-set", .. var setArguments])
{
    try
    {
        new RuntimeSetBuild(RuntimeSetOptions.FromArguments(setArguments)).Run();
        return 0;
    }
    catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException
        or InvalidOperationException or System.Text.Json.JsonException or FormatException)
    {
        Console.Error.WriteLine($"eqc: the runtime's set could not be built: {ex.Message}");
        return 1;
    }
}

// The SDK hands its arguments in a file, `@<file>`, one a line, so no shell reads a path or a name
// on its way here (#836). A run by hand may still write them out.
IReadOnlyList<string> arguments;
AppBuildOptions options;
try
{
    arguments = AppBuildOptions.ReadArguments(args);
    options = AppBuildOptions.FromArguments(arguments);
}
catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"eqc: {ex.Message}");
    Console.Error.WriteLine("Usage: eqc <source-dir>[;<source-dir>...] <output-dir> [--refs <file>] [--projects <file> --project-assets <file>] [--assembly-name <name>] [--ref-sources <file>] [--generated <dir>] [--bun <path>] [--source-maps full|external|none] [--serve]");
    Console.Error.WriteLine("       eqc @<file>, the same arguments one a line");
    Console.Error.WriteLine("       eqc compose-map <map> --names-from <dir> [--maps <modules-dir> <maps-dir>]");
    Console.Error.WriteLine("       eqc twin-maps --src <dir> --refs <file> --out <dir>");
    Console.Error.WriteLine("       eqc runtime-set --bun <path> --runtime-source <dir> --boot <file> --boot-dev <file> --modules <file> --output <dir> --scratch <dir> --names-from <dir> [--twin-maps <dir>]");
    return 1;
}

if (options.Serve) return Serve(options);

var processStarted = new DateTimeOffset(System.Diagnostics.Process.GetCurrentProcess().StartTime.ToUniversalTime());
var build = new AppBuild(options);

// The project's compilation and the scan of its declarations. A build it cannot stand on has said
// why (an empty reference list is EQ0002) and stops here.
if (!build.Load()) return 1;
var loadedAt = DateTimeOffset.UtcNow;

Console.WriteLine($"🔨 eQuantic.UI: Compiling components from {options.SourceDirectories.Count} directories");
Console.WriteLine($"   Intermediate: {build.IntermediateDirectory}");
Console.WriteLine($"   Output:       {options.OutputDirectory}");

var hadErrors = build.CompileAndBundle();
WriteTimings(processStarted, loadedAt, build, kept: false);

// Non-zero exit fails the MSBuild step when transpilation hit unsupported constructs.
return hadErrors ? 1 : 0;

// SERVED (#1276): the server of an app in development starts eqc once, with the response file the
// build wrote, and writes `compile` on its standard input for each save, where it used to start a new
// MSBuild and a new eqc for every one. Each compile starts from the compilation the one before it
// loaded, with the files the save changed replaced in it, and loads it cold when anything else a load
// reads changed (#1278). It answers in ONE line of standard output, `@eqc ` and a JSON object
// that says whether it compiled and holds its error lines, whatever it wrote before that line. The
// end of the input is the server gone, and the process goes with it: nothing outlives its owner.
static int Serve(AppBuildOptions options)
{
    Console.WriteLine($"👀 eQuantic.UI: serving compiles of {options.SourceDirectories.Count} directories, one for each `compile` read");
    // Loaded before the first request, so the first save pays for loading neither the compiler nor the
    // project: each compile starts from the compilation the one before it loaded, and replaces only the
    // files a save changed (#1278).
    AppBuild? last = new AppBuild(options, TextWriter.Null, TextWriter.Null);
    // One bun for every save, started by the first bundle and stopped with the server (#1280): each
    // save paid for starting bun again, which cost more than bun's own work.
    using var bundler = options.BunPath is { Length: > 0 } bun ? new ModuleBundler(bun, options.SourceDirectories[0]) : null;
    if (!last.Load()) last = null;
    string? request;
    while ((request = Console.In.ReadLine()) is not null)
    {
        if (request.Trim() != "compile") continue;
        var started = DateTimeOffset.UtcNow;
        var errors = new StringWriter();
        var build = new AppBuild(options, Console.Out, errors, bundler);
        // Kept: the compilation the save before loaded, with the files this save changed replaced in it.
        var kept = last is not null && build.LoadFrom(last);
        var compiled = kept || build.Load();
        var loaded = DateTimeOffset.UtcNow;
        if (compiled) last = build;
        if (compiled) compiled = !build.CompileAndBundle();
        WriteTimings(started, loaded, build, kept);
        var said = errors.ToString();
        Console.Error.Write(said);
        var answer = System.Text.Json.JsonSerializer.Serialize(new
        {
            compiled,
            errors = said.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
        });
        Console.Out.WriteLine("@eqc " + answer);
        Console.Out.Flush();
    }
    return 0;
}

// The edit-to-view measurement (#900) names a file in EQC_TIMINGS, and each compile then appends one
// line to it: when the compile started (the process's start for a single build, the request for a
// served one), when the compilation was loaded and when the build ended, in Unix milliseconds, and
// how long bun took inside it. That is what tells eqc's time and bun's apart from what runs around
// them and from the browser's after them. Nothing is written otherwise.
//
// And the WORK the compile did, which no machine's load moves (#1909): whether it kept the compilation
// the compile before it loaded, the files it walked and how many of them it compiled, the TypeScript
// modules it wrote, and the files and bytes bun wrote. A save of one screen keeps the compilation,
// compiles that screen's file and writes that screen's module and bundle; a save that does more is a
// regression whatever the clock says, so the measurement holds a save to these counts.
static void WriteTimings(DateTimeOffset started, DateTimeOffset loaded, AppBuild build, bool kept)
{
    if (Environment.GetEnvironmentVariable("EQC_TIMINGS") is not { Length: > 0 } timings) return;
    var line = System.Text.Json.JsonSerializer.Serialize(new
    {
        started = started.ToUnixTimeMilliseconds(),
        loaded = loaded.ToUnixTimeMilliseconds(),
        ended = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
        bunMs = (long)build.BundleElapsed.TotalMilliseconds,
        kept,
        walked = build.FilesWalked,
        compiled = build.CompiledFiles.Count,
        modules = build.ModulesWritten,
        bundled = build.BundleWritten,
        bundledBytes = build.BundleWrittenBytes,
    });
    try
    {
        File.AppendAllText(timings, line + "\n");
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
    {
        // A measurement nobody can read back is not a reason to fail a build that compiled.
        Console.Error.WriteLine($"eqc: EQC_TIMINGS could not be written: {ex.Message}");
    }
}
