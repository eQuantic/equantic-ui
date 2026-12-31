namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// What one build of an app is handed: where its sources are, where its modules go, and the files the
/// SDK wrote for it from what MSBuild resolved. The CLI fills it from its arguments and a test fills it
/// from a project it wrote to a temporary directory, so both run the same <see cref="AppBuild"/>.
/// </summary>
public sealed class AppBuildOptions
{
    /// <summary>The app's own folder, whose sources the build compiles.</summary>
    public required string SourceDirectory { get; init; }

    /// <summary>
    /// The folder that holds the resx files of the SDK's component library, whose strings every app ships whole:
    /// what reads them is in the runtime, which the SDK's own build made, so this build sees none of the reads. They
    /// are handed as files and nothing of the library is compiled for them (#2758). Null ships none.
    /// </summary>
    public string? LibraryStringsDirectory { get; init; }

    /// <summary>Where the bundled modules and the string catalogs are written.</summary>
    public required string OutputDirectory { get; init; }

    /// <summary>The embedded bun. Without it a build that has an entry point fails, as bundling is what
    /// produces a page's JavaScript.</summary>
    public string? BunPath { get; init; }

    /// <summary>A newline-delimited list of the assemblies MSBuild resolved for the project
    /// (<c>@(ReferencePathWithRefAssemblies)</c>), which makes the semantic model the one csc compiles
    /// against.</summary>
    public string? ReferencesFile { get; init; }

    /// <summary>Newline-delimited directories whose sources join the compilation for RESOLUTION only
    /// (an icon pack's constants, inlined where they are used). Nothing in them is transpiled.</summary>
    public string? ReferenceSourcesFile { get; init; }

    /// <summary>The source-generator output directory for the configuration being built. Null lets
    /// the build find it by sweeping <c>obj</c>, which takes every configuration's.</summary>
    public string? GeneratedDirectory { get; init; }

    /// <summary>
    /// The projects the app references with a <c>ProjectReference</c>, directly or through another,
    /// each as two lines: the path of the assembly MSBuild resolved for it, then the path of its
    /// project file, with no blank line between (#836). The SDK writes it from
    /// <c>@(ReferencePathWithRefAssemblies)</c>, so the developer sets nothing. Each project's source
    /// is compiled in place of its assembly, and a type of it that browser code reaches becomes a
    /// module of the bundle (#624).
    /// </summary>
    public string? ProjectsFile { get; init; }

    /// <summary>
    /// What the C# compiler compiled, as the SDK writes it from what MSBuild evaluated: for the app and for
    /// each project it references, its <c>Compile</c> items, its <c>DefineConstants</c> and its <c>Nullable</c>
    /// (<see cref="ProjectSources.ReadAll"/>, #828, #3321). Null walks each project's directory and parses with no
    /// symbol and with annotations on, which a host with no MSBuild behind it (a test, a design tool) still does.
    /// </summary>
    public string? SourcesFile { get; init; }

    /// <summary>
    /// The app's assets file (<c>$(ProjectAssetsFile)</c>), where NuGet's restore wrote which project
    /// references which. The projects are compiled in that order, each against the ones it reaches:
    /// the assemblies cannot give it, since a constant read from another project leaves no reference
    /// to it in the reader's assembly (#887). Handed with <see cref="ProjectsFile"/>, and required by it.
    /// </summary>
    public string? ProjectAssetsFile { get; init; }

    /// <summary>
    /// The runtime's manifest (<c>runtime.modules.json</c>, #2196), written by the build that wrote the runtime's set
    /// (the Server's <c>BundleRuntime</c>): which module of the set exports each name the runtime provides. A module the
    /// build writes imports each such name from that module, and a name of a twin the manifest lacks is a build error.
    /// Null imports every name from <c>@equantic/runtime</c>, the one module of a build with no manifest.
    /// </summary>
    public string? RuntimeModulesFile { get; init; }

    /// <summary>
    /// The app's assembly name as its project evaluates it (<c>$(AssemblyName)</c>), which a project
    /// file may set apart from its own name. The app's compilation takes it, because it is the name
    /// another assembly knows the app by: a referenced project's <c>InternalsVisibleTo</c> opens its
    /// internal types to that name and to no other. Null takes the project file's name, which is
    /// what MSBuild itself defaults the property to.
    /// </summary>
    public string? AssemblyName { get; init; }

    /// <summary>
    /// How an assembly of the reference list is read; null reads each file anew, which is right for a
    /// process that builds once. A reference holds its assembly in native memory until it is
    /// finalized, so a host that runs many builds (a test suite, a design tool) hands a reader that
    /// keeps one reference per assembly.
    /// </summary>
    public Func<string, Microsoft.CodeAnalysis.MetadataReference>? ReferenceReader { get; init; }

    /// <summary>What each module's source map carries.</summary>
    public SourceMapMode SourceMaps { get; init; } = SourceMapMode.Full;

    /// <summary>
    /// Whether the CLI stays and compiles again each time it reads <c>compile</c> on its standard input
    /// (<c>--serve</c>), which the server of an app in development starts once and asks on each save
    /// (#1276). The build itself reads nothing of it.
    /// </summary>
    public bool Serve { get; init; }

    /// <summary>The options that are followed by a value.</summary>
    private static readonly HashSet<string> ValueOptions = new(StringComparer.Ordinal)
    {
        "--refs", "--ref-sources", "--generated", "--projects", "--project-assets", "--assembly-name", "--bun",
        "--source-maps", "--sources", "--runtime-modules", "--library-strings",
    };

    /// <summary>
    /// The arguments a command line holds: the ones it was given, or, when its one argument is
    /// <c>@&lt;file&gt;</c>, the ones that file holds, one a line. The SDK hands eqc a file and never
    /// writes a value of the project into the command, because a shell reads the command first:
    /// <c>Cash$Flow</c> reached eqc as <c>Cash</c>, and a backtick ran as a command (#836). A line is
    /// an argument whatever characters it holds, and an empty line is none. The arguments after the
    /// file follow its own: the server of an app in development starts eqc with the file the build
    /// wrote and <c>--serve</c> after it (#1276).
    /// </summary>
    /// <exception cref="IOException">The file the command line names cannot be read.</exception>
    public static IReadOnlyList<string> ReadArguments(IReadOnlyList<string> commandLine) =>
        commandLine.Count > 0 && commandLine[0].StartsWith('@')
            ? File.ReadAllLines(commandLine[0][1..]).Where(line => line.Length > 0).Concat(commandLine.Skip(1)).ToList()
            : commandLine;

    /// <summary>
    /// The options the arguments hold, as eqc reads them: the app's folder and the output folder first,
    /// then each option followed by its value, and <c>--serve</c>, which takes none.
    /// </summary>
    /// <exception cref="ArgumentException">There are not the two folders first, an option has no
    /// value after it, or <c>--source-maps</c> names no mode.</exception>
    public static AppBuildOptions FromArguments(IReadOnlyList<string> arguments)
    {
        if (arguments.Count < 2 || arguments[0].StartsWith("--", StringComparison.Ordinal)
            || arguments[1].StartsWith("--", StringComparison.Ordinal))
            throw new ArgumentException("eqc is handed the app's folder and the output folder first.");

        // Read in order, an option and then its value: a value that reads like an option (a folder
        // named `--refs`, an assembly named `--serve`) is the value it stands as. Found anywhere in the
        // list, a flag as an assembly's name kept a build waiting forever (found in review of #843).
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        var serve = false;
        for (var at = 2; at < arguments.Count; at++)
        {
            if (arguments[at] == "--serve")
            {
                serve = true;
                continue;
            }
            if (!ValueOptions.Contains(arguments[at])) continue;
            if (at + 1 >= arguments.Count) throw new ArgumentException($"{arguments[at]} is handed no value.");
            values[arguments[at]] = arguments[at + 1];
            at++;
        }
        string? Value(string option) => values.GetValueOrDefault(option);

        // --source-maps full|external|none (#352): what each module's map carries. `full` links a
        // map with the C# inside it, `external` writes one without the C# and without the link,
        // `none` writes none. The SDK passes full in Debug and none everywhere else; a direct run
        // keeps full.
        var sourceMaps = Value("--source-maps")?.Trim() ?? "full";
        return new AppBuildOptions
        {
            SourceDirectory = arguments[0].Trim(),
            OutputDirectory = arguments[1].Trim(),
            // --refs <file>: the assemblies MSBuild resolved for the project
            // (@(ReferencePathWithRefAssemblies)), one a line, so the semantic model resolves every
            // reference as csc did. Without it, base types stay unresolved and member calls degrade
            // to naive camel-casing (.Add to .add).
            ReferencesFile = Value("--refs"),
            // --ref-sources <file>: folders whose C# joins the compilation to resolve, and is never
            // transpiled. An icon pack's `static readonly IconGlyph` is inlined where it is used,
            // which needs its initializer, and metadata does not carry one.
            ReferenceSourcesFile = Value("--ref-sources"),
            // --generated <dir>: the source generators' output for the configuration being built,
            // which the SDK knows and eqc cannot: a project built in both configurations has a tree
            // under each, and sweeping obj would take every generated type twice.
            GeneratedDirectory = Value("--generated")?.Trim(),
            // --projects <file>: the projects the app references with a ProjectReference, directly
            // or through another, each as two lines, the assembly MSBuild resolved for it and its
            // project file. Their source is compiled in place of their assemblies (#624).
            ProjectsFile = Value("--projects")?.Trim(),
            // --project-assets <file>: the app's assets file, where restore wrote which project
            // references which, the order the projects are compiled in (#887).
            ProjectAssetsFile = Value("--project-assets")?.Trim(),
            // --sources <file>: what csc compiled for the app and each project it references, their
            // Compile items, their DefineConstants and their Nullable (#828, #3321), so eqc reads the files,
            // the #if branches and the annotations the build did, not every file under a directory with no symbol defined.
            SourcesFile = Value("--sources")?.Trim(),
            // --assembly-name <name>: the app's assembly name as its project evaluates it, which a
            // project file may set apart from its own name, and which a referenced project's
            // InternalsVisibleTo names.
            AssemblyName = Value("--assembly-name")?.Trim(),
            // --runtime-modules <file>: the manifest of the runtime's set, which says where each name the runtime
            // provides is imported from (#2196).
            RuntimeModulesFile = Value("--runtime-modules")?.Trim(),
            // --library-strings <dir>: the resx files of the SDK's component library, whose strings ship
            // whole, since what reads them is in the runtime (#2758).
            LibraryStringsDirectory = Value("--library-strings")?.Trim(),
            BunPath = Value("--bun"),
            Serve = serve,
            SourceMaps = sourceMaps.ToLowerInvariant() switch
            {
                "full" => SourceMapMode.Full,
                "external" => SourceMapMode.External,
                "none" => SourceMapMode.None,
                _ => throw new ArgumentException($"--source-maps takes full, external or none, not '{sourceMaps}'."),
            },
        };
    }
}
