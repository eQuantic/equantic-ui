using eQuantic.UI.Compiler;
using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Design;

/// <summary>
/// The modules the script of a file holds, followed as a build of the app follows them (<see cref="AppBuild"/>): from the file's
/// components through each name a module imports, to the one type the import means and no other of the file that declares it (#3308).
/// What nothing reaches runs on the server, so what the build would refuse of it is not said.
/// <para>
/// A type's file is compiled once and kept by the build's own rule: an edit of what no other file reads (<see cref="QuietEdit"/>)
/// leaves what read none of its file, and one of a declaration leaves nothing, since it may change what any file's code means.
/// </para>
/// </summary>
internal sealed class ReachedModules(ComponentCompiler compiler)
{
    private readonly Dictionary<string, FileCompile> _files = new(StringComparer.Ordinal);
    private readonly Dictionary<ReferencedType, FileCompile> _types = [];

    /// <summary>One compiled type.</summary>
    /// <param name="Result">Its module, or what the build refuses of it.</param>
    /// <param name="File">The file it was compiled from.</param>
    /// <param name="Project">The project the app references that declares it, or null for the app's own.</param>
    private sealed record Module(CompilationResult Result, string File, ReferencedProject? Project)
    {
        /// <summary>What makes two claims of its name one type.</summary>
        public string Identity => $"{Project?.AssemblyName}:{Result.Identity}";
    }

    /// <summary>Forgets every compile: another app is opened.</summary>
    public void Clear()
    {
        _files.Clear();
        _types.Clear();
    }

    /// <summary>Forgets each compile <paramref name="edits"/>, which made <paramref name="app"/> what it is, may have changed.</summary>
    public void Follow(IReadOnlyList<SourceEdit> edits, HandedSources app)
    {
        if (edits.Any(edit => edit is not { Before: { } before, After: { } after } || !QuietEdit.Is(before, after, app)))
        {
            Clear();
            return;
        }
        var changed = edits.Select(edit => Path.GetFullPath(edit.After!.FilePath)).ToHashSet(StringComparer.Ordinal);
        foreach (var (file, compiled) in _files)
            if (compiled.Read.Overlaps(changed)) _files.Remove(file);
        foreach (var (type, compiled) in _types)
            if (compiled.Read.Overlaps(changed)) _types.Remove(type);
    }

    /// <summary>
    /// What the types of the file at <paramref name="path"/>, whose <paramref name="text"/> is as it is now, reach in
    /// <paramref name="app"/>: the modules, each after those it imports, the one of them to mount, or null for a file that declares none
    /// the browser can hold, and what the build refuses among them, each naming its file.
    /// </summary>
    public (IReadOnlyList<CompilationResult> Modules, CompilationResult? Mounted, IReadOnlyList<CompilationError> Refused) From(
        string path, string text, HandedSources app)
    {
        var modules = new List<CompilationResult>();
        var refused = new List<CompilationError>();
        var twins = new EmittedTwins();
        var seen = new HashSet<Module>(ReferenceEqualityComparer.Instance);
        var mistakes = new HashSet<string>(StringComparer.Ordinal);
        var files = new Dictionary<string, IReadOnlyList<Module>>(StringComparer.Ordinal);
        var types = new Dictionary<ReferencedType, IReadOnlyList<Module>>();
        // A build writes a module of each type of the app's files, and one of a project's only where it is reached, alone.
        var holder = app.ProjectThatHolds(path);
        var own = (holder is null ? compiler.CompileSource(text, path) : compiler.CompileEach(text, path)).Select(result => new Module(result, path, holder)).ToList();

        // A page, a component and a layout are what a build starts from. A file that holds none is shown for the types it has, and one the
        // browser cannot hold is the server's, which no build refuses.
        var roots = own.Where(module => module.Result.IsPage || module.Result.IsComponent).ToList();
        if (roots.Count == 0) roots = own.Where(module => module.Result.Success).ToList();
        // One FILE yields one module per TYPE, so a page beside a record comes back as several. The one to mount is the page, then the
        // last class that extends something, never simply the first, which is how a page declaring `record Row` mounted `Row` and
        // reported ".mount is not a function" while the page itself never loaded.
        var written = roots.Where(module => module.Result.TypeScript.Length > 0).ToList();
        var mounted = written.FirstOrDefault(module => module.Result.IsPage)
            ?? written.LastOrDefault(module => module.Result.TypeScript.Contains(" extends ", StringComparison.Ordinal))
            ?? written.LastOrDefault();
        foreach (var root in roots.Where(root => root != mounted)) Take(root);
        if (mounted is not null) Take(mounted);
        return (modules, mounted?.Result, refused);

        void Take(Module module)
        {
            if (!seen.Add(module)) return;
            var result = module.Result;
            foreach (var error in result.Errors)
                if (!result.Success && (error.Mistake is not { } mistake || mistakes.Add(mistake)))
                    refused.Add(error.SourcePath.Length > 0 ? error : Refusal(error.Code, error.Message, module.File, error.Line, error.Column));
            if (!result.Success || result.TypeScript.Length == 0) return;

            // Two types of one name are one module, and the page would get the other one's: a build refuses them.
            var claim = twins.Claim(result.ComponentName, module.Identity, module.File, result.TypeScript, file => Path.GetFileName(file), out var message);
            if (claim == TwinClaim.Collision)
                refused.Add(Refusal("EQ1005", message!, module.File));
            if (claim != TwinClaim.Fresh) return;

            foreach (var name in SiblingImports.Of(result.TypeScript))
            {
                var meant = Named(module, name).ToList();
                if (meant.Count == 0)
                    refused.Add(Refusal("EQD002", $"'{result.ComponentName}' uses '{name}', and no file the editor reads declares it.", path));
                foreach (var next in meant) Take(next);
            }
            modules.Add(result);
        }

        // By name, as a module of the app's imports one. A library's says which of its names are the app's.
        IEnumerable<Module> Named(Module from, string name) =>
            (from.Project is null || from.Result.TypesOfTheApp.Contains(name) ? OfTheApp(name) : [])
            .Concat(from.Result.ReferencedTypes.Where(type => type.Name == name).SelectMany(OfAProject));

        // Asked of the COMPILATION, not of the filesystem: a file may declare a type called something else, and a source generator's
        // output lives under obj/. A static class of functions is a module a function, and a nested type is one of its own: the
        // file is the outer type's, and each of them where its halves are in several.
        IEnumerable<Module> OfTheApp(string name)
        {
            var declared = app.Compilation.GetSymbolsWithName(ModuleNames.OutermostType(name), SymbolFilter.Type).Where(type => type.ContainingType is null)
                .SelectMany(type => type.DeclaringSyntaxReferences).Select(declaration => declaration.SyntaxTree).Distinct()
                .Where(tree => !app.PackFiles.Contains(tree.FilePath)).ToList();
            var among = declared.SelectMany(tree => HandedSources.SamePath(tree.FilePath, path) || Unread(tree, name, null) is not { } unread ? In(tree) : [unread]);
            // The file being shown is as its text is now, never as the file on the disk is.
            return (declared.Any(tree => HandedSources.SamePath(tree.FilePath, path)) ? among : own.Where(module => module.Project is null).Concat(among))
                .Where(module => module.Result.ComponentName == name);
        }

        IReadOnlyList<Module> In(SyntaxTree tree)
        {
            if (HandedSources.SamePath(tree.FilePath, path)) return own;
            var file = Path.GetFullPath(tree.FilePath);
            if (files.TryGetValue(file, out var known)) return known;
            if (!_files.TryGetValue(file, out var compiled))
            {
                compiled = compiler.CompileRecorded(tree.FilePath, tree.GetText().ToString());
                if (compiled.Succeeded) _files[file] = compiled;
            }
            return files[file] = compiled.Results.Select(result => new Module(result, tree.FilePath, null)).ToList();
        }

        IReadOnlyList<Module> OfAProject(ReferencedType type)
        {
            if (HandedSources.SamePath(type.File, path)) return own.Where(module => module.Result.ComponentName == type.Name && module.Result.Identity == type.Identity).ToList();
            if (types.TryGetValue(type, out var known)) return known;
            // The one that compiles the file: a project's folder may hold another project's.
            var (project, tree) = app.Projects.Select(each => (each.Key, each.Value.SyntaxTrees.FirstOrDefault(tree => tree.FilePath == type.File))).FirstOrDefault(each => each.Item2 is not null);
            if (tree is null) return [];
            if (Unread(tree, type.Name, project) is { } unread) return types[type] = [unread];
            if (!_types.TryGetValue(type, out var compiled))
            {
                // What a package's component draws is its author's, as what the framework's draws is: it carries no origin, so a click on it
                // chooses what the app made. A project of the solution is the developer's own, and its nodes say their file.
                compiler.DesignMode = !HandedSources.IsAPackage(project);
                try
                {
                    compiled = compiler.CompileTypeRecorded(type, tree.GetText().ToString());
                }
                finally
                {
                    compiler.DesignMode = true;
                }
                if (compiled.Succeeded) _types[type] = compiled;
            }
            return types[type] = compiled.Results.Select(result => new Module(result, type.File, project)).ToList();
        }

        // One C# cannot read, as a file is while it is typed in, is the module it says it is and is told where it stops. No compiler was made for the tree of it.
        static Module? Unread(SyntaxTree tree, string name, ReferencedProject? project)
        {
            var errors = tree.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).Select(diagnostic =>
            {
                var at = diagnostic.Location.GetLineSpan().StartLinePosition;
                return Refusal(diagnostic.Id, diagnostic.GetMessage(), tree.FilePath, at.Line + 1, at.Character + 1, $"{tree.FilePath}({at}){diagnostic.Id}");
            }).ToList();
            return errors.Count == 0 ? null : new Module(new CompilationResult { ComponentName = name, Success = false, Errors = errors }, tree.FilePath, project);
        }

        static CompilationError Refusal(string code, string message, string file, int line = 1, int column = 1, string? mistake = null) =>
            new() { Code = code, Message = message, SourcePath = file, Line = line, Column = column, Mistake = mistake };
    }
}
