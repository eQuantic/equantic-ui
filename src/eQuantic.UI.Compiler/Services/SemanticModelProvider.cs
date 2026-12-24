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
    }

    /// <summary>
    /// Every tree of the projects the app references as compilations, by its file, with the
    /// compilation that holds it; built when a file is first asked for that the app's compilation
    /// does not hold. A file of a referenced project is bound in ITS project's compilation, with
    /// that project's own global usings and internal types (#624).
    /// </summary>
    private Dictionary<string, (Compilation Compilation, SyntaxTree Tree)>? _referencedTrees;

    /// <summary>The app's trees by their full paths, built once, for <see cref="OptionsFor"/>.</summary>
    private Dictionary<string, SyntaxTree>? _appTrees;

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
    public CSharpParseOptions OptionsFor(string? path)
    {
        if (string.IsNullOrEmpty(path) || _projectCompilation is null) return JoinOptions;
        if (_appTrees is null)
        {
            _appTrees = new(StringComparer.OrdinalIgnoreCase);
            foreach (var tree in _projectCompilation.SyntaxTrees)
                if (!string.IsNullOrEmpty(tree.FilePath)) _appTrees.TryAdd(FullPath(tree.FilePath), tree);
        }
        return (_appTrees.TryGetValue(FullPath(path), out var own) ? own.Options
                : ReferencedTree(path)?.Tree.Options) as CSharpParseOptions
            ?? JoinOptions;
    }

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
    /// Gets a semantic model for the given syntax tree.
    /// If a project compilation is set, uses that (includes all project types).
    /// Otherwise, creates a minimal compilation (isolated file only).
    /// </summary>
    public SemanticModel GetSemanticModel(SyntaxTree tree)
    {
        // If we have a project compilation, try to find the tree in it
        if (_projectCompilation != null)
        {
            // Find the matching syntax tree in the project compilation
            var projectTree = _projectCompilation.SyntaxTrees
                .FirstOrDefault(t => AreSameFile(t.FilePath, tree.FilePath));

            if (projectTree != null)
            {
                // Found existing tree in project. We must REPLACE it with our new tree
                // because the ComponentDefinition holds nodes from the 'tree' instance.
                // If we used projectTree's model, we'd get "Syntax node not within syntax tree".
                return WithTree(_projectCompilation, projectTree, tree).GetSemanticModel(tree);
            }

            // A file of a project the app references is replaced in that project's own compilation.
            if (ReferencedTree(tree.FilePath) is { } referenced)
                return WithTree(referenced.Compilation, referenced.Tree, tree).GetSemanticModel(tree);

            // If tree not found in project compilation, add it
            var updatedCompilation = _projectCompilation.AddSyntaxTrees(tree);
            return updatedCompilation.GetSemanticModel(tree);
        }

        // Fallback: Create minimal compilation (old behavior). Nullable enabled — see
        // ProjectCompilationHelper: disabled annotations turn `Action?` into Nullable<Action> and
        // silently break overload binding.
        var compilation = CSharpCompilation.Create(
            "eQuantic.UI.DynamicAssembly",
            new[] { tree },
            _references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));

        return compilation.GetSemanticModel(tree);
    }

    /// <summary><paramref name="project"/> with <paramref name="tree"/> in place of its own parse of the same file. While
    /// the text is the same it declares what the project does, and what is read of a whole project is read once.</summary>
    private static Compilation WithTree(Compilation project, SyntaxTree own, SyntaxTree tree)
    {
        var updated = project.ReplaceSyntaxTree(own, tree);
        if (!ReferenceEquals(updated, project) && own.GetText().ContentEquals(tree.GetText())) ServerContract.AnswerFrom(updated, project);
        return updated;
    }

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
    public IReadOnlyList<Diagnostic> GetLanguageDiagnostics(SyntaxTree tree)
    {
        var compilation = _projectCompilation is null
            ? CSharpCompilation.Create(
                "eQuantic.UI.DynamicAssembly",
                new[] { tree },
                _references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
                    nullableContextOptions: NullableContextOptions.Enable))
            : _projectCompilation.SyntaxTrees.FirstOrDefault(t => AreSameFile(t.FilePath, tree.FilePath)) is { } existing
                ? _projectCompilation.ReplaceSyntaxTree(existing, tree)
                : ReferencedTree(tree.FilePath) is { } referenced
                    ? referenced.Compilation.ReplaceSyntaxTree(referenced.Tree, tree)
                    : _projectCompilation.AddSyntaxTrees(tree);

        return compilation.GetSemanticModel(tree)
            .GetDiagnostics()
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .ToArray();
    }

    /// <summary>
    /// Compares two file paths to see if they reference the same file.
    /// Handles relative vs absolute paths, different separators, etc.
    /// </summary>
    private bool AreSameFile(string? path1, string? path2)
    {
        if (string.IsNullOrEmpty(path1) || string.IsNullOrEmpty(path2))
            return false;

        try
        {
            var fullPath1 = Path.GetFullPath(path1);
            var fullPath2 = Path.GetFullPath(path2);
            return string.Equals(fullPath1, fullPath2, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            // If Path.GetFullPath fails, fall back to string comparison
            return string.Equals(path1, path2, StringComparison.OrdinalIgnoreCase);
        }
    }
}
