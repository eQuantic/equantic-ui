using eQuantic.UI.Compiler.CodeGen.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.IO;
using System.Reflection;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// Provides semantic models for component files.
/// Can use either a full project compilation (with all external types) or minimal compilation (isolated file).
/// </summary>
public class SemanticModelProvider
{
    private readonly List<MetadataReference> _references;
    private Compilation? _projectCompilation;

    public SemanticModelProvider()
    {
        _references = new List<MetadataReference>();
        LoadStandardReferences();
    }

    /// <summary>
    /// Sets the full project compilation to resolve external types.
    /// When set, GetSemanticModel will use this compilation instead of creating a minimal one.
    /// </summary>
    public void SetProjectCompilation(Compilation projectCompilation)
    {
        _projectCompilation = projectCompilation;
        _referencedTrees = null;
        _appTrees = null;
        _walkedTrees = null;
    }

    /// <summary>
    /// Every tree of the projects the app references as compilations, by its file, with the
    /// compilation that holds it; built when a file is first asked for that the app's compilation
    /// does not hold. A file of a referenced project is bound in ITS project's compilation, with
    /// that project's own global usings and internal types (#624).
    /// </summary>
    private Dictionary<string, (Compilation Compilation, SyntaxTree Tree)>? _referencedTrees;

    /// <summary>The app's trees by their full paths, built once, for <see cref="Held"/>.</summary>
    private Dictionary<string, SyntaxTree>? _appTrees;

    private IReadOnlyList<string> _walked = [];

    /// <summary>The trees of the walked files the project's compilations do not hold, with the one compilation
    /// that binds them: see <see cref="SetWalkedFiles"/>.</summary>
    private Dictionary<string, (Compilation Compilation, SyntaxTree Tree)>? _walkedTrees;

    /// <summary>
    /// Every file the build is about to compile. The SDK hands eqc its libraries' sources beside the app's
    /// directory, and the app's compilation reads those libraries as assemblies, so it holds none of those
    /// files. They are bound together, in one compilation that is the app's with all of them beside its own
    /// files: one made for each file, at each question, was 2,587 compilations for an app of eight files, and
    /// in none of them was a class the library keeps internal in another of its files (#2729). It is made when
    /// the first of them is asked for, so a save that compiles none of them reads none.
    /// </summary>
    internal void SetWalkedFiles(IReadOnlyList<string> files)
    {
        _walked = files;
        _walkedTrees = null;
    }

    /// <summary>
    /// The tree the build's compilations hold for the file at <paramref name="path"/>, and the compilation
    /// that holds it: the app's, the one of the referenced project the file belongs to, or the one the
    /// libraries' files are bound in. Null for a file none holds, and for a host with no project compilation.
    /// </summary>
    private (Compilation Compilation, SyntaxTree Tree)? Held(string? path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        return ProjectTree(path) ?? WalkedTree(path);
    }

    /// <summary>The tree of a file of the project, the app's own or one of a project it references.</summary>
    private (Compilation Compilation, SyntaxTree Tree)? ProjectTree(string path)
    {
        if (_projectCompilation is null) return null;
        if (_appTrees is null)
        {
            _appTrees = new(StringComparer.OrdinalIgnoreCase);
            foreach (var tree in _projectCompilation.SyntaxTrees)
                if (!string.IsNullOrEmpty(tree.FilePath)) _appTrees.TryAdd(FullPath(tree.FilePath), tree);
        }
        return _appTrees.TryGetValue(FullPath(path), out var own) ? (_projectCompilation, own) : ReferencedTree(path);
    }

    /// <summary>The tree of a file the build walks and the project does not hold.</summary>
    private (Compilation Compilation, SyntaxTree Tree)? WalkedTree(string path)
    {
        if (_projectCompilation is null || _walked.Count == 0) return null;
        if (_walkedTrees is null)
        {
            var trees = ProjectCompilationHelper.ParseSources(_walked.Where(file => ProjectTree(file) is null), JoinOptions);
            var compilation = WithoutTheAssembliesOfItsSource(_projectCompilation.AddSyntaxTrees(trees));
            _walkedTrees = trees.ToDictionary(tree => FullPath(tree.FilePath), tree => (compilation, tree), StringComparer.Ordinal);
        }
        return _walkedTrees.TryGetValue(FullPath(path), out var found) ? found : null;
    }

    /// <summary>
    /// <paramref name="compilation"/> with every assembly whose public types its own files declare kept out of a
    /// name's sight, behind an extern alias no file writes. The app's compilation references the libraries it is
    /// handed the sources of, and beside those sources each of their types is there twice. C# takes the source's
    /// where a file NAMES a type, and an extension method is called with none: <c>step.Of()</c> found the source's
    /// and the assembly's, was bound to neither, and was written as a method of the number. The reference itself stays:
    /// it is what says that a file is one of a library's own, whose unbound calls are not the app's to answer for.
    /// </summary>
    private static Compilation WithoutTheAssembliesOfItsSource(Compilation compilation) =>
        compilation.WithReferences(compilation.References.Select(reference =>
            compilation.GetAssemblyOrModuleSymbol(reference) is IAssemblySymbol library
            && PublicTypes(library.GlobalNamespace).All(type =>
                compilation.Assembly.GetTypeByMetadataName(NamedSourceTypes.ClrName(type)) is not null)
                ? reference.WithAliases(["the_assembly_of_this_source"])
                : reference));

    /// <summary>The public types a namespace and those inside it declare, one at a time: the first that a source does
    /// not declare says the assembly is not that source's.</summary>
    private static IEnumerable<INamedTypeSymbol> PublicTypes(INamespaceSymbol space) =>
        space.GetTypeMembers().Where(type => type.DeclaredAccessibility == Accessibility.Public)
            .Concat(space.GetNamespaceMembers().SelectMany(PublicTypes));

    /// <summary>
    /// The tree of the file at <paramref name="path"/> with the text <paramref name="source"/>: the one the
    /// build's compilation holds, where it holds that text under that very path, which is the name a
    /// diagnostic and a source map say, and a tree of its own otherwise: an editor's buffer, a file the
    /// build does not hold, or a host with no project compilation.
    /// <para>
    /// The build's own tree is what lets every module of a build be bound in ONE compilation. A tree parsed
    /// again takes the place of the one the compilation holds, and a compilation with a tree replaced is
    /// another one, whose symbols and answers begin empty: each module of a build bound again every body the
    /// modules before it had bound, and 310 of them took ten seconds where one compilation takes two (#2729).
    /// </para>
    /// </summary>
    internal SyntaxTree TreeOf(string? path, string source) =>
        Held(path) is { Tree: var held } && held.FilePath == path && held.GetText().ToString() == source
            ? held
            : CSharpSyntaxTree.ParseText(source, OptionsFor(path), path: path ?? "");

    /// <summary>
    /// How many compilations this provider had to make for ONE tree, which the build does not hold as it is, one
    /// a question: none in a build whose files are read as its compilations read them. The one the libraries'
    /// files share (<see cref="SetWalkedFiles"/>) is the build's, and no file's own. A count and never a time, so
    /// a test holds a build to it on any machine (#2729).
    /// </summary>
    internal int CompilationsMade { get; private set; }

    /// <summary>The compilation <paramref name="tree"/> is bound in: the build's own where it holds that very
    /// tree, and otherwise one made for it, with the tree in the place of the file's own.</summary>
    private Compilation CompilationWith(SyntaxTree tree)
    {
        var held = Held(tree.FilePath);
        if (held is { } own && ReferenceEquals(own.Tree, tree)) return own.Compilation;

        CompilationsMade++;
        // Replaced and never added beside it: the definitions a module is written from hold nodes of THIS tree,
        // which a model of the other one does not know ("Syntax node is not within syntax tree"). A file of a
        // project the app references is replaced in that project's own compilation.
        if (held is { } other) return other.Compilation.ReplaceSyntaxTree(other.Tree, tree);
        if (_projectCompilation is not null) return _projectCompilation.AddSyntaxTrees(tree);

        // No project compilation: the file alone. Nullable enabled, as ProjectCompilationHelper says: disabled
        // annotations turn `Action?` into Nullable<Action> and silently break overload binding.
        return CSharpCompilation.Create(
            "eQuantic.UI.DynamicAssembly",
            [tree],
            _references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));
    }

    private (Compilation Compilation, SyntaxTree Tree)? ReferencedTree(string? path)
    {
        if (_projectCompilation is null || string.IsNullOrEmpty(path)) return null;
        if (_referencedTrees is null)
        {
            _referencedTrees = new(StringComparer.OrdinalIgnoreCase);
            foreach (var compilation in _projectCompilation.ReferencedCompilations())
                foreach (var tree in compilation.SyntaxTrees)
                    if (!string.IsNullOrEmpty(tree.FilePath))
                        _referencedTrees.TryAdd(FullPath(tree.FilePath), (compilation, tree));
        }
        return _referencedTrees.TryGetValue(FullPath(path), out var found) ? found : null;
    }

    private static string FullPath(string path)
    {
        try { return Path.GetFullPath(path); }
        catch { return path; }
    }

    /// <summary>
    /// Clears the project compilation, reverting to minimal compilation mode.
    /// </summary>
    public void ClearProjectCompilation()
    {
        _projectCompilation = null;
        _referencedTrees = null;
        _appTrees = null;
        _walkedTrees = null;
    }

    /// <summary>
    /// Whether a host handed over the project's real compilation. With it, models are
    /// AUTHORITATIVE (unbindable calls are build errors); without it, the minimal compilation
    /// resolves almost nothing by construction, and name heuristics stay legal.
    /// </summary>
    public bool HasProjectCompilation => _projectCompilation != null;

    /// <summary>The compilation a host handed over, the one every file's model replaces its own tree
    /// in; null for a host that handed none.</summary>
    internal Compilation? ProjectCompilation => _projectCompilation;

    /// <summary>
    /// Parse options for a tree that must JOIN the model this provider serves. Roslyn refuses a
    /// compilation whose trees mix language versions, so when a project compilation exists, eqc's
    /// own tree adopts ITS version (the SDK builds the whole compilation at Preview already —
    /// see <see cref="ParseDefaults"/> — so nothing is lost there); standalone, Preview stands.
    /// </summary>
    public CSharpParseOptions JoinOptions =>
        _projectCompilation?.SyntaxTrees.FirstOrDefault()?.Options as CSharpParseOptions
            ?? ParseDefaults.Options;

    /// <summary>
    /// The options the file at <paramref name="path"/> is parsed with: those of the tree it replaces in
    /// the compilation, the app's or a referenced project's, and <see cref="JoinOptions"/> for a file
    /// neither holds. A project's symbols are its own, so a file of a library under
    /// <c>#if NET8_0_OR_GREATER</c> takes the branch its project built, not the app's (#828).
    /// </summary>
    public CSharpParseOptions OptionsFor(string? path) =>
        Held(path)?.Tree.Options as CSharpParseOptions ?? JoinOptions;

    /// <summary>
    /// The BCL, and — when the host happens to have them loaded — the framework assemblies a
    /// snippet might mention.
    /// <para>
    /// This used to <c>Assembly.Load</c> a framework assembly by name in the array initializer,
    /// OUTSIDE the try below. That worked only because the compiler referenced it, so the file sat
    /// beside eqc; the day it did not, the load threw where nothing caught it and eqc aborted with
    /// no message a developer could act on. A name-based load is a guess, and a guess must not be
    /// able to kill the process.
    /// </para>
    /// <para>
    /// The real reference set arrives from OUTSIDE, as <c>--refs</c> written by the SDK from
    /// <c>@(ReferencePathWithRefAssemblies)</c> — the compiler READS user code, it does not build
    /// against it. What remains here serves standalone <c>CompileSource</c> (the playground's mode),
    /// where the source text is the user's whole universe.
    /// </para>
    /// </summary>
    private void LoadStandardReferences()
    {
        var assemblies = new List<Assembly>
        {
            typeof(object).Assembly,     // System.Private.CoreLib
            typeof(Console).Assembly,    // System.Console
            typeof(Enumerable).Assembly, // System.Linq
            typeof(List<>).Assembly,     // System.Collections
        };

        foreach (var name in new[] { "System.Runtime", "eQuantic.UI.Web" })
        {
            if (TryLoad(name) is { } loaded) assemblies.Add(loaded);
        }

        foreach (var assembly in assemblies)
        {
            try
            {
                if (!string.IsNullOrEmpty(assembly.Location))
                {
                    _references.Add(MetadataReference.CreateFromFile(assembly.Location));
                }
            }
            catch
            {
                // Ignore assemblies that can't be loaded
            }
        }
    }

    /// <summary>The assembly under that name, or null when this host does not have it. Never throws:
    /// an optional reference that is absent is a smaller compilation, not a dead process.</summary>
    private static Assembly? TryLoad(string name)
    {
        try { return Assembly.Load(name); }
        catch (FileNotFoundException) { return null; }
        catch (FileLoadException) { return null; }
        catch (BadImageFormatException) { return null; }
        // A malformed or empty name is ArgumentException (ArgumentNullException derives from it).
        // The names here are literals, so this is belt-and-braces — but the summary promises
        // "never throws", and a promise the code does not keep is worse than no promise.
        catch (ArgumentException) { return null; }
    }

    public SemanticModel GetSemanticModel(string sourceCode)
    {
        var tree = CSharpSyntaxTree.ParseText(sourceCode, ParseDefaults.Options);
        return GetSemanticModel(tree);
    }

    /// <summary>
    /// The semantic model of <paramref name="tree"/>, from the build's compilation, the app's or the one of the
    /// referenced project its file belongs to, when a host handed one over, and otherwise from a minimal
    /// compilation of that file alone.
    /// </summary>
    public SemanticModel GetSemanticModel(SyntaxTree tree) => CompilationWith(tree).GetSemanticModel(tree);

    /// <summary>
    /// What the C# LANGUAGE says about this file — the CS#### errors, before eqc translates a
    /// single node. eqc already holds the compilation it needs to answer this; it simply never
    /// asked, so a file with a syntax error was parsed leniently by Roslyn and transpiled anyway,
    /// emitting a component built from a half-understood tree.
    ///
    /// This REPORTS, it does not gate: in an SDK build csc is the authority on C# and runs right
    /// after, and eqc's own compilation can legitimately be poorer than csc's (source generators
    /// contribute types eqc never sees), so failing the build here would reject code that
    /// compiles. A host with no csc of its own — the playground — is the one that must gate,
    /// because there nothing else ever will.
    /// </summary>
    public IReadOnlyList<Diagnostic> GetLanguageDiagnostics(SyntaxTree tree) =>
        GetSemanticModel(tree)
            .GetDiagnostics()
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .ToArray();
}
