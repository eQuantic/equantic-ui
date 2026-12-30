using eQuantic.UI.Compiler.Parser;
using eQuantic.UI.Compiler.CodeGen;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Models;
using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler;

/// <summary>
/// Main compiler class that orchestrates parsing, analysis, and code generation
/// </summary>
public class ComponentCompiler
{
    private readonly ComponentParser _parser;
    private readonly TypeScriptEmitter _tsEmitter;
    private readonly SemanticModelProvider _semanticModelProvider;
    /// <summary>The per-app scan, when the build has one — every emission path asks it which app
    /// types became modules, the record path included.</summary>
    private ComponentDependencyResolver? _dependencyResolver;

    /// <summary>What the projects the app references declare, when the build has any: the layer a
    /// module's imports are judged by beside the app's own scan (#624).</summary>
    private ReferencedModules? _referencedModules;
    private readonly SourceMapGenerator _sourceMapGenerator;

    /// <summary>
    /// The C#→TS map for whatever the emitter just produced. One seam for every module kind: the
    /// plain-class and static-helper branches used to RETURN before the component path's map
    /// generation ran, so an app's helpers (its frame, its data shapers) shipped mapless —
    /// the error overlay could walk a page's frame back to C# and stopped dead on a helper's.
    /// </summary>
    private void AttachSourceMap(CompilationResult result, Models.ComponentDefinition component)
    {
        if (SourceMaps == SourceMapMode.None) return;
        var mappings = _tsEmitter.GetLastMappings();
        if (mappings.Count == 0) return;
        // Every file the module was written from, each named by the project's own layout rather
        // than the build machine's, and carrying its C# only where a developer is debugging: the
        // component's file, and the interface's whose default a class takes (#490).
        var carriesTheCSharp = SourceMaps == SourceMapMode.Full;
        result.SourceMap = _sourceMapGenerator.Generate($"{component.Name}.ts", mappings,
            tree => new SourceMapSource(SourceName(tree.FilePath), carriesTheCSharp ? tree.GetText().ToString() : null),
            MapSourceRoot());
    }

    /// <summary>What each module's source map carries. The SDK passes Full in Debug and None
    /// everywhere else (<c>EqSourceMaps</c>); a direct CLI run keeps Full.</summary>
    public SourceMapMode SourceMaps { get; set; } = SourceMapMode.Full;

    /// <summary>The directory a map's <c>sources</c> are named relative to: the project's. Unset,
    /// a source is named by its file name alone, never by an absolute path.</summary>
    public string? SourceRoot { get; set; }

    /// <summary>Where the maps are written. A map's sources resolve relative to the map itself, so
    /// its <c>sourceRoot</c> is the way from here back to <see cref="SourceRoot"/>, and a debugger
    /// shows <c>Screens/FormScreen.cs</c> rather than the intermediate folder the map sat in.</summary>
    public string? SourceMapDirectory { get; set; }

    /// <summary>
    /// The runtime's manifest, when the build was handed one (<c>--runtime-modules</c>, #2196): each name the runtime
    /// provides is imported from the module of the runtime's set that exports it, and a twin the manifest lacks is a
    /// build error (EQ0003). Null imports every such name from <c>@equantic/runtime</c>, which is how the SDK's own
    /// library is written, since it is what the manifest is built from.
    /// </summary>
    public RuntimeModules? RuntimeModules { get; set; }

    /// <summary>
    /// What a browser can do, by the interface a component asks for it by (#2340): the class eqc writes into each place that
    /// resolves one. The manifest's, unless a host says otherwise: the SDK's own library is written with no manifest, since
    /// it is what the manifest is built from, and hands the list the manifest is written with.
    /// </summary>
    public IReadOnlyDictionary<string, string> Capabilities
    {
        get => _capabilities ?? RuntimeModules?.Capabilities ?? NoCapabilities;
        set => _capabilities = value;
    }

    private IReadOnlyDictionary<string, string>? _capabilities;

    private static readonly IReadOnlyDictionary<string, string> NoCapabilities = new Dictionary<string, string>();

    private string MapSourceRoot() =>
        SourceRoot is { Length: > 0 } root && SourceMapDirectory is { Length: > 0 } maps
            ? Path.GetRelativePath(maps, root).Replace('\\', '/').TrimEnd('/') + "/"
            : "";

    private string SourceName(string sourcePath)
    {
        if (string.IsNullOrEmpty(sourcePath) || !Path.IsPathRooted(sourcePath)) return sourcePath.Replace('\\', '/');
        // A file outside the project (a package's sources in the NuGet cache) would climb out with
        // `../`, naming the machine's layout after all: it is named by its file name instead.
        var relative = SourceRoot is { Length: > 0 } root ? Path.GetRelativePath(root, sourcePath) : null;
        var name = relative is null || relative.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relative)
            ? Path.GetFileName(sourcePath)
            : relative;
        return name.Replace('\\', '/');
    }

    /// <summary>Track L D3: one used resource class, aggregated across every compiled file —
    /// its catalog id, where its Designer lives (the .resx sits beside it), and every key the
    /// reachable tree actually reads (unused keys never ship).</summary>
    public sealed record AggregatedResource(string Id, string DesignerPath)
    {
        public SortedSet<string> Keys { get; } = new(StringComparer.Ordinal);
    }

    private readonly Dictionary<string, AggregatedResource> _resourceUses = new(StringComparer.Ordinal);

    /// <summary>
    /// Transpilation diagnostics → build errors/warnings, for EVERY emit path. The record,
    /// plain-class and static-helper branches each RETURN before the component path's tail, and all
    /// three used to return without draining diagnostics — an EQ error raised while emitting a
    /// record or a static helper never reached <see cref="CompilationResult.Errors"/>, so the build
    /// SUCCEEDED around it. Same disease, third organ: source maps and resource uses had already
    /// been fixed for these branches (see <see cref="CollectResourceUses"/>), and the rule stands —
    /// anything that must happen for every compiled file belongs in a method the branches call.
    /// </summary>
    private static void CollectDiagnostics(CompilationResult result, ComponentDefinition component,
        IEnumerable<ConversionDiagnostic> diagnostics)
    {
        foreach (var diagnostic in diagnostics)
        {
            var entry = new CompilationError
            {
                Message = diagnostic.Message,
                Code = diagnostic.Code,
                SourcePath = diagnostic.Path is { } path && path != component.SyntaxTree?.FilePath ? path : component.SourcePath,
                Line = diagnostic.Line,
                Column = diagnostic.Column,
            };
            if (diagnostic.Severity == ConversionSeverity.Error)
                result.Errors.Add(entry);
            else
                result.Warnings.Add(entry);
        }

        if (result.Errors.Count > 0)
            result.Success = false;
    }

    /// <summary>The resource strings the file in <see cref="CompileRecorded"/> reads, as its compile
    /// hands them over; null outside it.</summary>
    private List<Services.ResourceUse>? _usesSeen;

    /// <summary>
    /// Track L D3: aggregate the rewritten resx reads — catalogs are emitted from exactly this set,
    /// so call sites and catalogs cannot disagree.
    /// <para>
    /// Every emit path drains through HERE, and that is the whole point of the method existing. The
    /// record, plain-class and static-helper branches each RETURN before the component path's tail,
    /// so while this was a loop down there, a string read from a static helper or a data record was
    /// rewritten to a catalog lookup at the call site and then left out of the catalog: the server
    /// rendered it correctly and the browser could not switch it. The identical mistake had already
    /// been made with source maps on the same three branches (see <see cref="AttachSourceMap"/>) —
    /// anything that must happen for EVERY compiled file belongs in a method the branches call, not
    /// in the tail one of them reaches.
    /// </para>
    /// </summary>
    private void CollectResourceUses(IEnumerable<Services.ResourceUse> uses, CompilationResult? result = null)
    {
        foreach (var use in uses)
        {
            // The module's own reads too (#1782): a page ships the strings its modules read, and a
            // catalogue the strings the modules the browser reaches read.
            result?.StringKeys.Add($"{use.Id}/{use.Key}");
            _usesSeen?.Add(use);
            if (!_resourceUses.TryGetValue(use.Id, out var aggregated))
                _resourceUses.Add(use.Id, aggregated = new AggregatedResource(use.Id, use.DesignerPath));
            aggregated.Keys.Add(use.Key);
        }
    }

    /// <summary>Every resource class the compiled tree read, with the keys it read — the CLI
    /// drains this into wwwroot/_equantic/strings/{culture}.json after the last file.</summary>
    public IReadOnlyCollection<AggregatedResource> ResourceUses => _resourceUses.Values;

    public ComponentCompiler()
    {
        // The provider must exist BEFORE the parser receives it — the old order handed the parser a
        // null provider, silently disabling every semantic-model path in parsing (base-type walks,
        // runtime-provided type discovery) and leaving only the syntactic heuristics.
        _semanticModelProvider = new SemanticModelProvider();
        _parser = new ComponentParser();
        _parser.SetSemanticModelProvider(_semanticModelProvider);
        _tsEmitter = new TypeScriptEmitter();
        _sourceMapGenerator = new SourceMapGenerator();
    }

    /// <summary>
    /// Gets the style provider registry for manual provider registration.
    /// </summary>

    /// <summary>
    /// Sets the full project compilation to enable resolution of external types.
    /// When set, the compiler can resolve types defined in other files in the project.
    /// </summary>
    /// <param name="projectCompilation">The full Roslyn compilation of the project</param>
    public void SetProjectCompilation(Compilation projectCompilation)
    {
        _semanticModelProvider.SetProjectCompilation(projectCompilation);
    }

    /// <summary>How many compilations this compiler had to make for one file that no compilation of the build holds as it
    /// is: see <see cref="Services.SemanticModelProvider.CompilationsMade"/>.</summary>
    internal int CompilationsMade => _semanticModelProvider.CompilationsMade;

    /// <summary>
    /// Overrides the symbol regime the project compilation implies (see
    /// <see cref="ConversionContext.SymbolsAreAuthoritative"/>). By default a project compilation
    /// means AUTHORITATIVE — unbindable calls are EQ2006 build errors. The one host that must set
    /// this to <c>false</c> is the library-self-transpile pipeline: there the file being compiled
    /// is SOURCE while its dependencies resolve from the library's own dll, so cross-boundary
    /// calls (a source-typed argument into a dll-declared method) can never fully bind — the model
    /// is structurally incomplete, and "unbound" carries no signal.
    /// </summary>
    public bool? SymbolsAreAuthoritative { get; set; }

    /// <summary>
    /// Clears the project compilation, reverting to minimal compilation mode.
    /// </summary>
    public void ClearProjectCompilation()
    {
        _semanticModelProvider.ClearProjectCompilation();
    }

    /// <summary>
    /// Sets the dependency resolver for automatic component dependency detection
    /// </summary>
    public void SetDependencyResolver(ComponentDependencyResolver resolver)
    {
        _dependencyResolver = resolver;
        _tsEmitter.SetDependencyResolver(resolver);
        // The parser of a host with no project compilation reads the resolver's chains of bases, which
        // reach every file it scanned, so the two answer the plain-class rule alike (#423).
        _parser.SetChains(resolver.Chains);
    }

    /// <summary>
    /// Hands over what the projects the app references declare, so a type of one that a module names
    /// by symbol is imported as a sibling module, and the module says which it imported.
    /// </summary>
    internal void SetReferencedModules(ReferencedModules modules) => _referencedModules = modules;

    /// <summary>The catalogue ids of the build, decided once over the app and every project it
    /// references: see <see cref="ResourceCatalogIds"/>.</summary>
    internal void SetResourceIds(ResourceCatalogIds ids)
    {
        _resourceIds = ids;
        _tsEmitter.ResourceIds = ids;
    }

    private ResourceCatalogIds? _resourceIds;

    /// <summary>What the app registered in its container, which a resolution in the browser repeats:
    /// see <see cref="ServiceRegistrations"/> (#1335).</summary>
    internal void SetServiceRegistrations(ServiceRegistrations registrations)
    {
        _services = registrations;
        _tsEmitter.AppServices = registrations;
    }

    private ServiceRegistrations _services = ServiceRegistrations.None;

    /// <summary>
    /// Compile a single source file
    /// </summary>
    public IEnumerable<CompilationResult> CompileFile(string filePath)
    {
        var components = _parser.Parse(filePath);
        return CompileAll(components);
    }

    /// <summary>
    /// Compiles one file with what a later build needs to take it as it is (#1281): the files whose
    /// syntax its compile read, and the resource strings and classes it handed this compiler for the
    /// catalogs, which <see cref="Replay"/> hands over again for a file a build does not compile.
    /// </summary>
    internal Services.FileCompile CompileRecorded(string filePath) =>
        Recorded(filePath, () => CompileFile(filePath));

    /// <summary>
    /// Compiles ONE type of a referenced project (<see cref="CompileType"/>) with what a later build needs
    /// to take it as it is, as <see cref="CompileRecorded"/> does for a file: a save that changed the app's
    /// bodies alone leaves the module of a type of a project nobody touched exactly as it was.
    /// </summary>
    internal Services.FileCompile CompileTypeRecorded(ReferencedType type) =>
        Recorded(type.File, () => CompileType(type));

    private Services.FileCompile Recorded(string filePath, Func<IEnumerable<CompilationResult>> compile)
    {
        using var reads = Services.SourceReads.Begin();
        var uses = new List<Services.ResourceUse>();
        _usesSeen = uses;
        try
        {
            var results = compile().ToList();
            return new Services.FileCompile(Path.GetFullPath(filePath), results,
                reads.Files.Select(Path.GetFullPath).ToHashSet(StringComparer.Ordinal), uses);
        }
        finally
        {
            _usesSeen = null;
        }
    }

    /// <summary>What a file compiled by an earlier build handed the catalogs, handed over again, in the
    /// place a compile of it would have.</summary>
    internal void Replay(Services.FileCompile compiled) => CollectResourceUses(compiled.Uses);

    /// <summary>
    /// The module of ONE type of a referenced project, from a file that declares it, and of no other
    /// type of that file. The file is compiled for the type the browser code reached: a class beside
    /// it that reads a file is never compiled, so it reports nothing (#624). The type is found by
    /// what it is, its CLR name, since a file may hold another of its simple name in another
    /// namespace, which the page did not reach.
    /// </summary>
    internal IEnumerable<CompilationResult> CompileType(ReferencedType type) =>
        CompileAll(_parser.Parse(type.File).Where(component =>
            component.Name == type.Name
            && DeclarationOf(component) is { } declaration
            && ComponentParser.ClrIdentity(declaration) == type.Identity));

    /// <summary>The name a definition's twin is written under: its owners' twin names and its own.</summary>
    private static string TwinNameOf(ComponentDefinition component) =>
        !component.IsStaticFunction && DeclarationOf(component) is { } declaration
            ? CodeGen.TypeSyntaxExtensions.TwinTypeName(declaration)
            : component.Name;

    /// <summary>What a type's declaration is refused for as a whole, whichever of its members a page reaches.</summary>
    private static List<CompilationError> RefusedOfTheType(ComponentDefinition component, TypeDeclarationSyntax declaration, SemanticModel? model) =>
    [
        .. Services.OverloadedMethods.Check(declaration, component.SourcePath,
            isComponent: !component.IsRecordType && !component.IsPlainClass && !component.IsStaticHelper && !component.IsStaticFunction, model),
        .. Services.ServerMarksOnAccessors.Check(declaration, component.SourcePath, model),
        .. Services.ServerMarksOnEntryPoints.Check(declaration, component.SourcePath, model),
        .. Services.ServerContractsAnsweredElsewhere.Check(declaration, component.SourcePath, model),
    ];

    /// <summary>The same of a static class written as functions, asked once for the functions compiled one after the other,
    /// each error one mistake whichever of them the build tells it of.</summary>
    private IReadOnlyList<CompilationError> ErrorsOfTheClass(ComponentDefinition component, TypeDeclarationSyntax declaration, SemanticModel? model)
    {
        if (_classAsked is { } asked && asked.Class == declaration) return asked.Errors;
        var errors = RefusedOfTheType(component, declaration, model);
        foreach (var error in errors) error.Mistake ??= $"{error.Code} {error.SourcePath}({error.Line},{error.Column}): {error.Message}";
        _classAsked = (declaration, errors);
        return errors;
    }

    private (TypeDeclarationSyntax Class, IReadOnlyList<CompilationError> Errors)? _classAsked;

    /// <summary>What the type of a definition is: its CLR name, its namespaces and owners with it.</summary>
    private static string IdentityOf(ComponentDefinition component) =>
        DeclarationOf(component) is { } declaration ? ComponentParser.ClrIdentity(declaration) : component.Name;

    /// <summary>
    /// Why two types of one name in one file are refused (EQ1005, #1777): their twins are one file.
    /// </summary>
    private static CompilationError Duplicated(ComponentDefinition component, IReadOnlyList<string> identities)
    {
        var at = DeclarationOf(component)?.Identifier.GetLocation().GetLineSpan().StartLinePosition;
        return new CompilationError
        {
            Code = "EQ1005",
            SourcePath = component.SourcePath,
            Line = at is { } line ? line.Line + 1 : 0,
            Column = at is { } column ? column.Character + 1 : 0,
            Message = $"two types are named '{component.Name}' in this file: '{string.Join("' and '", identities)}'. "
                + "Their twins are ONE file, and the second would silently replace the first: the code that used "
                + "one would get the other's members. Namespaces do not separate them, because a twin is named "
                + "for its TYPE. Rename one of them.",
        };
    }

    /// <summary>
    /// Every parsed component through <see cref="Compile"/>, with one file-level check first: two types of the same name,
    /// in two namespaces of the file, whose modules are one file. The halves of a <c>partial</c> type are one type and one
    /// module (<see cref="CodeGen.Extensions.DividedTypeExtensions"/>), and two declarations of one type that are not
    /// <c>partial</c> are C#'s to refuse.
    /// </summary>
    private IEnumerable<CompilationResult> CompileAll(IEnumerable<ComponentDefinition> components)
    {
        var list = components.ToList();
        // By the name each twin is written under, which is what collides: a nested `Deck.Card` is
        // `Deck$Card` and meets no top-level `Card`.
        var duplicated = list.GroupBy(TwinNameOf, StringComparer.Ordinal)
            .Select(namesakes => (namesakes.Key, Types: namesakes.Select(IdentityOf).Distinct(StringComparer.Ordinal).ToList()))
            .Where(namesakes => namesakes.Types.Count > 1)
            .ToDictionary(namesakes => namesakes.Key, namesakes => namesakes.Types, StringComparer.Ordinal);

        foreach (var component in list)
        {
            var result = Compile(component);
            result.IsComponent = !component.IsRecordType && !component.IsPlainClass && !component.IsStaticHelper && !component.IsStaticFunction && !component.IsUnionType
                && !component.IsInterfaceTwin;
            result.DeclaredIn = DeclarationOf(component) is { } declaration
                ? [.. declaration.Halves(_semanticModelProvider.GetSemanticModel(declaration.SyntaxTree)).Select(half => half.SyntaxTree.FilePath).Distinct(StringComparer.Ordinal)]
                : [component.SourcePath];
            // Two functions of one name are two overloads, which the class's own checks refuse (EQ1007).
            if (!component.IsStaticFunction && duplicated.TryGetValue(TwinNameOf(component), out var namesakes))
            {
                result.Success = false;
                result.Errors.Add(Duplicated(component, namesakes));
            }

            // A [ServerAction] on an ABSTRACT component cannot be addressed, and the failure is
            // silent on both sides of the wire. ServerActionRegistry.ScanAssembly skips abstract
            // types and registers every action it finds — inherited ones included — under the
            // CONCRETE component's name, so the server serves `Tile/Load`. eqc emits the stub in
            // the module that declares it, which is the base's, so the client invokes
            // `CardBase/Load`. Nothing serves that id and the page gets "action not found".
            //
            // An alias would not fix it: the descriptor carries the component TYPE to invoke on,
            // and two children inheriting one action give the base's id two answers. Which owner an
            // inherited action has is a decision, not a patch, so eqc refuses the shape instead of
            // emitting a stub that resolves to nothing.
            if (component.IsAbstract && component.ServerActions.Count > 0)
            {
                var first = component.ServerActions[0].SyntaxNode as MethodDeclarationSyntax;
                var position = first?.Identifier.GetLocation().GetLineSpan().StartLinePosition ?? default;
                result.Success = false;
                result.Errors.Add(new CompilationError
                {
                    Code = "EQ2012",
                    SourcePath = first is not null && DeclarationOf(component) is { } holder ? holder.FileOf(first, component.SourcePath) : component.SourcePath,
                    Line = position.Line + 1,
                    Column = position.Character + 1,
                    Message = $"'{component.Name}' is abstract and carries "
                        + $"{component.ServerActions.Count} [ServerAction], marked on the method or on the one it overrides "
                        + $"({string.Join(", ", component.ServerActions.Select(a => a.MethodName))}). "
                        + "The server registers an action under the name of the CONCRETE component "
                        + "that carries it and skips abstract types, so a stub emitted here would "
                        + "invoke an id nothing serves. Declare the action on the concrete "
                        + "component instead.",
                });
            }

            // How long the browser waits for an action is the stub's to say (`invoke(…, { timeoutMs })`),
            // so a value the stub could not honour is refused here, where it is written, and not met as
            // a call abandoned at once or a request held open for an hour.
            foreach (var action in component.ServerActions.Where(a => a.TimeoutArgument is not null && !Honoured(a.TimeoutSeconds)))
            {
                // The argument's own file: a partial method's defining half may be written in another one.
                var span = action.TimeoutArgument!.GetLocation().GetLineSpan();
                result.Success = false;
                result.Errors.Add(new CompilationError
                {
                    Code = "EQ2017",
                    SourcePath = string.IsNullOrEmpty(span.Path) ? component.SourcePath : span.Path,
                    Line = span.StartLinePosition.Line + 1,
                    Column = span.StartLinePosition.Character + 1,
                    Message = $"'{component.Name}.{action.MethodName}' states [ServerAction({action.TimeoutArgument})], "
                        + (action.TimeoutSeconds is { } seconds
                            ? $"{seconds} seconds, outside 0 to {LongestServerActionTimeout}. "
                            : "which the build cannot read as a constant. ")
                        + "0 keeps the browser's 30 seconds; a longer wait is up to "
                        + $"{LongestServerActionTimeout} seconds, and work with no bound returns at once and "
                        + "sends its result over a ServerTopic.",
                });
            }

            // An answer carries the action's result alone, a value, so what an action leaves in a ref or an out parameter has
            // no way back to the page, nor has the place a result returned by reference is kept in, and the server refuses such
            // a call (#3027). An in or a ref readonly parameter is only read, so its value is sent as any other.
            foreach (var action in component.ServerActions)
            {
                foreach (var parameter in action.Parameters.Select(p => p.Node).OfType<ParameterSyntax>().Where(GivesBack))
                    RefuseAReference(parameter, $"'{Named(action)}' is a [ServerAction] that takes '{Written(parameter)}'. "
                        + "An answer carries the action's result alone, so what the action leaves in that parameter never reaches "
                        + "the page, and the server refuses the call. Answer a value that holds both, a record or a tuple, or take "
                        + "the parameter by value where the action only reads it.");
                foreach (var parameter in action.Parameters.Select(p => p.Node).OfType<ParameterSyntax>().Where(p => !GivesBack(p)))
                    if (TypeOf(parameter) is { } type && ActionParameters.Refused(type) is { } refused)
                        Refuse("EQ2023", parameter, $"'{Named(action)}' is a [ServerAction] that takes '{Written(parameter)}', and "
                            + (SymbolEqualityComparer.Default.Equals(refused, type)
                                ? "the server refuses an argument of that type, so no page could call it. "
                                : $"the server refuses an argument that holds a '{Shown(refused)}', so no page could call it. ")
                            + (ActionParameters.IsAnUpload(refused)
                                ? "An uploaded file is bound to its owner where it is a parameter of its own: take an 'UploadedFile'."
                                : ActionParameters.SaysNoClass(refused)
                                    ? $"'{Shown(refused)}' says no class to build, and a page sends the name of none: take a class that is not "
                                        + "abstract, a record or a struct."
                                    : "Take the app's own class, record, struct or enum, or a type of .NET's that crosses whole: a bool, a char, "
                                        + "an integer from sbyte to ulong, a float, a double, a decimal, text, a date, a time, a Guid, a Uri, or an "
                                        + "array, a list, a set, a queue, a dictionary or a tuple of them."));
                if (action.SyntaxNode?.ReturnType is RefTypeSyntax reference)
                    RefuseAReference(reference, $"'{Named(action)}' is a [ServerAction] that answers '{OnOneLine(reference)}'. "
                        + "An answer carries a value, never the place it is kept in. Answer the value itself.");
            }

            // By the model of the file the parameter is written in: a partial action's halves may be in two.
            ITypeSymbol? TypeOf(ParameterSyntax parameter) =>
                parameter.Type is { } written ? _semanticModelProvider.GetSemanticModel(written.SyntaxTree).GetTypeInfo(written).Type : null;

            static string Shown(ITypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat);

            // The component by its C# name: a nested one's twin is named `Outer$Inner`.
            string Named(ServerActionInfo action) => $"{component.Name.Replace('$', '.')}.{action.MethodName}";

            void RefuseAReference(SyntaxNode at, string message) => Refuse("EQ2022", at, message);

            void Refuse(string code, SyntaxNode at, string message)
            {
                var span = at.GetLocation().GetLineSpan();
                result.Success = false;
                result.Errors.Add(new CompilationError
                {
                    Code = code,
                    SourcePath = string.IsNullOrEmpty(span.Path) ? component.SourcePath : span.Path,
                    Line = span.StartLinePosition.Line + 1,
                    Column = span.StartLinePosition.Character + 1,
                    Message = message,
                });
            }

            yield return result;
        }
    }

    /// <summary>The longest a browser waits for a Server Action, in seconds (EQ2017): ten minutes, past
    /// which a request held open is a design to change, not a number to raise.</summary>
    internal const int LongestServerActionTimeout = 600;

    /// <summary>Whether <paramref name="seconds"/> is a wait the stub can hand the browser: 0 (the default) up to <see cref="LongestServerActionTimeout"/>.</summary>
    private static bool Honoured(int? seconds) => seconds is >= 0 and <= LongestServerActionTimeout;

    /// <summary>Whether <paramref name="parameter"/> gives a value back to its caller: an <c>out</c> or a <c>ref</c> one, and
    /// no <c>ref readonly</c>, which is only read.</summary>
    private static bool GivesBack(ParameterSyntax parameter) =>
        parameter.Modifiers.Any(SyntaxKind.OutKeyword)
        || parameter.Modifiers.Any(SyntaxKind.RefKeyword) && !parameter.Modifiers.Any(SyntaxKind.ReadOnlyKeyword);

    /// <summary>A parameter as a message names it: how it is passed, its type and its name, on one line, with none of its
    /// attributes and no default.</summary>
    private static string Written(ParameterSyntax parameter) =>
        OnOneLine(parameter.WithAttributeLists(default).WithDefault(null));

    /// <summary>A piece of the app's C# on one line, with none of the comments written in it.</summary>
    private static string OnOneLine(SyntaxNode node) =>
        node.ReplaceTrivia(node.DescendantTrivia(), (_, _) => SyntaxFactory.Space).NormalizeWhitespace(eol: " ").ToString().Trim();
    
    /// <summary>
    /// Compile from source code
    /// </summary>
    /// <summary>Emit TypeScript annotations (default) or plain browser-ready JavaScript.</summary>
    public bool TypeAnnotations
    {
        get => _tsEmitter.TypeAnnotations;
        set => _tsEmitter.TypeAnnotations = value;
    }

    /// <summary>
    /// Emit every node construction wrapped so the built node carries the source span that made it
    /// (<c>VisualNode.Origin</c>) — the identity a visual editor needs to answer "which C# made this
    /// pixel", and which source maps cannot give: the whole Build body is emitted as one span.
    /// <para>
    /// Off, and only a design tool turns it on. The wrapper is real emitted code; an SDK build that
    /// shipped it would be putting a design tool's concern in every user's bundle.
    /// </para>
    /// </summary>
    public bool DesignMode
    {
        get => _tsEmitter.DesignMode;
        set => _tsEmitter.DesignMode = value;
    }

    /// <summary>
    /// The C# errors in this source, as the language itself sees them — CS1002, CS0103, CS0246 —
    /// anchored to their line. Roslyn parses leniently, so eqc will happily transpile a file with
    /// a syntax error and emit a component built from a tree it only half understood; the result
    /// is JavaScript that mounts and throws, which reads as "it just went blank".
    ///
    /// A host that compiles C# on its own (the SDK, where csc runs right after) can ignore this.
    /// A host where eqc IS the whole build — the playground — must ask before it emits.
    /// </summary>
    public IReadOnlyList<CompilationError> GetLanguageErrors(string sourceCode, string sourcePath = "")
    {
        return _semanticModelProvider.GetLanguageDiagnostics(_semanticModelProvider.TreeOf(sourcePath, sourceCode))
            .Select(diagnostic =>
            {
                var position = diagnostic.Location.GetLineSpan().StartLinePosition;
                return new CompilationError
                {
                    Message = diagnostic.GetMessage(),
                    Code = diagnostic.Id,
                    SourcePath = sourcePath,
                    Line = position.Line + 1,
                    Column = position.Character + 1,
                };
            })
            .ToArray();
    }

    public IEnumerable<CompilationResult> CompileSource(string sourceCode, string sourcePath = "")
    {
        var components = _parser.ParseSource(sourceCode, sourcePath);
        return CompileAll(components);
    }
    
    /// <summary>
    /// The declaration a definition emits: its own syntax for a value type, a plain class or a static
    /// class, and for a component the class the parser read it from. Never a search by name, which
    /// found the first class of the name in the tree.
    /// </summary>
    private static Microsoft.CodeAnalysis.CSharp.Syntax.TypeDeclarationSyntax? DeclarationOf(ComponentDefinition component) =>
        component.ValueTypeSyntax ?? component.ClassSyntax;

    /// <summary>
    /// Compile a parsed component definition
    /// </summary>
    public CompilationResult Compile(ComponentDefinition component)
    {
        // What the module names of the projects the app references, read once before any emitter
        // runs and asked by all of them; and, after, which of those it imports. Every emit path
        // below returns on its own, so both halves live here, around them.
        ReferencedNames referenced;
        List<CompilationError> shared;
        try
        {
            referenced = ReferencedNamesOf(component);
            // A name the module would import twice, for a type of the app's and one of the runtime's:
            // one of the two would be the other in the browser (#1777). Read by the same walk, so it
            // fails as that walk fails: this module, and no other.
            shared = SharedWithTheRuntime(component);
        }
        catch (Exception ex)
        {
            // As the emit paths below fail: this module, with what went wrong, and no other. Left
            // to escape, one declaration the model cannot read would end the whole build, and
            // swallowed, its module would import nothing of a referenced project and say so nowhere.
            return new CompilationResult
            {
                ComponentName = component.Name,
                Namespace = component.Namespace,
                Success = false,
                Errors = [new CompilationError { Message = ex.Message, SourcePath = component.SourcePath }],
            };
        }

        // Refused before any emitter runs.
        if (shared.Count > 0)
            return new CompilationResult
            {
                ComponentName = component.Name,
                Namespace = component.Namespace,
                Success = false,
                Errors = shared,
            };

        _tsEmitter.Referenced = referenced;
        // What this module's writers wrote and no other's: a write on record of the module before it
        // would answer for a use this one's writers left unrecorded (#830).
        _tsEmitter.WrittenTwins.Clear();
        var result = CompileModule(component, referenced);
        if (!result.Success) SayWhatKeepsItOnTheServer(component, result);
        // Read here and nowhere else: the emitter's records are cleared by the next module's compile.
        var written = result.Written ?? _tsEmitter.WrittenTwins;
        result.Written = null;
        if (result.Success)
        {
            result.Base = written.Base;
            result.ReferencedTypes = referenced.ImportedBy(result.TypeScript, written);
            if (_referencedModules is { } projects && projects.ProjectOf(component.SourcePath) is not null)
                result.TypesOfTheApp = written.DeclaredOutside(file => projects.ProjectOf(file) is not null);
            result.ImportsOnTheWalk = ReferencedNames.OnTheWalk(result.TypeScript, written);
            result.WrittenUnimported = written.Unimported(ReferencedNames.CodeOf(result.TypeScript), result.TypeScript);
        }
        return result;
    }

    /// <summary>
    /// An error in the class the app registers for a capability of the SDK's says why the class is compiled for the browser and
    /// what leaves it on the server (#2967): the line that registers it is in <c>Program.cs</c>, and the class may have run on
    /// the server alone for as long as the app has existed.
    /// </summary>
    private void SayWhatKeepsItOnTheServer(ComponentDefinition component, CompilationResult result)
    {
        if (_services.Capabilities.IsEmpty || component.SyntaxTree is null || DeclarationOf(component) is not { } declaration
            || _semanticModelProvider.GetSemanticModel(component.SyntaxTree).GetDeclaredSymbol(declaration) is not INamedTypeSymbol self
            || _services.Capabilities.AnswersFor(self) is not { } capability)
            return;
        foreach (var error in result.Errors)
            error.Message += $" The app registers {self.Name} for {capability}, so it answers in the browser too. "
                + CapabilityRegistrations.KeepsOnTheServer(self.Name);
    }

    /// <summary>
    /// The types of referenced projects the component's declaration names, by symbol: its own
    /// syntax and the defaults it takes from its interfaces, whose bodies are written into its twin.
    /// None for a build with no referenced project, which is every build before #624.
    /// </summary>
    private ReferencedNames ReferencedNamesOf(ComponentDefinition component)
    {
        if (_referencedModules is null || component.SyntaxTree is null || DeclarationOf(component) is not { } declaration
            || !_referencedModules.CanBeNamedFrom(component.SyntaxTree.FilePath))
            return ReferencedNames.None;
        return new ReferencedNames(_referencedModules,
            NamedBy(component, declaration, _semanticModelProvider.GetSemanticModel(component.SyntaxTree)));
    }

    /// <summary>
    /// The types the module of <paramref name="declaration"/> names, by symbol: its own syntax and the
    /// defaults it takes from its interfaces, whose bodies are written into its twin. Server code stays
    /// on the server, and what it names is not what the module names: a <c>[ServerOnly]</c> method of
    /// any shape, and a component's Server Action body.
    /// </summary>
    private NamedSourceTypes NamedBy(ComponentDefinition component, Microsoft.CodeAnalysis.CSharp.Syntax.TypeDeclarationSyntax declaration,
        SemanticModel model)
    {
        // A function module is written from its member alone, and names what that member names.
        var declarations = component.FunctionSyntax is { } function
            ? new List<SyntaxNode> { function }
            : component.IsStaticHelper ? InterfaceStatics.Written(declaration, model).ToList() : [.. declaration.Halves(model)];
        if (!component.IsStaticFunction && !component.IsStaticHelper && model.GetDeclaredSymbol(declaration) is INamedTypeSymbol self)
            declarations.AddRange(DefaultInterfaceMembers.Of(self, model.Compilation)
                .Select(inherited => inherited.Declaration).OfType<SyntaxNode>());
        var asComponent = !component.IsRecordType && !component.IsPlainClass && !component.IsStaticHelper && !component.IsStaticFunction && !component.IsUnionType
                && !component.IsInterfaceTwin;
        return NamedSourceTypes.Of(declarations,
            node => ReferenceEquals(node.SyntaxTree, model.SyntaxTree) ? model : model.Compilation.ModelOf(node.SyntaxTree),
            asComponent, _services);
    }

    /// <summary>
    /// A type of the app's and a type the runtime carries, under one name in one module (EQ1005, #1777):
    /// the app's own <c>Text</c> record beside the vocabulary's <c>Text</c>. The module imports the name
    /// once, from the runtime, and the code that built the app's type built the vocabulary's, with nothing
    /// in the build to say so. Two types of the app's under one name are their twins' one file, which the
    /// bundle refuses (<see cref="Services.EmittedTwins"/>), and a build none of whose types takes the
    /// name of one of the runtime's walks nothing here.
    /// </summary>
    private List<CompilationError> SharedWithTheRuntime(ComponentDefinition component)
    {
        if (component.SyntaxTree is null || DeclarationOf(component) is not { } declaration) return [];
        var model = _semanticModelProvider.GetSemanticModel(component.SyntaxTree);
        // Asked of the project's compilation, which lives as long as the build: the model's own is made
        // for this file alone where the build does not hold its text (an editor's buffer), and one made
        // for a file of a referenced project sees nothing of the app.
        if (!(_semanticModelProvider.ProjectCompilation ?? model.Compilation).DeclaresATypeNamedLikeTheRuntimes()) return [];

        var line = declaration.Identifier.GetLocation().GetLineSpan().StartLinePosition;
        return NamedBy(component, declaration, model).SharedWithTheRuntime()
            .Select(shared => new CompilationError
            {
                Code = "EQ1005",
                SourcePath = component.SourcePath,
                Line = line.Line + 1,
                Column = line.Character + 1,
                Message = $"'{shared.Name}' names two types in the module of '{component.Name}': "
                    + $"'{shared.Source.ToDisplayString()}', and the SDK's '{shared.Runtime.ToDisplayString()}'. A module "
                    + "imports a name once, so the code that used one of them would get the other in the browser. "
                    + $"Rename '{shared.Source.ToDisplayString()}'.",
            })
            .ToList();
    }

    private CompilationResult CompileModule(ComponentDefinition component, ReferencedNames referenced)
    {
        var result = new CompilationResult
        {
            ComponentName = component.Name,
            Namespace = component.Namespace,
            IsPage = component.PageRoutes.Count > 0,
            IsStaticFunction = component.IsStaticFunction,
        };
        
        try
        {
            // Regime for every emit below: a host that handed over the project's compilation
            // promised completeness, so unbindable calls are errors; the minimal fallback resolves
            // almost nothing by construction, so heuristics stay legal there. A host may override
            // (see the property), as the library-self-transpile pipeline must.
            var authoritative = SymbolsAreAuthoritative ?? _semanticModelProvider.HasProjectCompilation;
            _tsEmitter.SymbolsAreAuthoritative = authoritative;
            _tsEmitter.RuntimeModules = RuntimeModules;
            _tsEmitter.Capabilities = Capabilities;
            // Whether the module rule read each class's chain off its symbol, which is what makes an
            // exception class a module: asked of the provider itself, never of the regime above, which a
            // host may demote while it holds the compilation. The compilation itself is the view a
            // question about the whole build reads, where the file's model holds its own.
            _tsEmitter.ProjectCompilation = _semanticModelProvider.ProjectCompilation;

            // C# 15 union — a TS union alias module: implicit case conversions are no-ops in JS,
            // and `pet switch { Dog d => …, Cat c => … }` already tests instanceof per case type.
            if (component.IsUnionType
                && component.ValueTypeSyntax is Microsoft.CodeAnalysis.CSharp.Syntax.UnionDeclarationSyntax union)
            {
                var unionWritten = new CodeGen.WrittenTwins();
                result.TypeScript = EmitUnionAlias(union, TypeAnnotations,
                    component.SyntaxTree is null ? null : _semanticModelProvider.GetSemanticModel(component.SyntaxTree),
                    unionWritten, out var unionError);
                result.Written = unionWritten;
                if (unionError is not null)
                {
                    result.Success = false;
                    result.Errors.Add(new CompilationError
                    {
                        Code = "EQ2008",
                        SourcePath = component.SourcePath,
                        Message = unionError,
                    });
                    return result;
                }
                result.Success = true;
                return result;
            }

            // A method declared twice under one name reaches the twin as one, and each emitter below
            // lost one of the two in its own way, in silence. So it is refused before any of them
            // runs (EQ1007).
            // A server mark on an accessor means nothing either side can honour, so it is refused there too (EQ2019), as a
            // [ServerOnly] on what a component draws itself with, on a local function or on a lambda is, and one of a contract that
            // another project's code answers. So is a [ServerAction] on a method the server registers no action for (EQ2025). Of a
            // static class written as functions the last two are asked of the one method each module holds, since a module no
            // page reaches says nothing.
            if (DeclarationOf(component) is { } declaration)
            {
                var declarationModel = component.SyntaxTree is { } tree ? _semanticModelProvider.GetSemanticModel(tree) : null;
                var refused = new List<CompilationError>();
                if (component.IsStaticFunction) result.ErrorsOfItsClass = ErrorsOfTheClass(component, declaration, declarationModel);
                if (!component.IsStaticFunction) refused.AddRange(RefusedOfTheType(component, declaration, declarationModel));
                else if (component.ChecksItsClass) refused.AddRange(result.ErrorsOfItsClass);
                var methods = Services.CrossingMethods.Of(declaration, declarationModel, component.FunctionSyntax);
                refused.AddRange(Services.ServerMarksInsideAMethod.Check(methods, component.SourcePath));
                refused.AddRange(Services.UnregisteredServerActions.Check(declaration, methods, component.SourcePath, declarationModel, component.FunctionSyntax));
                if (refused.Count > 0)
                {
                    result.Success = false;
                    result.Errors.AddRange(refused);
                    return result;
                }
            }

            // User value type (record/struct) — emit as a standalone named-class module.
            if (component.IsRecordType && component.ValueTypeSyntax != null)
            {
                var recordConverter = new CSharpToJsConverter
                {
                    SymbolsAreAuthoritative = authoritative,
                    ProjectCompilation = _semanticModelProvider.ProjectCompilation,
                    ResourceIds = _resourceIds,
                    AppServices = _services,
                    Capabilities = Capabilities,
                };
                SemanticModel? recordModel = null;
                if (component.SyntaxTree != null)
                {
                    recordModel = _semanticModelProvider.GetSemanticModel(component.SyntaxTree);
                    recordConverter.SetSemanticModel(recordModel);
                }
                // The per-app scan when the build has one, and otherwise the same rules over the
                // compilation in hand: a record compiled on its own (CompileSource, the playground)
                // imported none of the app types its text names, so a struct member's zero
                // (`new Cell()`) reached the module with nothing importing it.
                var modules = _dependencyResolver
                    ?? (recordModel is null ? null : ComponentDependencyResolver.From(recordModel.Compilation));
                // TypeAnnotations flows here too: a record emitted as TypeScript is a parse error
                // for a consumer that runs the module directly, and nothing upstream would notice.
                result.TypeScript = new RecordTypeEmitter(recordConverter, modules) { Referenced = referenced, RuntimeModules = RuntimeModules }
                    .EmitModule(component.ValueTypeSyntax, TypeAnnotations);
                result.Written = recordConverter.WrittenTwins;
                if (recordModel?.GetDeclaredSymbol(component.ValueTypeSyntax) is INamedTypeSymbol recordType)
                    result.Twin = TwinDerivation.Of(recordType);
                CollectResourceUses(recordConverter.ResourceUses, result);
                result.Success = true;
                CollectDiagnostics(result, component, recordConverter.Diagnostics);
                return result;
            }

            // An interface's twin (#1878): `export interface`, which a type parameter's constraint names.
            if (component.IsInterfaceTwin &&
                component.ValueTypeSyntax is Microsoft.CodeAnalysis.CSharp.Syntax.InterfaceDeclarationSyntax face)
            {
                var im = component.SyntaxTree != null ? _semanticModelProvider.GetSemanticModel(component.SyntaxTree) : null;
                result.TypeScript = _tsEmitter.EmitInterfaceModule(face, im);
                result.IsInterfaceTwin = true;
                result.Success = true;
                CollectDiagnostics(result, component, _tsEmitter.GetLastDiagnostics());
                return result;
            }

            // Plain class — its own module of INSTANCE members.
            if (component.IsPlainClass &&
                component.ValueTypeSyntax is Microsoft.CodeAnalysis.CSharp.Syntax.ClassDeclarationSyntax plainClass)
            {
                var pm = component.SyntaxTree != null ? _semanticModelProvider.GetSemanticModel(component.SyntaxTree) : null;
                result.TypeScript = _tsEmitter.EmitPlainClassModule(plainClass, pm);
                CollectResourceUses(_tsEmitter.GetLastResourceUses(), result);
                AttachSourceMap(result, component);
                result.Success = true;
                CollectDiagnostics(result, component, _tsEmitter.GetLastDiagnostics());
                return result;
            }

            // A member of a static class that holds no state: a module of one function or one constant (#2196).
            if (component.IsStaticFunction && component.FunctionSyntax is { } function)
            {
                var fm = component.SyntaxTree != null ? _semanticModelProvider.GetSemanticModel(component.SyntaxTree) : null;
                result.TypeScript = _tsEmitter.EmitStaticFunctionModule(component.Name, function, fm);
                CollectResourceUses(_tsEmitter.GetLastResourceUses(), result);
                AttachSourceMap(result, component);
                result.Success = true;
                CollectDiagnostics(result, component, _tsEmitter.GetLastDiagnostics());
                return result;
            }

            // Static utility class, or an interface's statics (#2655) — emit as its own module of static members.
            if (component.IsStaticHelper &&
                component.ValueTypeSyntax is Microsoft.CodeAnalysis.CSharp.Syntax.TypeDeclarationSyntax staticClass)
            {
                var sm = component.SyntaxTree != null ? _semanticModelProvider.GetSemanticModel(component.SyntaxTree) : null;
                result.TypeScript = _tsEmitter.EmitStaticHelperModule(staticClass, sm);
                CollectResourceUses(_tsEmitter.GetLastResourceUses(), result);
                AttachSourceMap(result, component);
                result.Success = true;
                CollectDiagnostics(result, component, _tsEmitter.GetLastDiagnostics());
                return result;
            }

            // A member that would land on a name the runtime's component already uses is refused
            // before the emitter runs, for every component, stateless ones included (#245's StatTile).
            // The MODEL is handed over so the guard can walk the base chain: an app's own base
            // (`class Child : MyStatelessBase`) is ordinary, and the runtime members it inherits are
            // exactly what a declared NAME cannot answer.
            var shadowedModel = component.SyntaxTree != null
                ? _semanticModelProvider.GetSemanticModel(component.SyntaxTree)
                : null;
            var shadowed = Services.ShadowedRuntimeMembers.Check(component, shadowedModel);
            if (shadowed.Count > 0)
            {
                result.Success = false;
                result.Errors.AddRange(shadowed);
                return result;
            }

            // The client boundary is not a pass of its own: what a component may not reach is refused
            // where the conversion writes it (HostOnlySymbolExtensions), so the code checked is the code
            // the module holds. A validator walked the whole FILE here, and refused a Server Action that
            // read a file as client code, while a stateless component was never checked (#816).
            SemanticModel? semanticModel = component.SyntaxTree != null
                ? _semanticModelProvider.GetSemanticModel(component.SyntaxTree)
                : null;

            // Generate TypeScript (preferred for Bun bundling)
            var tsBuilder = new TypeScriptCodeBuilder();
            // We need a refactor here: TypeScriptEmitter currently creates its own builder.
            // Let's modify Emitter to take a builder or return mapping data.
            // For now, let's assume TypeScriptEmitter is updated to expose the builder or mappings.
            // I'll need to check TypeScriptEmitter.Emit again.
            
            result.TypeScript = _tsEmitter.Emit(component, semanticModel);

            // Collect transpilation diagnostics (unconverted or impossible constructs). Errors fail
            // the build; warnings are surfaced but do not. Replaces silent verbatim fallbacks.
            CollectDiagnostics(result, component, _tsEmitter.GetLastDiagnostics());

            // What a base of another project carries, which the server has from here alone, and what its code would lose
            // on the way, which the source generator could not read (#2958).
            result.Described = _tsEmitter.LastManifest?.Described;
            result.Errors.AddRange(_tsEmitter.LastManifest?.Broken ?? []);

            CollectResourceUses(_tsEmitter.GetLastResourceUses(), result);

            if (result.Errors.Count > 0)
            {
                result.Success = false;
                return result;
            }

            // Generate Source Map
            AttachSourceMap(result, component);
            
            // JavaScript generation is now handled by Bun in the build pipeline
            // result.JavaScript is empty here, but will be populated by Bun output later if needed
            
            
            result.Success = true;
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Errors.Add(new CompilationError
            {
                Message = ex.Message,
                SourcePath = component.SourcePath
            });
        }
        
        return result;
    }
    
    /// <summary>
    /// The module a C# 15 union lowers to. The TYPE half is the TS union of the case types; the
    /// CONST half exists so a value-level import of the name never dangles in plain-JS output
    /// (type-only exports vanish there, and an `import { Pet }` against an empty module dies at
    /// load). Case members beyond the case list (a union BODY) aren't lowered yet.
    /// </summary>
    private static string EmitUnionAlias(
        Microsoft.CodeAnalysis.CSharp.Syntax.UnionDeclarationSyntax union,
        bool typeAnnotations, SemanticModel? model, CodeGen.WrittenTwins written, out string? error)
    {
        error = null;
        var cases = (union.ParameterList?.Parameters ?? default)
            .Select(parameter => parameter.Type?.ValueText() ?? "")
            .Where(name => name.Length > 0)
            .ToArray();
        if (cases.Length == 0)
        {
            error = $"union '{union.Identifier.ValueText}' declares no case types the compiler can lower.";
            return string.Empty;
        }
        if (union.Members.Count > 0)
        {
            error = $"union '{union.Identifier.ValueText}' declares members — union bodies are not lowered yet.";
            return string.Empty;
        }

        var name = union.Identifier.ValueText;
        var builder = new System.Text.StringBuilder();
        if (typeAnnotations)
        {
            foreach (var caseType in cases)
                builder.Append($"import {{ {caseType} }} from \"./{caseType}\";\n");
            builder.Append('\n');
            builder.Append($"export type {name} = {string.Join(" | ", cases)};\n");
            // The alias writes each case once, a write of its type (#830).
            foreach (var parameter in union.ParameterList?.Parameters ?? default)
                if (parameter.Type is { } caseType && model is not null)
                    written.Wrote(model.GetTypeInfo(caseType).Type, caseType.ValueText());
        }
        builder.Append($"export const {name} = undefined;\n");
        return builder.ToString();
    }

    /// <summary>
    /// Compile every .cs file in a directory
    /// </summary>
    public IEnumerable<CompilationResult> CompileDirectory(string directoryPath, bool recursive = true)
    {
        var searchOption = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
        var files = Directory.GetFiles(directoryPath, "*.cs", searchOption);
        
        foreach (var file in files)
        {
            // Skip obj/bin directories to avoid re-parsing generated code or unrelated files
            if (file.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar) ||
                file.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar))
            {
                continue;
            }

            // Try to compile - parser will return empty if not a component
            // No restrictions on naming, inheritance, aliases, or patterns
            foreach (var result in CompileFile(file))
            {
                yield return result;
            }
        }
    }
    
    /// <summary>
    /// Compile and write output files
    /// </summary>
    public void CompileAndWrite(string inputPath, string outputDir)
    {
        Directory.CreateDirectory(outputDir);
        
        var results = CompileFile(inputPath);
        
        foreach (var result in results)
        {
            if (result.Success)
            {
                var jsPath = Path.Combine(outputDir, $"{result.ComponentName}.js");
                File.WriteAllText(jsPath, result.JavaScript);
                
                if (!string.IsNullOrEmpty(result.SourceMap))
                {
                    var mapPath = Path.Combine(outputDir, $"{result.ComponentName}.js.map");
                    File.WriteAllText(mapPath, result.SourceMap);
                    
                    // Add sourceMappingURL to the end of the JS file if we were writing JS
                    // But we are currently writing TypeScript/Source as 'JavaScript' property in some places?
                    // result.JavaScript is empty in Compile() though.
                }
            }
            else
            {
                foreach (var error in result.Errors)
                {
                    Console.Error.WriteLine($"Error in {error.SourcePath}: {error.Message}");
                }
            }
        }
    }
}

/// <summary>
/// Result of compilation
/// </summary>
public class CompilationResult
{
    public bool Success { get; set; }
    public string ComponentName { get; set; } = string.Empty;
    public string Namespace { get; set; } = string.Empty;

    /// <summary>
    /// Carries a <c>[Page]</c> route, so the bundler must give it an ENTRY POINT: the server loads a
    /// page's module by name, and a module that was only transpiled is a 404 the build never
    /// mentioned. Where the file sits in the project has nothing to do with it.
    /// </summary>
    public bool IsPage { get; set; }

    /// <summary>A component's module, rather than a record's, a plain class's, a static class's or a union's:
    /// a component is a root of what the browser reaches (AppModules).</summary>
    internal bool IsComponent { get; set; }

    /// <summary>What is wrong with the static class this function is of (EQ1007 and the like), which each of the class's
    /// modules carries, since a page may reach any one of them alone (#3287). The class's first function has them among its
    /// own <see cref="Errors"/> too, so a caller that asks every module is told once.</summary>
    internal IReadOnlyList<CompilationError> ErrorsOfItsClass { get; set; } = [];

    /// <summary>The files the module's type is declared in: one, or each that holds a half of a <c>partial</c> type (#3287).</summary>
    internal IReadOnlyList<string> DeclaredIn { get; set; } = [];

    /// <summary>A method or a constant of a static class that crosses as functions (<see cref="CodeGen.StaticFunctions"/>,
    /// #2196): its module is <c>Class$member</c>, and the class has none.</summary>
    public bool IsStaticFunction { get; set; }

    /// <summary>
    /// The sibling imports whose type is still decided by the names the declaration's symbols name, since a writer
    /// wrote the name and recorded no symbol (#830): each one's every use is not a write on record. A build reads
    /// what the module writes for every other import. The writers that record nothing are what this lists, and a
    /// baseline that may only shrink holds it, so a new writer records its writes or is named.
    /// </summary>
    public IReadOnlyList<string> ImportsOnTheWalk { get; set; } = [];

    /// <summary>
    /// The twins' names a writer wrote into the module that it neither imports nor declares (#1989): each one a name the
    /// browser meets with nothing defining it, which the page only finds when it hydrates. Empty for a module whose
    /// writers registered what they wrote.
    /// </summary>
    public IReadOnlyList<string> WrittenUnimported { get; set; } = [];

    /// <summary>
    /// The module of the class this one's class extends, when a build writes one: null for a class with no base in the
    /// browser and for one over a class of the runtime's. An <c>extends</c> reads its base as the module is evaluated, where
    /// every other name a module writes is read when its code runs, so this is what the order of evaluation has to answer for
    /// (<see cref="Services.ModuleFiles"/>, #2915).
    /// </summary>
    public string? Base { get; set; }

    /// <summary>Each twin a record's writers wrote, by its symbol (#830), handed from the record's own converter to the
    /// compile that reads it, which clears it: a module read after it holds none.</summary>
    internal CodeGen.WrittenTwins? Written { get; set; }

    /// <summary>What the server needs to know of a record's or a struct's twin to write a value of it (#2357), and null for
    /// every other module: the browser rebuilds no value of a class.</summary>
    internal Services.TwinDerivation? Twin { get; set; }

    /// <summary>An interface's twin (#1878), whose only use is a constraint's type: a barrel re-exports it with
    /// <c>export type</c>, so no value of it is reachable from the runtime's entry and the bundle carries none of it.</summary>
    public bool IsInterfaceTwin { get; set; }
    public string TypeScript { get; set; } = string.Empty;
    public string JavaScript { get; set; } = string.Empty;
    public string? SourceMap { get; set; }

    /// <summary>The types of referenced projects the module imports, each with a file that declares
    /// it: what the build compiles next, since a referenced project's type is a module only when a
    /// written module imports it (#624).</summary>
    internal IReadOnlyList<Services.ReferencedType> ReferencedTypes { get; set; } = [];

    /// <summary>The names of the app's own types a referenced project's module writes, which its code cannot say: the class the
    /// app registers for a service or a capability the module asks for (#2967). Empty for a module of the app's.</summary>
    internal IReadOnlyList<string> TypesOfTheApp { get; set; } = [];

    /// <summary>The catalogue strings this module reads, as <c>id/key</c> (#1782): what a page that reaches it
    /// ships, and what a catalogue holds of the app's own resx.</summary>
    internal SortedSet<string> StringKeys { get; } = new(StringComparer.Ordinal);

    /// <summary>What eqc says the component carries to the browser that its assembly does not (#2958), or null where the
    /// assembly says it all.</summary>
    internal CodeGen.DescribedComponent? Described { get; set; }

    public List<CompilationError> Errors { get; set; } = new();
    public List<CompilationError> Warnings { get; set; } = new();
}

/// <summary>
/// Compilation error
/// </summary>
public class CompilationError
{
    public string Message { get; set; } = string.Empty;
    public string SourcePath { get; set; } = string.Empty;
    public int Line { get; set; }
    public int Column { get; set; }

    /// <summary>Stable diagnostic id (e.g. <c>EQ2001</c>), or empty for legacy errors.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>What is wrong, where several components can meet it: one mistake in a base is each derived component's, and
    /// the build says it once (#2958). Null for an error that is its own component's.</summary>
    internal string? Mistake { get; set; }
}
