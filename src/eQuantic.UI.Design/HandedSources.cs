using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace eQuantic.UI.Design;

/// <summary>
/// An app compiled with the C# a build of it hands eqc beside the app's own (#3308): an icon pack's, which joins the app's compilation so that a glyph is read where it is
/// used, and that of each project and source library the app references, a compilation of its own. An
/// editor that was handed neither showed nothing of a screen that named one.
/// <para>
/// What the web SDK handed eqc is in the response file beside the reference list. The native SDK runs no eqc and writes none:
/// there a package says for itself that it carries its sources, by the marker the web SDK finds it by.
/// </para>
/// </summary>
internal sealed class HandedSources
{
    private const string ResponseFile = "equantic.eqc.rsp";
    private const string PackMarker = "EqIconPack.marker";

    private static readonly IReadOnlyDictionary<ReferencedProject, Compilation> NoProject = new Dictionary<ReferencedProject, Compilation>();
    private static readonly IReadOnlySet<string> NoFile = new HashSet<string>();

    /// <summary>The projects as they were when the app was opened.</summary>
    private readonly IReadOnlyDictionary<ReferencedProject, Compilation> _opened;
    private readonly Lazy<GeneratedNames> _generated;

    /// <summary>When a project was last built, by its own assemblies and by what the app's build says of it.</summary>
    private readonly Func<ReferencedProject, DateTime> _builtAt;

    private HandedSources(Compilation compilation, IReadOnlySet<string> packFiles, IReadOnlyDictionary<ReferencedProject, Compilation> projects, Func<string, bool> mayReference,
        IReadOnlyList<string> lists)
        : this(compilation, packFiles, projects, projects, new Lazy<GeneratedNames>(() => new GeneratedNames(projects, mayReference)),
            project => lists.Append(project.AssemblyPath).Append(GeneratedNames.WrittenFor(project.AssemblyPath, mayReference)).Max(File.GetLastWriteTimeUtc))
    {
    }

    private HandedSources(Compilation compilation, IReadOnlySet<string> packFiles, IReadOnlyDictionary<ReferencedProject, Compilation> projects,
        IReadOnlyDictionary<ReferencedProject, Compilation> opened, Lazy<GeneratedNames> generated, Func<ReferencedProject, DateTime> builtAt)
    {
        _builtAt = builtAt;
        Compilation = compilation;
        PackFiles = packFiles;
        Projects = projects;
        _opened = opened;
        _generated = generated;
    }

    /// <summary>The app's compilation.</summary>
    public Compilation Compilation { get; }

    /// <summary>The files of the icon packs in it, which are read and never written as modules.</summary>
    public IReadOnlySet<string> PackFiles { get; }

    /// <summary>The projects and the source libraries it references as compilations, each with its own.</summary>
    public IReadOnlyDictionary<ReferencedProject, Compilation> Projects { get; }

    /// <summary>What a source generator writes in the projects, which their assemblies hold and no file of theirs does.</summary>
    public GeneratedNames Generated => _generated.Value;

    /// <summary>When <paramref name="project"/> was last built: what was made in its folder since is in no list.</summary>
    public DateTime BuiltAt(ReferencedProject project) => _builtAt(project);

    /// <summary>Whether <paramref name="project"/> is a library a package carries, whose source is its author's.</summary>
    public static bool IsAPackage(ReferencedProject project) => ProjectSources.IsMarker(project.ProjectFile);

    /// <summary>The project or the source library whose compilation holds <paramref name="file"/> and the app's does not, or null.</summary>
    public ReferencedProject? ProjectThatHolds(string file) =>
        Compilation.SyntaxTrees.Any(tree => SamePath(tree.FilePath, file)) ? null
            : Projects.FirstOrDefault(project => project.Value.SyntaxTrees.Any(tree => SamePath(tree.FilePath, file))).Key;

    /// <summary>The project whose compilation <paramref name="tree"/> is in, or null for one of the app's.</summary>
    public ReferencedProject? ProjectOf(SyntaxTree tree) => Projects.FirstOrDefault(project => project.Value.ContainsSyntaxTree(tree)).Key;

    /// <summary>The files the developer writes: the app's own, and those of each project it references.</summary>
    public IEnumerable<SyntaxTree> Written => Compilation.SyntaxTrees.Where(tree => !PackFiles.Contains(tree.FilePath))
        .Concat(Projects.Where(project => !IsAPackage(project.Key)).SelectMany(project => project.Value.SyntaxTrees))
        .Where(tree => tree.FilePath.Length > 0);

    /// <summary>The compilation <paramref name="tree"/> is read in, with it in the place of its file's own: the one of the project that
    /// holds the file, or the app's.</summary>
    public Compilation With(SyntaxTree tree) => Holding(ProjectThatHolds(tree.FilePath) is { } project ? Projects[project] : Compilation, tree);

    /// <summary><paramref name="tree"/> over <paramref name="assemblies"/> and by itself, with what its project puts in every file: the rest of the
    /// project is its assembly's.</summary>
    public Compilation Alone(SyntaxTree tree, IEnumerable<MetadataReference> assemblies)
    {
        var all = OverAssemblies(With(tree), assemblies);
        return all.RemoveSyntaxTrees(all.SyntaxTrees.Where(each => each != tree && !IsOfEveryFile(each)));
    }

    /// <summary>Whether <paramref name="tree"/> is one a project puts in every file of its: the usings of all of them.</summary>
    public static bool IsOfEveryFile(SyntaxTree tree) =>
        tree.GetRoot() is CompilationUnitSyntax unit && unit.Usings.Any(directive => directive.GlobalKeyword.RawKind != 0);

    /// <summary>
    /// What a frame of <paramref name="tree"/> is compiled from, the first that compiles: the app, over the assemblies it references, or the project
    /// the file is of, whose internals it may name. Where a source generator writes something of that project no file holds it, and the
    /// project's assembly does: the files that name it are left out, each type of theirs is the assembly's, and then every other file is. A mistake in one of
    /// them is no generator's, and stops the frame as it stops a build (<see cref="MistakesBeside"/>).
    /// </summary>
    public IEnumerable<Compilation> Drawing(SyntaxTree tree, IReadOnlyList<MetadataReference> assemblies)
    {
        var own = OverAssemblies(With(tree), assemblies);
        if (ProjectThatHolds(tree.FilePath) is not { } project)
        {
            yield return own;
            yield break;
        }
        yield return own.RemoveReferences(own.References.Where(reference => reference is PortableExecutableReference { FilePath: { } file } && SamePath(file, project.AssemblyPath)));
        if (MistakesBeside(tree, assemblies).Any()) yield break;

        // Under a name of its own, or what it takes from the assembly would be looked for in itself.
        var rest = own.WithAssemblyName($"{own.AssemblyName}.Frame");
        while (rest.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).Select(error => error.Location.SourceTree)
            .OfType<SyntaxTree>().Where(broken => broken != tree).Distinct().ToList() is { Count: > 0 } broken) rest = rest.RemoveSyntaxTrees(broken);
        yield return rest;
        yield return Alone(tree, assemblies).WithAssemblyName(rest.AssemblyName);
    }

    /// <summary>What C# says is wrong in the other files of the project <paramref name="tree"/> is of, or nothing for one of the app's, whose compilation says it.</summary>
    public IEnumerable<Diagnostic> MistakesBeside(SyntaxTree tree, IReadOnlyList<MetadataReference> assemblies) =>
        ProjectThatHolds(tree.FilePath) is not { } project ? [] : Projects[project].SyntaxTrees
            .Where(beside => !SamePath(beside.FilePath, tree.FilePath) && With(beside).GetSemanticModel(beside).GetDiagnostics().Any(IsAnError))
            .SelectMany(beside => DocumentDiagnostics.Of(beside, this, assemblies).Where(IsAnError));

    private static bool IsAnError(Diagnostic diagnostic) => diagnostic.Severity == DiagnosticSeverity.Error;

    /// <summary>The compilation <paramref name="tree"/> is read in, over the projects as they were when the app was opened, or null where none of
    /// them has changed.</summary>
    public Compilation? AsOpened(SyntaxTree tree)
    {
        if (ReferenceEquals(Projects, _opened)) return null;
        if (ProjectThatHolds(tree.FilePath) is { } project) return Holding(_opened[project], tree);
        var app = Holding(Compilation, tree);
        foreach (var reference in app.References.OfType<CompilationReference>().ToList())
            if (Projects.FirstOrDefault(each => ReferenceEquals(each.Value, reference.Compilation)).Key is { } changed && _opened[changed] != reference.Compilation)
                app = app.ReplaceReference(reference, _opened[changed].ToMetadataReference());
        return app;
    }

    private static Compilation Holding(Compilation compilation, SyntaxTree tree) =>
        compilation.SyntaxTrees.FirstOrDefault(held => SamePath(held.FilePath, tree.FilePath)) is { } own
            ? compilation.ReplaceSyntaxTree(own, tree)
            : compilation.AddSyntaxTrees(tree);

    /// <summary>The file at <paramref name="path"/> with <paramref name="text"/> in it, read as the project that holds it reads it.</summary>
    public SyntaxTree Read(string path, SourceText text)
    {
        var compilation = ProjectThatHolds(path) is { } project ? Projects[project] : Compilation;
        var held = compilation.SyntaxTrees.FirstOrDefault(tree => SamePath(tree.FilePath, path));
        return CSharpSyntaxTree.ParseText(text, held?.Options as CSharpParseOptions ?? ParseDefaults.Options, held?.FilePath ?? path);
    }

    /// <summary>The same app once <paramref name="edits"/> are made. A project one of them is in is another compilation, and so is what
    /// references it.</summary>
    public HandedSources With(IReadOnlyList<SourceEdit> edits)
    {
        var made = new Dictionary<Compilation, Compilation>(ReferenceEqualityComparer.Instance);
        Compilation Now(Compilation was, ReferencedProject? project)
        {
            if (made.TryGetValue(was, out var known)) return known;
            var now = was;
            foreach (var (before, after, of) in edits)
            {
                if (before is null) now = of == project ? now.AddSyntaxTrees(after!) : now;
                else if (was.ContainsSyntaxTree(before)) now = after is null ? now.RemoveSyntaxTrees(before) : now.ReplaceSyntaxTree(before, after);
            }
            foreach (var reference in was.References.OfType<CompilationReference>())
                if (Now(reference.Compilation, ProjectOf(reference.Compilation)) is var other && other != reference.Compilation)
                    now = now.ReplaceReference(reference, other.ToMetadataReference());
            return made[was] = now;
        }

        var app = Now(Compilation, null);
        return new HandedSources(app, PackFiles, Projects.All(project => Now(project.Value, project.Key) == project.Value)
            ? Projects
            : Projects.ToDictionary(project => project.Key, project => Now(project.Value, project.Key)), _opened, _generated, _builtAt);

        ReferencedProject? ProjectOf(Compilation compilation) => Projects.FirstOrDefault(project => ReferenceEquals(project.Value, compilation)).Key;
    }

    /// <summary><paramref name="compilation"/> over the assemblies its build referenced, as C# compiles it and as the app runs: it holds no
    /// source of a pack, and references no project's.</summary>
    public Compilation OverAssemblies(Compilation compilation, IEnumerable<MetadataReference> assemblies) =>
        compilation.RemoveSyntaxTrees(compilation.SyntaxTrees.Where(tree => PackFiles.Contains(tree.FilePath))).WithReferences(assemblies);

    internal static bool SamePath(string? a, string? b) =>
        !string.IsNullOrEmpty(a) && !string.IsNullOrEmpty(b)
        && string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The app of <paramref name="files"/> over <paramref name="assemblies"/>, the reference list a build wrote in
    /// <paramref name="folder"/>. A project the build handed whose source cannot be read, or that the list no longer names, keeps
    /// its assembly, as every one did, and what names a type of it is refused where it is named (EQ2004). A path a list
    /// holds is asked about before anything asks the disk for it or makes it absolute: a file outside a package is read where
    /// <paramref name="mayRead"/> says so, and a package's where <paramref name="mayReference"/> does, as its assembly is.
    /// </summary>
    public static HandedSources Compile(string projectDirectory, string? folder, IReadOnlyList<string> files, IReadOnlyList<string> assemblies,
        Func<string, MetadataReference> read, Func<string, bool> mayRead, Func<string, bool> mayReference)
    {
        var handed = folder is not null && Path.Combine(folder, ResponseFile) is var response && File.Exists(response)
            ? Attempt(() => AppBuildOptions.FromArguments(AppBuildOptions.ReadArguments(["@" + response])))
            : null;
        var assets = handed is null ? AssetsAbove(folder, mayRead) : handed.ProjectAssetsFile is { } stated && mayRead(stated) ? stated : null;
        var graph = assets is null ? null : Attempt(() => ProjectGraph.Read(assets, mayReference));
        var name = handed?.AssemblyName ?? graph?.AppName ?? (Directory.GetFiles(projectDirectory, "*.csproj", SearchOption.TopDirectoryOnly) is [var written, ..]
            ? Path.GetFileNameWithoutExtension(written)
            : "DesignAssembly");

        // One file system takes two spellings of a path for one file: an editor names the app's folder in its own.
        var paths = ProjectGraph.PathsWhere(Path.GetFullPath(projectDirectory));
        var folders = Attempt(() => Packs(handed, assemblies, mayRead).ToList()) ?? [];
        var packs = Attempt(() => folders.SelectMany(ProjectCompilationHelper.GetProjectSourceFiles).ToHashSet(paths)) ?? new HashSet<string>(paths);
        packs.ExceptWith(files);
        string[] lists = [.. new[] { handed?.SourcesFile, handed?.ProjectsFile }.OfType<string>().Where(mayRead)];

        // As a build leaves them out: one in the app's own folder, or in a pack's, is read with it.
        var projects = graph is null ? [] : (Attempt(() => handed is null ? LibrariesOf(assemblies, mayRead) : ProjectsOf(handed, assemblies, mayRead)) ?? [])
            .Where(project => !folders.Append(Path.GetFullPath(projectDirectory)).Contains(Path.TrimEndingDirectorySeparator(project.Directory), paths)).ToList();
        return (projects.Count > 0 ? Attempt(() => Over(projects, graph!, packs)) ?? Attempt(() => Over(projects, graph!, NoFile)) : null)
            ?? Attempt(() => Alone(packs)) ?? Alone(NoFile);

        // A project inside the app's folder keeps its files: they are in the folder's walk, and the app's build leaves them out.
        HandedSources Over(IReadOnlyList<ReferencedProject> projects, ProjectGraph graph, IReadOnlySet<string> packs)
        {
            var theirs = projects.SelectMany(project => project.SourceFiles().Where(file => file.StartsWith(project.Directory, StringComparison.Ordinal))).ToHashSet(paths);
            var app = ProjectCompilations.Create(name, files.Where(file => !theirs.Contains(file)).Concat(packs), assemblies, addStandardReferences: false, projects, graph,
                read, ParseDefaults.Options, out var built);
            return new HandedSources(AsRead(app), packs, built, mayReference, lists);
        }

        HandedSources Alone(IReadOnlySet<string> packs) =>
            new(AsRead(ProjectCompilationHelper.CompilationOf(files.Concat(packs).ToList(), assemblies, name, addStandardReferences: false, read)), packs, NoProject, mayReference, lists);
    }

    /// <summary>
    /// Leaves out the files that take the place of calls in the app's own files: .NET's configuration binder writes one
    /// for <c>Configuration.Get&lt;T&gt;()</c>, and the request delegate generator another. An interceptor names the call
    /// it replaces by the content of the file the call is in, so it answers for the build that wrote it and for no
    /// buffer edited since, and a compilation that holds one emits only where the project has allowed its namespace.
    /// The calls stay the ones the app wrote, which is what each of them means.
    /// </summary>
    private static Compilation AsRead(Compilation compilation) =>
        compilation.RemoveSyntaxTrees(compilation.SyntaxTrees.Where(tree => tree.GetRoot().DescendantNodes()
            .OfType<AttributeSyntax>().Any(attribute => attribute.Parent?.Parent is MethodDeclarationSyntax
                && LastName(attribute.Name) is "InterceptsLocation" or "InterceptsLocationAttribute")));

    private static string LastName(NameSyntax name) => name switch
    {
        QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText,
        AliasQualifiedNameSyntax aliased => aliased.Name.Identifier.ValueText,
        SimpleNameSyntax simple => simple.Identifier.ValueText,
        _ => "",
    };

    /// <summary>The folders of the icon packs the app references: each package's, and beside a source tree the ones the build
    /// listed, or, where none did, the project each assembly was built in.</summary>
    private static IEnumerable<string> Packs(AppBuildOptions? handed, IReadOnlyList<string> assemblies, Func<string, bool> mayRead)
    {
        var folders = assemblies.Select(Path.GetDirectoryName).OfType<string>().Distinct(StringComparer.Ordinal).ToList();
        var beside = handed is null ? folders.Select(at => ProjectSourcesOf(at, mayRead)).OfType<string>()
            : handed.ReferenceSourcesFile is { } list && mayRead(list) && File.Exists(list) ? File.ReadAllLines(list).Where(at => at.Length > 0 && mayRead(at) && Directory.Exists(at))
            : [];
        return folders.Select(at => PackageSources(at, PackMarker, mayRead)).OfType<string>().Concat(beside)
            .Select(at => Path.TrimEndingDirectorySeparator(Path.GetFullPath(at))).Distinct(StringComparer.Ordinal);
    }

    /// <summary>The projects the last build handed eqc, of those whose assembly the app still references.</summary>
    private static IReadOnlyList<ReferencedProject> ProjectsOf(AppBuildOptions handed, IReadOnlyList<string> assemblies, Func<string, bool> mayRead)
    {
        if (handed.ProjectsFile is not { } list || !mayRead(list) || handed.SourcesFile is { } sources && !mayRead(sources)) return [];
        var referenced = assemblies.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return ReferencedProject.ReadList(list, ProjectSources.ReadAll(handed.SourcesFile, mayRead).Projects,
            (assembly, project) => referenced.Contains(assembly) && (mayRead(project) || project == MarkerBeside(assembly, mayRead)));
    }

    /// <summary>The source libraries among <paramref name="assemblies"/>, for an app no eqc compiled.</summary>
    private static IReadOnlyList<ReferencedProject> LibrariesOf(IReadOnlyList<string> assemblies, Func<string, bool> mayRead) =>
        assemblies.Select(assembly => (Assembly: assembly, Marker: MarkerBeside(assembly, mayRead))).Where(found => found.Marker is not null)
            .Select(found => ReferencedProject.OfPackage(found.Assembly, found.Marker!)).ToList();

    /// <summary>The restore graph of the app whose build writes in <paramref name="folder"/>, wherever the app keeps what it builds: in the
    /// first folder above that holds one.</summary>
    private static string? AssetsAbove(string? folder, Func<string, bool> mayRead)
    {
        for (var at = folder; at is not null && mayRead(at); at = Path.GetDirectoryName(at))
            if (Path.Combine(at, "project.assets.json") is var assets && mayRead(assets) && File.Exists(assets)) return assets;
        return null;
    }

    private static string? MarkerBeside(string assembly, Func<string, bool> mayRead) =>
        Path.GetDirectoryName(assembly) is { } at && PackageSources(at, ProjectSources.MarkerName, mayRead) is { } sources ? Path.Combine(sources, ProjectSources.MarkerName) : null;

    /// <summary>The folder a package carries its sources in, <c>tools/source</c>, from the one its assembly is in,
    /// <c>lib/net10.0</c>, where it holds <paramref name="marker"/>. A package's sources are read as its assembly is, wherever NuGet keeps it. An
    /// assembly inside a host's roots leads to nothing outside them.</summary>
    private static string? PackageSources(string assemblyFolder, string marker, Func<string, bool> mayRead)
    {
        if (Path.GetDirectoryName(assemblyFolder) is not { } lib || Path.GetFileName(lib) != "lib" || Path.GetDirectoryName(lib) is not { } package) return null;
        var sources = Path.Combine(package, "tools", "source");
        return (mayRead(sources) || !mayRead(assemblyFolder)) && File.Exists(Path.Combine(sources, marker)) ? sources : null;
    }

    /// <summary>The folder of the icon pack whose build wrote an assembly in <paramref name="assemblyFolder"/>, beside a source
    /// tree: the first above it that holds a project.</summary>
    private static string? ProjectSourcesOf(string assemblyFolder, Func<string, bool> mayRead)
    {
        for (var at = assemblyFolder; at is not null && mayRead(at); at = Path.GetDirectoryName(at))
            if (Directory.EnumerateFiles(at, "*.*proj", new EnumerationOptions()).Any()) return File.Exists(Path.Combine(at, PackMarker)) ? at : null;
        return null;
    }

    /// <summary>What <paramref name="read"/> answers, or nothing where what a build wrote is no longer there, may not be read or holds
    /// another shape: the app is then compiled as one that was handed nothing, and what it misses is said where it is named.</summary>
    private static T? Attempt<T>(Func<T> read) where T : class
    {
        try { return read(); }
        catch (Exception exception) when (IsOfWhatWasWritten(exception)) { return null; }

        // Files are parsed side by side, and what each says comes back inside one.
        static bool IsOfWhatWasWritten(Exception exception) => exception is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException
            || exception is AggregateException every && every.Flatten().InnerExceptions.All(IsOfWhatWasWritten);
    }
}
