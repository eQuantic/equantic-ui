using System.Text.Json.Nodes;
using eQuantic.UI.Compiler.Services;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Emit;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// An app and the projects it references, written to a temporary directory and built AS THE SDK BUILDS
/// THEM: each referenced project is compiled to an assembly first, as MSBuild compiles it, and eqc's
/// own build (<see cref="AppBuild"/>) is then handed what the SDK hands it: the reference list with
/// each project's REFERENCE assembly in it, as <c>@(ReferencePathWithRefAssemblies)</c> holds it, the
/// list of projects with the project file each one came from, and the app's assets file, where
/// restore wrote which project references which (#887).
/// <para>
/// So a test here runs the loop the CLI runs, over real files: which projects are read, which of
/// their types become modules, what each module imports and what the build refuses. A snippet
/// compiled on its own (<c>CompileSource</c>) has one compilation and cannot ask any of it (#624).
/// </para>
/// <para>
/// The app's files sit in a folder that is not <c>Pages</c> and none is a <c>[Page]</c>, so the build
/// has no entry point and needs no bundler: what is asserted is the module eqc WROTE for each type.
/// </para>
/// </summary>
internal sealed class Solution : IDisposable
{
    /// <summary>The usings an SDK-style project gets, written where its build writes them.</summary>
    private const string ImplicitUsings =
        """
        global using System;
        global using System.Collections.Generic;
        global using System.IO;
        global using System.Linq;
        global using System.Threading.Tasks;

        """;

    /// <summary>The framework, the vocabulary and the component library, read once per process (#481).</summary>
    private static readonly Lazy<string[]> Framework = new(() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Append(typeof(eQuantic.UI.Primitives.VisualNode).Assembly.Location)
            .Append(typeof(eQuantic.UI.Components.UI).Assembly.Location)
            // The spreadsheet's engine, which a package of the formula engine's kind is written against: the SDK hands every app
            // it, as it hands the vocabulary, and a type of it is the runtime's (RuntimeAssemblies).
            .Append(typeof(eQuantic.UI.Sheet.SheetDocument).Assembly.Location)
            // An icon pack, which a library references as a package and the SDK hands with its sources (#2594).
            .Append(typeof(eQuantic.UI.Lucide.LucideIcons).Assembly.Location)
            // The container an app registers its services in, as ASP.NET Core's framework brings it.
            .Append(typeof(Microsoft.Extensions.DependencyInjection.IServiceCollection).Assembly.Location)
            .Append(typeof(Microsoft.Extensions.DependencyInjection.ServiceCollection).Assembly.Location)
            .Distinct(StringComparer.Ordinal)
            .ToArray());

    private readonly string _temporary = Directory.CreateTempSubdirectory("eq-solution-").FullName;
    private readonly string _root;

    /// <summary>A solution in a directory of its own.</summary>
    /// <param name="folder">The name of the folder the projects sit in, inside that directory: a name
    /// that holds what a path may hold, a dollar sign, a bar, a space. None puts them in it.</param>
    public Solution(string? folder = null)
    {
        _root = folder is null ? _temporary : Path.Combine(_temporary, folder);
        Directory.CreateDirectory(_root);
    }
    private readonly List<Project> _projects = [];

    private sealed record Project(string Name, string[] References, string GlobalUsings, bool IsApp, bool IsPackage = false,
        string? NamedAssembly = null, bool CarriesSources = false)
    {
        /// <summary>The assembly's name, which is the project's unless the project names it apart
        /// (<c>&lt;AssemblyName&gt;</c>).</summary>
        public string AssemblyName => NamedAssembly ?? Name;

        public Compilation? Compilation { get; set; }
        public string? Assembly { get; set; }

        /// <summary>Its <c>DefineConstants</c>, as its project file and its target framework set them.</summary>
        public string Symbols { get; set; } = "";

        /// <summary>Its <c>Nullable</c>, as its project file sets it: on, as every template's is; empty in a project that
        /// sets none.</summary>
        public string Nullable { get; set; } = "enable";

        /// <summary>Files of its directory its project file removes (<c>&lt;Compile Remove&gt;</c>).</summary>
        public HashSet<string> Removed { get; } = new(StringComparer.Ordinal);

        /// <summary>Files from outside its directory its project file links (<c>&lt;Compile Include Link&gt;</c>).</summary>
        public List<string> Linked { get; } = [];

        /// <summary>Whether the SDK builds it, and so its source generator reads it: the app, and a library whose project
        /// file names <c>eQuantic.UI.Sdk</c>.</summary>
        public bool IsBuiltWithTheSdk { get; set; }

        /// <summary>The reference assembly MSBuild writes beside it under <c>obj</c>: its metadata
        /// with no method body and no private member, which is what the SDK hands the build.</summary>
        public string? ReferenceAssembly { get; set; }
    }

    /// <summary>The directory the solution's projects are in, each in a folder of its name.</summary>
    public string Root => _root;

    /// <summary>The assembly a project was compiled to by the last <see cref="Build"/>, the app's
    /// included: what .NET loads to answer what the browser is asked.</summary>
    public string AssemblyOf(string project) => _projects.Single(candidate => candidate.Name == project).Assembly!;

    /// <summary>The directory a project's files are in: its folder, or a package's <c>tools/source</c>, where its
    /// pack puts them.</summary>
    public string DirectoryOf(string project) => DirectoryOf(_projects.SingleOrDefault(candidate => candidate.Name == project)
        ?? throw new InvalidOperationException($"the solution has no project '{project}'"));

    private string DirectoryOf(Project project) =>
        project.CarriesSources ? Path.Combine(PackageRootOf(project.Name), "tools", "source") : Path.Combine(_root, project.Name);

    /// <summary>Where the NuGet global packages folder is, which restore names in the assets file.</summary>
    private string PackageFolder => Path.Combine(_root, "packages") + Path.DirectorySeparatorChar;

    /// <summary>The package's own folder in it, as NuGet lays one out: the id in lower case, then the version.</summary>
    private string PackageRootOf(string package) => Path.Combine(PackageFolder, package.ToLowerInvariant(), "1.0.0");

    /// <summary>The marker a package that carries its sources holds at the root of its <c>tools/source</c>.</summary>
    public string MarkerOf(string package) => Path.Combine(DirectoryOf(package), "EqSourceLibrary.marker");

    /// <summary>A file of a project, by the path the build names it with: a test writes
    /// <c>Screens/Home.cs</c> on every system, and the build reports <c>Screens\Home.cs</c> on Windows.</summary>
    public string FileOf(string project, string relativePath) =>
        Path.GetFullPath(Path.Combine(DirectoryOf(project), relativePath));

    /// <summary>
    /// A class library the app references, directly or through another.
    /// </summary>
    /// <param name="name">The project's name, which is its assembly's and its directory's.</param>
    /// <param name="references">The projects it references, each declared before it.</param>
    /// <param name="globalUsings">Global usings its build generates beside the implicit ones (a
    /// <c>&lt;Using&gt;</c> item of its project file).</param>
    /// <param name="files">Its source: each file's path inside the project, and its text.</param>
    public Solution Library(string name, string[]? references = null, string globalUsings = "",
        params (string Path, string Text)[] files) =>
        Add(new Project(name, references ?? [], globalUsings, IsApp: false), files);

    /// <summary>
    /// An assembly the app references that is NOT a project of its solution: a package. It is
    /// compiled like a library and its assembly is in the reference list, and nothing says where its
    /// source is, so the build reads it as an assembly, as it reads every package.
    /// </summary>
    /// <inheritdoc cref="Library"/>
    public Solution Package(string name, params (string Path, string Text)[] files) =>
        Add(new Project(name, [], "", IsApp: false, IsPackage: true), files);

    /// <summary>
    /// A package that carries its sources, as the pack writes one: its assembly under <c>lib</c>, its C# under
    /// <c>tools/source</c>, and at the root of that the marker (<c>EqSourceLibrary.marker</c>) listing what its
    /// compiler compiled. The build compiles it from those sources, as it compiles a project the app references.
    /// </summary>
    /// <param name="name">The package's id, which is its assembly's.</param>
    /// <param name="references">The packages and projects it references, each declared before it.</param>
    /// <param name="files">Its source: each file's path inside <c>tools/source</c>, and its text.</param>
    public Solution SourcePackage(string name, string[]? references = null, params (string Path, string Text)[] files) =>
        Add(new Project(name, references ?? [], "", IsApp: false, IsPackage: true, CarriesSources: true), files);

    /// <summary>The app, which is declared last and referenced by nothing.</summary>
    /// <param name="name">The project's name, which is its directory's and its project file's.</param>
    /// <param name="references">The projects it references, each declared before it.</param>
    /// <param name="globalUsings">Global usings its build generates beside the implicit ones.</param>
    /// <param name="assemblyName">The name its project file gives its assembly, when that is not the
    /// project's own (<c>&lt;AssemblyName&gt;</c>): the project file keeps the project's name, and
    /// the assembly and what the SDK hands the build carry this one.</param>
    /// <param name="files">Its source: each file's path inside the project, and its text.</param>
    public Solution App(string name, string[]? references = null, string globalUsings = "",
        string? assemblyName = null, params (string Path, string Text)[] files) =>
        Add(new Project(name, references ?? [], globalUsings, IsApp: true, NamedAssembly: assemblyName), files);

    private Solution Add(Project project, (string Path, string Text)[] files)
    {
        _projects.Add(project);
        var directory = DirectoryOf(project);
        Directory.CreateDirectory(directory);
        if (!project.CarriesSources) File.WriteAllText(Path.Combine(directory, project.Name + ".csproj"), "<Project />\n");
        foreach (var (path, text) in files) Write(project.Name, path, text);
        // Where the build of a project writes its generated usings, which eqc reads from there.
        Write(project.Name, Path.Combine("obj", "Debug", "net10.0", project.Name + ".GlobalUsings.g.cs"),
            ImplicitUsings + project.GlobalUsings);
        return this;
    }

    /// <summary>The projects the SDK builds, whose source generator writes the hydration manifest of each into its assembly
    /// and beside its sources, where eqc reads it. Any other is a plain class library, which has none.</summary>
    public Solution WithTheSdk(params string[] projects)
    {
        foreach (var project in projects) _projects.Single(candidate => candidate.Name == project).IsBuiltWithTheSdk = true;
        return this;
    }

    /// <summary>The symbols a project defines (<c>DefineConstants</c>), which its C# is compiled with.</summary>
    public Solution Defines(string project, string symbols)
    {
        _projects.Single(candidate => candidate.Name == project).Symbols = symbols;
        return this;
    }

    /// <summary>The <c>Nullable</c> of a project, empty for a project file that sets none, which C# reads as off.</summary>
    public Solution SetsNullable(string project, string nullable)
    {
        _projects.Single(candidate => candidate.Name == project).Nullable = nullable;
        return this;
    }

    /// <summary>A file of a project's directory its project file removes from its compile.</summary>
    public Solution Removes(string project, string relativePath)
    {
        _projects.Single(candidate => candidate.Name == project).Removed.Add(Path.GetFullPath(FileOf(project, relativePath)));
        return this;
    }

    /// <summary>A file outside a project's directory, written there and linked into its compile.</summary>
    public Solution Links(string project, string pathFromRoot, string text)
    {
        var path = Path.Combine(_root, pathFromRoot);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
        _projects.Single(candidate => candidate.Name == project).Linked.Add(Path.GetFullPath(path));
        return this;
    }

    /// <summary>The C# files a project compiles, as MSBuild evaluates its Compile items: its directory's
    /// but for <c>bin</c> and what it removes, then what it links, its generated usings among them.</summary>
    private List<string> Compiled(Project project)
    {
        var directory = DirectoryOf(project.Name);
        return Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.StartsWith(Path.Combine(directory, "bin") + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            .Select(Path.GetFullPath)
            .Where(file => !project.Removed.Contains(file))
            .Order(StringComparer.Ordinal)
            .Concat(project.Linked)
            .ToList();
    }

    /// <summary>Writes, or writes over, one file of a project.</summary>
    public Solution Write(string project, string relativePath, string text)
    {
        var path = FileOf(project, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
        return this;
    }

    /// <summary>
    /// Compiles every referenced project to its assembly, checks the whole solution is C# that
    /// compiles, and runs eqc's build over the app.
    /// </summary>
    /// <param name="handProjects">False builds the app as an SDK that hands eqc no list of projects
    /// does, which is every build before #624: the referenced projects reach it as assemblies alone.</param>
    /// <param name="bun">The bundler, for a solution whose app has an entry point (a file at its
    /// root, or a page) and is to be RUN. Without one the build stops at the modules it wrote.</param>
    /// <param name="whileEqcRuns">Something held from after the projects are compiled until eqc's
    /// build ends: a file the C# compiler could read and eqc then cannot.</param>
    /// <param name="handAssemblyName">False builds the app as an SDK that hands eqc no assembly name
    /// does, which is every build before the review of #827: the build takes the project file's.</param>
    /// <param name="handGraph">False hands the projects with no assets file, which the build refuses.</param>
    /// <param name="graph">The references the assets file says each project makes, by project name,
    /// in place of the ones the solution declares: a graph that leaves an edge out is how a test shows
    /// the build follows the graph and nothing else.</param>
    /// <param name="runtimeModules">The runtime's manifest (<c>--runtime-modules</c>, #2196), which says which module of the
    /// runtime's set each name it provides is imported from; null hands none.</param>
    /// <param name="iconPacks">The source directories of the icon packs the app reaches, as the SDK lists them
    /// (<c>--ref-sources</c>, #2594); null hands none.</param>
    /// <param name="handSources">True hands the build what each project compiled, its Compile items and its
    /// symbols, as the SDK does since #828; false lets it walk each directory, as every build before.</param>
    /// <param name="libraryStrings">The folder of the component library's resx files, as the SDK hands it
    /// (<c>--library-strings</c>, #2758); null hands none.</param>
    /// <param name="sourceMaps">The maps the build writes, as a Debug build asks for them; none, as a Release build's.</param>
    public Built Build(bool handProjects = true, string? bun = null, Func<IDisposable>? whileEqcRuns = null,
        bool handAssemblyName = true, bool handGraph = true, IReadOnlyDictionary<string, string[]>? graph = null,
        bool handSources = true, string? runtimeModules = null, IReadOnlyList<string>? iconPacks = null,
        string? libraryStrings = null, SourceMapMode sourceMaps = SourceMapMode.None)
    {
        foreach (var project in _projects) Compile(project);

        var app = _projects.Single(project => project.IsApp);
        var libraries = _projects.Where(project => !project.IsApp).ToList();
        var obj = Path.Combine(DirectoryOf(app.Name), "obj", "Debug", "net10.0");
        var referencesFile = Path.Combine(obj, "equantic.refs.txt");
        // A project's reference assembly, as the SDK's list holds it, and a package's own assembly.
        File.WriteAllLines(referencesFile, Framework.Value.Concat(libraries.Select(library =>
            library.IsPackage ? library.Assembly! : library.ReferenceAssembly!)));
        var projectsFile = Path.Combine(obj, "equantic.projects.txt");
        // Two lines a project, as the SDK writes it: the assembly, then the project file (#836).
        // A package that carries its sources is listed too, its marker standing for the project file it has none of.
        foreach (var package in libraries.Where(library => library.CarriesSources && !File.Exists(MarkerOf(library.Name)))) WriteMarker(package);
        File.WriteAllLines(projectsFile, libraries.Where(library => !library.IsPackage || library.CarriesSources).SelectMany(library =>
            library.CarriesSources
                ? new[] { library.Assembly!, MarkerOf(library.Name) }
                : new[] { library.ReferenceAssembly!, ProjectFileOf(library.Name) }));
        var assetsFile = Path.Combine(DirectoryOf(app.Name), "obj", "project.assets.json");
        WriteAssets(assetsFile, app, graph);
        var sourcesFile = Path.Combine(obj, "equantic.sources.txt");
        File.WriteAllLines(sourcesFile, SourcesList());
        // The icon packs' source directories, as the SDK lists every pack the app reaches (#2594).
        var referenceSourcesFile = Path.Combine(obj, "equantic.ref-sources.txt");
        if (iconPacks is { Count: > 0 }) File.WriteAllLines(referenceSourcesFile, iconPacks);

        var output = new StringWriter();
        var errors = new StringWriter();
        var outputDirectory = Path.Combine(DirectoryOf(app.Name), "wwwroot", "_equantic");
        _options = new AppBuildOptions
        {
            SourceDirectory = DirectoryOf(app.Name),
            LibraryStringsDirectory = libraryStrings,
            OutputDirectory = outputDirectory,
            ReferencesFile = referencesFile,
            // The SDK hands a list only when it wrote a line: an app that references no project
            // is handed none, and an empty one is a list that does not hold (#835).
            ProjectsFile = handProjects && libraries.Any(library => !library.IsPackage || library.CarriesSources) ? projectsFile : null,
            ProjectAssetsFile = handProjects && handGraph ? assetsFile : null,
            AssemblyName = handAssemblyName ? app.AssemblyName : null,
            SourcesFile = handSources ? sourcesFile : null,
            ReferenceSourcesFile = iconPacks is { Count: > 0 } ? referenceSourcesFile : null,
            RuntimeModulesFile = runtimeModules,
            BunPath = bun,
            // One reference per assembly for the whole test process (#481).
            ReferenceReader = TestReferences.Of,
            SourceMaps = sourceMaps,
        };
        var build = new AppBuild(_options, output, errors);
        using var held = whileEqcRuns?.Invoke();
        // A build that cannot stand on what it was handed stops there, having said why. Timed alone: the
        // projects were compiled before it, and what eqc costs a build is what a cost is asked of.
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var failed = !build.Load() || build.CompileAndBundle();
        return new Built(this, build, failed, output.ToString(), errors.ToString(), outputDirectory, clock.Elapsed);
    }

    /// <summary>The modules and the bundle the app's build wrote, taken away: the next build is a first one, which writes
    /// every module (a build writes a module only where its text is not already on disk, #1364).</summary>
    public void RemoveWhatWasWritten()
    {
        var app = DirectoryOf(_projects.Single(project => project.IsApp).Name);
        foreach (var written in new[] { Path.Combine(app, "obj", "eQuantic", "ts"), Path.Combine(app, "wwwroot", "_equantic") })
            if (Directory.Exists(written)) Directory.Delete(written, recursive: true);
    }

    /// <summary>The options the last <see cref="Build"/> handed eqc.</summary>
    private AppBuildOptions? _options;

    /// <summary>What each project compiles now, the app's section first, as the SDK writes it (#828).</summary>
    private IEnumerable<string> SourcesList()
    {
        var app = _projects.Single(project => project.IsApp);
        return new[] { app }.Concat(_projects.Where(project => !project.IsApp && !project.IsPackage))
            .SelectMany(project => new[]
                {
                    (project.IsApp ? "app: " : "project: ") + ProjectFileOf(project.Name),
                    "symbols: " + project.Symbols,
                    "nullable: " + project.Nullable,
                }
                // What the build generated under obj is compiled and is no source of the project's own.
                .Concat(Compiled(project).Select(file =>
                    file.StartsWith(Path.Combine(DirectoryOf(project.Name), "obj") + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                        ? "compiled: " + file : file)));
    }

    /// <summary>
    /// The build after <paramref name="previous"/>, as a served eqc runs it (#1278): with the options
    /// the last build was handed, starting from the compilation it loaded, and loading cold when it
    /// cannot. The projects are not compiled again: a save writes a file, and nothing else. The list of
    /// what each project compiles is written again, as the SDK writes it before every compile, and only
    /// when it changed (<c>WriteOnlyWhenDifferent</c>): a file a save added is in it.
    /// </summary>
    public (Built Built, bool Warm) Rebuild(Built previous)
    {
        if (_options!.SourcesFile is { } sourcesFile)
        {
            var lines = SourcesList().ToArray();
            if (!File.ReadAllLines(sourcesFile).SequenceEqual(lines, StringComparer.Ordinal))
                File.WriteAllLines(sourcesFile, lines);
        }

        var output = new StringWriter();
        var errors = new StringWriter();
        var build = new AppBuild(_options!, output, errors);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var warm = build.LoadFrom(previous.AppBuild);
        var failed = !(warm || build.Load()) || build.CompileAndBundle();
        return (new Built(this, build, failed, output.ToString(), errors.ToString(), previous.OutputDirectory, clock.Elapsed), warm);
    }

    /// <summary>One project compiled as MSBuild compiles it, its assembly written under its
    /// <c>bin</c>, the app's too. A project that does not compile is a test whose C# is wrong, not a
    /// case.</summary>
    private void Compile(Project project)
    {
        var directory = DirectoryOf(project.Name);
        // Where the C# compiler writes what the SDK's source generator adds, in a folder named after its assembly.
        var generated = Path.Combine(directory, "obj", "Debug", "net10.0", "generated", "eQuantic.UI.Generators");
        if (Directory.Exists(generated)) Directory.Delete(generated, recursive: true);
        var options = ParseDefaults.Options.WithPreprocessorSymbols(
            project.Symbols.Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        var trees = Compiled(project)
            .Select(file => CSharpSyntaxTree.ParseText(File.ReadAllText(file), options, path: file))
            .ToList();
        // An app written as one is, with its Program.cs in top-level statements, is an executable.
        var kind = project.IsApp && trees.Any(tree => tree.GetRoot().ChildNodes().OfType<GlobalStatementSyntax>().Any())
            ? OutputKind.ConsoleApplication
            : OutputKind.DynamicallyLinkedLibrary;
        var references = Framework.Value.Select(path => TestReferences.Of(path))
            .Concat(Reached(project).Select(reference => reference.Compilation!.ToMetadataReference()));
        var compilation = CSharpCompilation.Create(project.AssemblyName, trees, references,
            new CSharpCompilationOptions(kind, nullableContextOptions: project.Nullable.Length == 0
                ? NullableContextOptions.Disable : Enum.Parse<NullableContextOptions>(project.Nullable, ignoreCase: true)));
        if (project.IsBuiltWithTheSdk) compilation = Generated(compilation, generated);
        compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .Select(diagnostic => diagnostic.ToString())
            .Should().BeEmpty($"{project.Name} is C# that compiles");
        project.Compilation = compilation;

        // A package's assembly is where NuGet lays one out, beside its sources and not among them.
        var assembly = project.CarriesSources
            ? Path.Combine(PackageRootOf(project.Name), "lib", "net10.0", project.AssemblyName + ".dll")
            : Path.Combine(directory, "bin", "Debug", "net10.0", project.AssemblyName + ".dll");
        Directory.CreateDirectory(Path.GetDirectoryName(assembly)!);
        var strings = Strings(project, directory);
        using (var image = File.Create(assembly))
            compilation.Emit(image, manifestResources: Resources(strings, "")).Success.Should().BeTrue($"{project.Name} emits its assembly");
        foreach (var culture in strings.Select(file => file.Culture).Where(culture => culture.Length > 0).Distinct())
        {
            var name = project.AssemblyName + ".resources";
            var satellite = Path.Combine(Path.GetDirectoryName(assembly)!, culture, name + ".dll");
            Directory.CreateDirectory(Path.GetDirectoryName(satellite)!);
            using var image = File.Create(satellite);
            CSharpCompilation.Create(name, [CSharpSyntaxTree.ParseText($"[assembly: System.Reflection.AssemblyCulture(\"{culture}\")]")],
                    references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary))
                .Emit(image, manifestResources: Resources(strings, culture)).Success.Should().BeTrue($"{project.Name} emits its strings in {culture}");
        }
        project.Assembly = assembly;

        var reference = project.CarriesSources
            ? Path.Combine(PackageRootOf(project.Name), "ref", "net10.0", project.AssemblyName + ".dll")
            : Path.Combine(directory, "obj", "Debug", "net10.0", "ref", project.AssemblyName + ".dll");
        Directory.CreateDirectory(Path.GetDirectoryName(reference)!);
        using (var image = File.Create(reference))
            compilation.Emit(image, options: new EmitOptions(metadataOnly: true, includePrivateMembers: false))
                .Success.Should().BeTrue($"{project.Name} emits its reference assembly");
        project.ReferenceAssembly = reference;
    }

    /// <summary>The compilation with what the SDK's source generator writes of it, on disk too, where eqc reads it. What the
    /// generator refuses is the test's to see: an app it refuses never reaches eqc.</summary>
    private static CSharpCompilation Generated(CSharpCompilation compilation, string directory)
    {
        var written = GeneratedProject.Generated(compilation, out var refused);
        refused.Select(diagnostic => diagnostic.ToString()).Should().BeEmpty("the generator takes the project");
        foreach (var tree in written.SyntaxTrees.Except(compilation.SyntaxTrees).ToList())
        {
            var path = Path.Combine(directory, Path.GetFileName(tree.FilePath));
            Directory.CreateDirectory(directory);
            File.WriteAllText(path, tree.ToString());
            written = written.ReplaceSyntaxTree(tree, tree.WithFilePath(path));
        }
        return (CSharpCompilation)written;
    }

    /// <summary>The project's string files, each beside the class that reads it, by the name MSBuild embeds a class's strings
    /// under (the project's, then the folders, then the file's) and the culture of each: what .NET answers from where the
    /// browser reads a catalogue.</summary>
    private static List<(string Name, string Culture, string Path)> Strings(Project project, string directory) =>
        Directory.EnumerateFiles(directory, "*.Designer.cs", SearchOption.AllDirectories)
            .SelectMany(designer => ResxFiles.VariantsFor(designer).Select(file => (
                project.Name + "." + Path.GetRelativePath(directory, designer)[..^".Designer.cs".Length].Replace(Path.DirectorySeparatorChar, '.'),
                file.Culture, file.Path)))
            .ToList();

    /// <summary>One culture's strings as an assembly's resources, the neutral ones' culture being empty.</summary>
    private static List<ResourceDescription> Resources(List<(string Name, string Culture, string Path)> strings, string culture) =>
        strings.Where(file => file.Culture == culture).Select(file => new ResourceDescription(
            file.Name + (culture.Length == 0 ? "" : "." + culture) + ".resources",
            () =>
            {
                var written = new MemoryStream();
                using (var writer = new System.Resources.ResourceWriter(written))
                    foreach (var (key, value) in ResxFiles.Read(file.Path) ?? []) writer.AddResource(key, value);
                return new MemoryStream(written.ToArray());
            },
            isPublic: true)).ToList();

    private string ProjectFileOf(string project) => Path.Combine(DirectoryOf(project), project + ".csproj");

    /// <summary>
    /// The marker a package's pack writes (<c>Directory.Build.targets</c>), unless a test wrote one: its symbols, its
    /// nullable context, then each file its compiler compiled, from the marker's own directory, those its build generated after <c>compiled: </c>. Written from
    /// what the solution compiles, as the pack writes it from the project's Compile items.
    /// </summary>
    private void WriteMarker(Project package)
    {
        var directory = DirectoryOf(package);
        var obj = Path.Combine(directory, "obj") + Path.DirectorySeparatorChar;
        File.WriteAllLines(MarkerOf(package.Name), new[] { "symbols: " + package.Symbols, "nullable: " + package.Nullable }.Concat(Compiled(package).Select(file =>
            (file.StartsWith(obj, StringComparison.Ordinal) ? "compiled: " : "")
            + Path.GetRelativePath(directory, file).Replace('\\', '/'))));
    }

    /// <summary>
    /// The app's assets file, in the shape NuGet's restore writes it: each project the app reaches
    /// as a library of the <c>project</c> type, named by its project file's path from the app's, and
    /// under the target framework the libraries each one depends on. A package is a library of the
    /// <c>package</c> type.
    /// </summary>
    private void WriteAssets(string path, Project app, IReadOnlyDictionary<string, string[]>? graph)
    {
        var appDirectory = DirectoryOf(app.Name);
        var targets = new JsonObject();
        var libraries = new JsonObject();
        foreach (var project in _projects.Where(project => !project.IsApp))
        {
            var key = project.Name + "/1.0.0";
            var dependencies = new JsonObject();
            foreach (var reference in graph is not null && graph.TryGetValue(project.Name, out var given) ? given : project.References)
                dependencies[reference] = "1.0.0";
            targets[key] = new JsonObject
            {
                ["type"] = project.IsPackage ? "package" : "project",
                ["dependencies"] = dependencies,
            };
            var relative = Path.GetRelativePath(appDirectory, ProjectFileOf(project.Name)).Replace('\\', '/');
            libraries[key] = project.IsPackage
                ? new JsonObject { ["type"] = "package", ["path"] = project.Name.ToLowerInvariant() + "/1.0.0" }
                : new JsonObject { ["type"] = "project", ["path"] = relative, ["msbuildProject"] = relative };
        }
        var assets = new JsonObject
        {
            ["version"] = 3,
            ["targets"] = new JsonObject { ["net10.0"] = targets },
            ["libraries"] = libraries,
            // Where restore put the packages: the graph finds a package's marker beside its id and version.
            ["packageFolders"] = new JsonObject { [PackageFolder] = new JsonObject() },
            ["project"] = new JsonObject
            {
                ["restore"] = new JsonObject { ["projectPath"] = ProjectFileOf(app.Name) },
            },
        };
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, assets.ToJsonString());
    }

    /// <summary>The projects one reaches, directly or through another, as MSBuild lets references flow.</summary>
    private IEnumerable<Project> Reached(Project project)
    {
        var reached = new List<Project>();
        void Follow(Project from)
        {
            foreach (var name in from.References)
            {
                var reference = _projects.Single(candidate => candidate.Name == name);
                if (reached.Contains(reference)) continue;
                reached.Add(reference);
                Follow(reference);
            }
        }
        Follow(project);
        return reached;
    }

    public void Dispose()
    {
        // Best effort: on Windows a compiled assembly the build still holds open is refused as access denied, and a
        // temporary folder left behind costs nothing a test reads.
        try { Directory.Delete(_temporary, recursive: true); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
