using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;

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

    /// <summary>The project or the source library <paramref name="file"/> is one of, or null for the app's own and a pack's.</summary>
    public ReferencedProject? ProjectOf(string file) => Projects.Keys.FirstOrDefault(project => project.Holds(file));

    /// <summary>Whether <paramref name="file"/> is of a library a package carries.</summary>
    public bool IsAPackages(string file) => ProjectOf(file) is { } project && ProjectSources.IsMarker(project.ProjectFile);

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
        var name = handed?.AssemblyName ?? (Directory.GetFiles(projectDirectory, "*.csproj", SearchOption.TopDirectoryOnly) is [var project, ..]
            ? Path.GetFileNameWithoutExtension(project)
            : "DesignAssembly");

        var packs = Packs(handed, assemblies, mayRead).SelectMany(ProjectCompilationHelper.GetProjectSourceFiles).ToHashSet(StringComparer.Ordinal);
        packs.ExceptWith(files);
        var all = files.Concat(packs).ToList();

        var (projects, graph) = Attempt(() => handed is null ? LibrariesOf(projectDirectory, assemblies, mayRead, mayReference) : ProjectsOf(handed, assemblies, mayRead, mayReference));
        if (graph is not null && projects.Count > 0 && Attempt(() =>
            {
                var app = ProjectCompilations.Create(name, all, assemblies, addStandardReferences: false, projects, graph, read, ParseDefaults.Options, out var built);
                return new HandedSources(app, packs, built);
            }) is { } whole)
            return whole;
        return new HandedSources(ProjectCompilationHelper.CompilationOf(all, assemblies, name, addStandardReferences: false, read), packs, NoProject);
    }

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
    private static (IReadOnlyList<ReferencedProject> Projects, ProjectGraph? Graph) ProjectsOf(AppBuildOptions handed, IReadOnlyList<string> assemblies, Func<string, bool> mayRead,
        Func<string, bool> mayReference)
    {
        if (handed is not { ProjectsFile: { } list, ProjectAssetsFile: { } assets } || !mayRead(list) || !mayRead(assets)
            || handed.SourcesFile is { } sources && !mayRead(sources)) return default;
        var referenced = assemblies.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return (ReferencedProject.ReadList(list, ProjectSources.ReadAll(handed.SourcesFile, mayRead).Projects,
            (assembly, project) => referenced.Contains(assembly) && (mayRead(project) || project == MarkerBeside(assembly))), ProjectGraph.Read(assets, mayReference));
    }

    /// <summary>The source libraries among <paramref name="assemblies"/>, for an app no eqc compiled.</summary>
    private static (IReadOnlyList<ReferencedProject> Projects, ProjectGraph? Graph) LibrariesOf(string projectDirectory, IReadOnlyList<string> assemblies, Func<string, bool> mayRead,
        Func<string, bool> mayReference)
    {
        var libraries = assemblies.Select(assembly => (Assembly: assembly, Marker: MarkerBeside(assembly))).Where(found => found.Marker is not null)
            .Select(found => ReferencedProject.OfPackage(found.Assembly, found.Marker!)).ToList();
        var assets = Path.Combine(projectDirectory, "obj", "project.assets.json");
        return libraries.Count > 0 && mayRead(assets) ? (libraries, ProjectGraph.Read(assets, mayReference)) : default;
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

    /// <summary>What <paramref name="read"/> answers, or nothing where what a build wrote is no longer there or holds another
    /// shape: the app is then compiled as one that was handed nothing, and what it misses is said where it is named.</summary>
    private static T? Attempt<T>(Func<T> read)
    {
        try { return read(); }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException) { return default; }
    }
}
