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

    private HandedSources(Compilation compilation, IReadOnlySet<string> packFiles, IReadOnlyDictionary<ReferencedProject, Compilation> projects)
    {
        Compilation = compilation;
        PackFiles = packFiles;
        Projects = projects;
    }

    /// <summary>The app's compilation.</summary>
    public Compilation Compilation { get; }

    /// <summary>The files of the icon packs in it, which are read and never written as modules.</summary>
    public IReadOnlySet<string> PackFiles { get; }

    /// <summary>The projects and the source libraries it references as compilations, each with its own.</summary>
    public IReadOnlyDictionary<ReferencedProject, Compilation> Projects { get; }

    /// <summary>Whether <paramref name="project"/> is a library a package carries, whose source is its author's.</summary>
    public static bool IsAPackage(ReferencedProject project) => ProjectSources.IsMarker(project.ProjectFile);

    /// <summary>The project or the source library whose compilation holds <paramref name="file"/> and the app's does not, or null.</summary>
    public ReferencedProject? ProjectThatHolds(string file) =>
        Compilation.SyntaxTrees.Any(tree => SamePath(tree.FilePath, file)) ? null
            : Projects.FirstOrDefault(project => project.Value.SyntaxTrees.Any(tree => SamePath(tree.FilePath, file))).Key;

    /// <summary>The files the developer writes: the app's own, and those of each project it references.</summary>
    public IEnumerable<SyntaxTree> Written => Compilation.SyntaxTrees.Where(tree => !PackFiles.Contains(tree.FilePath))
        .Concat(Projects.Where(project => !IsAPackage(project.Key)).SelectMany(project => project.Value.SyntaxTrees))
        .Where(tree => tree.FilePath.Length > 0);

    /// <summary>The compilation <paramref name="tree"/> is read in, with it in the place of its file's own: the one of the project that
    /// holds the file, or the app's.</summary>
    public Compilation With(SyntaxTree tree)
    {
        var compilation = ProjectThatHolds(tree.FilePath) is { } project ? Projects[project] : Compilation;
        return compilation.SyntaxTrees.FirstOrDefault(held => SamePath(held.FilePath, tree.FilePath)) is { } own
            ? compilation.ReplaceSyntaxTree(own, tree)
            : compilation.AddSyntaxTrees(tree);
    }

    /// <summary>The file at <paramref name="path"/> with <paramref name="text"/> in it, read as the project that holds it reads it.</summary>
    public SyntaxTree Read(string path, SourceText text)
    {
        var compilation = ProjectThatHolds(path) is { } project ? Projects[project] : Compilation;
        var held = compilation.SyntaxTrees.FirstOrDefault(tree => SamePath(tree.FilePath, path));
        return CSharpSyntaxTree.ParseText(text, held?.Options as CSharpParseOptions ?? ParseDefaults.Options, held?.FilePath ?? path);
    }

    /// <summary>The same app once <paramref name="edits"/> are made: a file's tree, or null for one the app did not have, and the one that
    /// takes its place, or null for one that is gone. A project one of them is in is another compilation, and so is what
    /// references it.</summary>
    public HandedSources With(IReadOnlyList<(SyntaxTree? Before, SyntaxTree? After)> edits)
    {
        var made = new Dictionary<Compilation, Compilation>(ReferenceEqualityComparer.Instance);
        Compilation Now(Compilation was)
        {
            if (made.TryGetValue(was, out var known)) return known;
            var now = was;
            foreach (var (before, after) in edits)
                if (before is not null && was.ContainsSyntaxTree(before))
                    now = after is null ? now.RemoveSyntaxTrees(before) : now.ReplaceSyntaxTree(before, after);
            foreach (var reference in was.References.OfType<CompilationReference>())
                if (Now(reference.Compilation) is var other && other != reference.Compilation)
                    now = now.ReplaceReference(reference, other.ToMetadataReference());
            return made[was] = now;
        }

        var app = Now(Compilation).AddSyntaxTrees(edits.Where(edit => edit.Before is null).Select(edit => edit.After!));
        return new HandedSources(app, PackFiles, Projects.All(project => Now(project.Value) == project.Value)
            ? Projects
            : Projects.ToDictionary(project => project.Key, project => Now(project.Value)));
    }

    /// <summary>
    /// What C# says of <paramref name="tree"/>, which is read among the sources, as every library's author sees it. The next build says it
    /// over the libraries' assemblies, <paramref name="assemblies"/>, and two things it says of the sources alone are left out:
    /// a name only a source generator of a library writes, which no source has, and, at each use of a pack's type, that the pack's
    /// assembly has it too.
    /// </summary>
    public IEnumerable<Diagnostic> Said(SyntaxTree tree, IEnumerable<MetadataReference> assemblies)
    {
        var compilation = With(tree);
        var model = compilation.GetSemanticModel(tree);
        var said = model.GetDiagnostics().Where(diagnostic => diagnostic.Id != "CS0436" || !IsOfAPack(diagnostic)).ToList();
        if (Projects.Count == 0 || !said.Exists(IsAnError)) return said;

        var stands = OverAssemblies(compilation, assemblies).GetSemanticModel(tree).GetDiagnostics().Where(IsAnError).Select(PlaceOf).ToHashSet();
        return said.Where(diagnostic => !IsAnError(diagnostic) || stands.Contains(PlaceOf(diagnostic)));

        static bool IsAnError(Diagnostic diagnostic) => diagnostic.Severity == DiagnosticSeverity.Error;

        SyntaxNode At(Diagnostic diagnostic) => tree.GetRoot().FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);

        bool IsOfAPack(Diagnostic diagnostic) => model.GetSymbolInfo(At(diagnostic)).Symbol is { } type
            && type.DeclaringSyntaxReferences.Any(declaration => PackFiles.Contains(declaration.SyntaxTree.FilePath));

        // Of a.b.c() one compilation may miss the b and the other the c.
        TextSpan PlaceOf(Diagnostic diagnostic)
        {
            var at = At(diagnostic);
            while (at.Parent is MemberAccessExpressionSyntax or QualifiedNameSyntax or InvocationExpressionSyntax or ConditionalAccessExpressionSyntax or MemberBindingExpressionSyntax)
                at = at.Parent;
            return at.Span;
        }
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

        // As a build leaves them out: one in the app's own folder, or in a pack's, is read with it.
        var projects = graph is null ? [] : (Attempt(() => handed is null ? LibrariesOf(assemblies) : ProjectsOf(handed, assemblies, mayRead)) ?? [])
            .Where(project => !folders.Append(Path.GetFullPath(projectDirectory)).Contains(Path.TrimEndingDirectorySeparator(project.Directory), paths)).ToList();
        return (projects.Count > 0 ? Attempt(() => Over(projects, graph!, packs)) ?? Attempt(() => Over(projects, graph!, NoFile)) : null)
            ?? Attempt(() => Alone(packs)) ?? Alone(NoFile);

        // A project inside the app's folder keeps its files: they are in the folder's walk, and the app's build leaves them out.
        HandedSources Over(IReadOnlyList<ReferencedProject> projects, ProjectGraph graph, IReadOnlySet<string> packs)
        {
            var theirs = projects.SelectMany(project => project.SourceFiles().Where(file => file.StartsWith(project.Directory, StringComparison.Ordinal))).ToHashSet(paths);
            var app = ProjectCompilations.Create(name, files.Where(file => !theirs.Contains(file)).Concat(packs), assemblies, addStandardReferences: false, projects, graph,
                read, ParseDefaults.Options, out var built);
            return new HandedSources(AsRead(app), packs, built);
        }

        HandedSources Alone(IReadOnlySet<string> packs) =>
            new(AsRead(ProjectCompilationHelper.CompilationOf(files.Concat(packs).ToList(), assemblies, name, addStandardReferences: false, read)), packs, NoProject);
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
        return folders.Select(at => PackageSources(at, PackMarker)).OfType<string>().Concat(beside)
            .Select(at => Path.TrimEndingDirectorySeparator(Path.GetFullPath(at))).Distinct(StringComparer.Ordinal);
    }

    /// <summary>The projects the last build handed eqc, of those whose assembly the app still references.</summary>
    private static IReadOnlyList<ReferencedProject> ProjectsOf(AppBuildOptions handed, IReadOnlyList<string> assemblies, Func<string, bool> mayRead)
    {
        if (handed.ProjectsFile is not { } list || !mayRead(list) || handed.SourcesFile is { } sources && !mayRead(sources)) return [];
        var referenced = assemblies.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return ReferencedProject.ReadList(list, ProjectSources.ReadAll(handed.SourcesFile, mayRead).Projects,
            (assembly, project) => referenced.Contains(assembly) && (mayRead(project) || project == MarkerBeside(assembly)));
    }

    /// <summary>The source libraries among <paramref name="assemblies"/>, for an app no eqc compiled.</summary>
    private static IReadOnlyList<ReferencedProject> LibrariesOf(IReadOnlyList<string> assemblies) =>
        assemblies.Select(assembly => (Assembly: assembly, Marker: MarkerBeside(assembly))).Where(found => found.Marker is not null)
            .Select(found => ReferencedProject.OfPackage(found.Assembly, found.Marker!)).ToList();

    /// <summary>The restore graph of the app whose build writes in <paramref name="folder"/>, wherever the app keeps what it builds: in the
    /// first folder above that holds one.</summary>
    private static string? AssetsAbove(string? folder, Func<string, bool> mayRead)
    {
        for (var at = folder; at is not null && mayRead(at); at = Path.GetDirectoryName(at))
            if (Path.Combine(at, "project.assets.json") is var assets && mayRead(assets) && File.Exists(assets)) return assets;
        return null;
    }

    private static string? MarkerBeside(string assembly) =>
        Path.GetDirectoryName(assembly) is { } at && PackageSources(at, ProjectSources.MarkerName) is { } sources ? Path.Combine(sources, ProjectSources.MarkerName) : null;

    /// <summary>The folder a package carries its sources in, <c>tools/source</c>, from the one its assembly is in,
    /// <c>lib/net10.0</c>, where it holds <paramref name="marker"/>.</summary>
    private static string? PackageSources(string assemblyFolder, string marker) =>
        Path.GetFullPath(Path.Combine(assemblyFolder, "..", "..", "tools", "source")) is var sources && File.Exists(Path.Combine(sources, marker)) ? sources : null;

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
