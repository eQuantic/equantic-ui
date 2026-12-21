using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// The app's compilation over the projects it references, each one a compilation of its own.
/// <para>
/// A referenced project used to reach the build as the assembly MSBuild resolved, and a type read
/// from an assembly has no source: every rule that asks whether a type is declared in source (which
/// is how the compiler tells a type it writes a module for) answered no, so a page that named one
/// built with no diagnostic and failed in the browser (#624). Read through a reference to the
/// project's own COMPILATION, the same type is declared in source, in the project's file. That is
/// how Roslyn itself models a project reference.
/// </para>
/// <para>
/// One compilation per project, never the projects' sources added to the app's: each keeps its own
/// <c>global using</c> directives and its own internal types, so a name one project's directive
/// brings in is not ambiguous in another, and two projects that each declare an internal type of one
/// full name are two types.
/// </para>
/// </summary>
internal static class ProjectCompilations
{
    /// <summary>
    /// The app's compilation, referencing each of <paramref name="projects"/> as a compilation in
    /// place of its assembly.
    /// </summary>
    /// <param name="assemblyName">The app's assembly name.</param>
    /// <param name="sourceFiles">The app's own source.</param>
    /// <param name="assemblyPaths">The reference list MSBuild resolved for the app. It holds what the
    /// app's projects need too, since references flow, so each project is compiled against it.</param>
    /// <param name="addStandardReferences">See <see cref="ProjectCompilationHelper.CreateCompilationFromSources"/>.</param>
    /// <param name="projects">The referenced projects, in any order.</param>
    /// <param name="graph">Which project references which, as restore wrote it.</param>
    /// <param name="read">How an assembly is read; null reads each file anew.</param>
    /// <param name="appOptions">What the app's files are parsed with; each project's are its own
    /// (<see cref="ReferencedProject.ParseOptions"/>).</param>
    /// <param name="referenceSources">The reference-only sources among <paramref name="sourceFiles"/>, an icon pack's above
    /// all: each project's compilation holds them too, so a glyph a library names is read from its initializer and inlined
    /// as the app's pages inline it, where the pack's assembly alone left a name no module declares (#2594).</param>
    /// <param name="built">Each project a compilation was built for, with that compilation. A project
    /// with no C# source (another language's) keeps its assembly and is not here.</param>
    public static Compilation Create(string assemblyName, IEnumerable<string> sourceFiles,
        IEnumerable<string> assemblyPaths, bool addStandardReferences,
        IReadOnlyList<ReferencedProject> projects, ProjectGraph graph, Func<string, MetadataReference>? read,
        CSharpParseOptions appOptions, IReadOnlyList<string> referenceSources,
        out IReadOnlyDictionary<ReferencedProject, Compilation> built)
    {
        // Parsed once and shared by the app's compilation and every project's: a tree may belong to each compilation that
        // holds it, a pack is thousands of glyphs, and a warm build knows by the tree itself that it is no project's file
        // (AppBuild.IsAsWritten).
        var packTrees = Parse(referenceSources, appOptions);
        var sources = projects.ToDictionary(project => project, project => project.SourceFiles());
        var compiled = projects.Where(project => project.Sources is { } listed
            ? listed.OwnFiles.Count > 0
            : sources[project].Any(IsItsOwnSource)).ToList();

        // The assemblies of the projects compiled here are not loaded: a type read from both its
        // compilation and its assembly is two types of one name, and every use of it ambiguous.
        var metadata = ProjectCompilationHelper.LoadReferences(assemblyPaths, addStandardReferences,
            compiled.Select(project => project.AssemblyFileName).ToHashSet(StringComparer.OrdinalIgnoreCase), read);

        // In the order the projects reference one another, each referencing the ones it reaches,
        // directly or through another: a type of a third project named in a signature of a second
        // resolves only where the third is referenced too. The order is the restore graph's, never
        // the assemblies': a constant read from another project is copied into the reader, and a
        // reference assembly keeps no method body, so a library that reads only a constant of a
        // project names no reference to it, and was compiled without it (#887).
        var byProjectFile = new Dictionary<string, ReferencedProject>(graph.Paths);
        foreach (var project in compiled)
        {
            if (!graph.Holds(project.ProjectFile))
                throw new InvalidDataException(
                    $"the restore graph does not hold '{project.ProjectFile}', so which projects it references is not known: restore the app again");
            byProjectFile.TryAdd(project.ProjectFile, project);
        }

        var compilations = new Dictionary<ReferencedProject, Compilation>();
        var reaches = new Dictionary<string, List<string>>(graph.Paths);

        // Every project file one reaches through the graph, whether or not the project is compiled
        // here. A project with no C# of its own keeps its assembly, and the references it makes
        // still flow through it: with the walk stopped there, a library that reaches a project
        // through such a one was compiled without it, since that project's assembly is not among the
        // references either (found in review of #887).
        List<string> Reaches(string file, HashSet<string> onPath)
        {
            if (reaches.TryGetValue(file, out var known)) return known;
            var reached = new List<string>();
            // Projects cannot reference one another in a circle, which restore refuses, so a project
            // met again on its own path is a graph written by hand: it is left out where it closes
            // the circle.
            if (!onPath.Add(file)) return reached;
            foreach (var reference in graph.ReferencesOf(file))
            foreach (var further in Reaches(reference, onPath).Append(reference))
                if (!graph.Paths.Equals(further, file) && !reached.Contains(further, graph.Paths)) reached.Add(further);
            onPath.Remove(file);
            return reaches[file] = reached;
        }

        Compilation Build(ReferencedProject project)
        {
            if (compilations.TryGetValue(project, out var known)) return known;
            var references = new List<MetadataReference>(metadata);
            foreach (var file in Reaches(project.ProjectFile, new HashSet<string>(graph.Paths)))
                if (byProjectFile.TryGetValue(file, out var dependency) && dependency != project)
                    references.Add(Build(dependency).ToMetadataReference());
            var trees = Parse(sources[project], project.ParseOptions);
            trees.Add(Declarations(project));
            trees.AddRange(packTrees);
            return compilations[project] = CSharpCompilation.Create(
                project.AssemblyName, trees, references, ProjectCompilationHelper.Options);
        }

        var appReferences = new List<MetadataReference>(metadata);
        foreach (var project in compiled) appReferences.Add(Build(project).ToMetadataReference());

        built = compilations;
        var packFiles = referenceSources.ToHashSet(StringComparer.Ordinal);
        var appTrees = Parse(sourceFiles.Where(file => !packFiles.Contains(file)), appOptions);
        appTrees.AddRange(packTrees);
        return CSharpCompilation.Create(assemblyName, appTrees, appReferences, ProjectCompilationHelper.Options);
    }

    /// <summary>A file the project's own directory holds, as against the global usings its build
    /// generated: a project with none of the first is not written in C#.</summary>
    private static bool IsItsOwnSource(string file) =>
        !file.EndsWith(".GlobalUsings.g.cs", StringComparison.Ordinal);

    /// <summary>The files that exist, parsed side by side and kept in the order given: a referenced
    /// project can hold hundreds of files the browser never reaches, and each is parsed all the same.</summary>
    private static List<SyntaxTree> Parse(IEnumerable<string> files, CSharpParseOptions options) =>
        files.Where(File.Exists)
            .AsParallel().AsOrdered()
            .Select(file => CSharpSyntaxTree.ParseText(File.ReadAllText(file), options, path: file))
            .ToList();

    /// <summary>
    /// The key of the assembly metadata that says a compilation is one the build made apart from the source
    /// of a project or of a package, which an assembly read from a file cannot say: the runtime's own
    /// sources are parsed into the app's compilation, and their types are the runtime's by their namespaces
    /// (<see cref="CodeGen.TypeSymbolExtensions.IsRuntimeProvided"/>). A project the app references is
    /// compiled from its source and is none of those, whatever its namespaces are called.
    /// </summary>
    internal const string SourceLibraryKey = "eQuantic.SourceLibrary";

    /// <summary>Whether <paramref name="assembly"/> is one of the compilations this class made of a project's
    /// or a package's source.</summary>
    internal static bool IsCompiledApart(IAssemblySymbol assembly) =>
        assembly.GetAttributes().Any(attribute => attribute.AttributeClass is { Name: "AssemblyMetadataAttribute" }
            && attribute.ConstructorArguments is [{ Value: SourceLibraryKey }, ..]);

    /// <summary>The project's declarations as source, since the assembly that carried them is not loaded: the
    /// friends it names, and that its compilation is the build's own, made from its source.</summary>
    private static SyntaxTree Declarations(ReferencedProject project)
    {
        var text = string.Concat(project.FriendAssemblies.Select(friend =>
            $"[assembly: System.Runtime.CompilerServices.InternalsVisibleTo({SymbolDisplay.FormatLiteral(friend, quote: true)})]\n"))
            + $"[assembly: System.Reflection.AssemblyMetadata({SymbolDisplay.FormatLiteral(SourceLibraryKey, quote: true)}, \"\")]\n";
        return CSharpSyntaxTree.ParseText(text, project.ParseOptions, path: DeclarationsPath(project));
    }

    /// <summary>Where the project's declarations are said to come from: a tree of the compilation that no file
    /// on disk holds.</summary>
    internal static string DeclarationsPath(ReferencedProject project) =>
        Path.Combine(project.Directory, "obj", "eQuantic", project.AssemblyName + ".Declarations.g.cs");
}
