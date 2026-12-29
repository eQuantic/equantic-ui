using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using eQuantic.UI.Compiler;
using eQuantic.UI.Compiler.CodeGen;
using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using Microsoft.Extensions.Options;

namespace eQuantic.UI.Design;

/// <summary>
/// One editor session: the project's Roslyn compilation, built once, and a compiler driven against
/// the EDITOR'S buffer on every request.
/// <para>
/// This is the whole reason the design engine holds a session and is not a build. <c>eqc</c> reads files and
/// the hot-reload service watches the filesystem, so neither can show you the text you are currently
/// looking at — only the last text you saved. <see cref="ComponentCompiler.CompileSource"/> takes a
/// string, and <see cref="Compiler.Services.SemanticModelProvider"/> swaps the buffer's tree in for the file's own by
/// path, so an unsaved edit compiles against the real project: its other types, its global usings,
/// its generated sources, its exact MSBuild reference set.
/// </para>
/// </summary>
public sealed class DesignSession
{
    private readonly DesignEngineOptions _options;
    private readonly PathAccess _access;
    private readonly IPaletteSource[] _paletteSources;
    private readonly IPropertyOptions[] _propertyOptions;

    /// <summary>
    /// A session with the host's options and the sources it registered. The options say which paths a request may
    /// name; the sources may be left out, and a session with none offers only what the engine itself knows.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The options give neither <see cref="DesignEngineOptions.Roots"/> nor <see cref="DesignEngineOptions.AllowAnyPath"/>,
    /// or a <see cref="DesignEngineOptions.FrameDeadline"/> no frame can be held to.
    /// </exception>
    public DesignSession(
        IOptions<DesignEngineOptions> options,
        IEnumerable<IPaletteSource>? paletteSources = null,
        IEnumerable<IPropertyOptions>? propertyOptions = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options.Value;
        _access = new PathAccess(_options);
        // The most one of .NET's waits takes: past it the first frame would throw, where this can say why.
        if (_options.FrameDeadline <= TimeSpan.Zero || _options.FrameDeadline.TotalMilliseconds > int.MaxValue)
            throw new InvalidOperationException(
                $"DesignEngineOptions.FrameDeadline is {_options.FrameDeadline}: a native frame is given more than no time, and at most " +
                $"{TimeSpan.FromMilliseconds(int.MaxValue).Days} days.");
        _paletteSources = paletteSources?.ToArray() ?? [];
        _propertyOptions = propertyOptions?.ToArray() ?? [];
    }

    /// <summary>
    /// Whether the host lets <paramref name="path"/> be read, for an operation of its own that takes one in
    /// <see cref="DesignParams.Arguments"/>. The paths the protocol declares were checked before the operation ran.
    /// </summary>
    public bool Allows(string? path) => _access.Allows(path);

    /// <summary>Refuses a request that names a path outside the roots, before any operation reads it.</summary>
    internal void Require(DesignParams parameters) => _access.Require(parameters);

    /// <summary>The project's compilation with the unsaved buffers applied, or null before <c>initialize</c>.</summary>
    public Compilation? Compilation => _current;

    // DesignMode: every node construction is stamped with the C# span that built it, which is the
    // identity click-to-select runs on. Nothing else in the product turns this on.
    private readonly ComponentCompiler _compiler = new() { TypeAnnotations = false, DesignMode = true };
    private Compilation? _compilation;

    /// <summary>The compilation with the editor's unsaved buffers applied — what every question is
    /// actually answered against. Equal to <see cref="_compilation"/> until something is open.</summary>
    private Compilation? _current;
    private string _projectDir = "";
    /// <summary>The MSBuild-resolved reference list — kept for the render child, whose user assembly
    /// resolves its dependencies from exactly this list.</summary>
    private string? _refsFile;

    /// <summary>What the project was compiled with beside its own C#, and the assemblies its build named.</summary>
    private HandedSources? _handed;
    private IReadOnlyList<string> _references = [];

    /// <summary>Emitted JS per dependency FILE, keyed by path and invalidated by write time — a page's
    /// neighbours do not change while you are typing in the page.</summary>
    private readonly Dictionary<string, (DateTime Stamp, List<CompilationResult> Modules)> _dependencies = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Files the editor holds UNSAVED, by full path. A screen is rarely one file — a shell, a row, a
    /// data helper — and reading a page's neighbours from disk showed the last saved version of
    /// everything except the one file being typed in, which is the confusing half of a stale preview.
    /// </summary>
    private readonly Dictionary<string, string> _open = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Which file declares a given TYPE — including the ones a source generator wrote, which
    /// no filename search would find. Built once, from the compilation itself.</summary>
    private readonly Dictionary<string, string> _declaringFile = new(StringComparer.Ordinal);

    /// <summary>
    /// Installs the editor's unsaved buffers and rebuilds the compilation on top of them, so the
    /// SEMANTIC MODEL agrees with what the author is looking at across every open file — not only the
    /// one being previewed. Anything previously open and now absent is forgotten, so a file closed
    /// without saving goes back to what is on disk.
    /// </summary>
    public void SyncBuffers(IEnumerable<OpenBuffer>? buffers)
    {
        if (buffers is null || _compilation is null) return;

        var given = buffers.ToList();
        foreach (var buffer in given)
            if (!_access.Allows(buffer.Path)) throw PathAccess.Refusal("buffers", buffer.Path);

        // A file of a project the app references is compiled apart, as it was saved: taken into the app's own compilation, its
        // types would be declared twice.
        var next = given
            .Where(b => !string.IsNullOrEmpty(b.Path) && _handed?.ProjectOf(b.Path) is null)
            .ToDictionary(b => Path.GetFullPath(b.Path), b => b.Text, StringComparer.OrdinalIgnoreCase);

        if (next.Count == _open.Count && next.All(entry => _open.TryGetValue(entry.Key, out var had) && had == entry.Value))
            return;

        var current = _compilation;
        foreach (var entry in next)
        {
            current = Swap(current, CSharpSyntaxTree.ParseText(entry.Value ?? "", Compiler.Services.ParseDefaults.Options, path: entry.Key));
        }

        // Taken together, once every buffer has been read: one that cannot be leaves the session as it was.
        _open.Clear();
        foreach (var entry in next) _open[entry.Key] = entry.Value ?? "";
        _current = current;
        _compiler.SetProjectCompilation(_current);
    }

    /// <summary>The file as the AUTHOR currently sees it: their unsaved buffer if there is one, and
    /// what is on disk otherwise.</summary>
    private string ReadAsOpen(string path) =>
        _open.TryGetValue(Path.GetFullPath(path), out var text) ? text : File.ReadAllText(path);

    /// <summary>The C# a build of the project generated: what is in the folder the request names, and what the Photon SDK
    /// writes beside it on Android, where the first is the Java bindings' and nothing else is safe in it (#2762). The
    /// request names one folder, the compiler's own, whatever the project builds for.</summary>
    private IEnumerable<string> GeneratedSources(string projectDir, string generatedDir)
    {
        var files = ProjectCompilationHelper.GetCompilerGeneratedFiles(projectDir, generatedDir);
        var build = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(generatedDir)));
        if (build is null) return files;
        // Beside a folder that is the root itself is outside the root, and no part of the session.
        var own = Path.Combine(build, "equantic", "generated");
        return _access.Allows(own) ? files.Concat(ProjectCompilationHelper.GetCompilerGeneratedFiles(projectDir, own)) : files;
    }

    /// <summary>
    /// Builds the compilation the whole session runs on. Measured at ~200 ms for a real project
    /// (71 files, 316 references), paid once at activation rather than on the first keystroke.
    /// </summary>
    public InitializeResult Initialize(string projectDir, string? refsFile, string? generatedDir, string? runtimeModules = null)
    {
        // Each path the request names is checked HERE, on the variable that is then read: the project, its reference
        // list, its generated sources and its runtime manifest are what the session and the compiler read from disk.
        if (!_access.Allows(projectDir)) throw PathAccess.Refusal(nameof(projectDir), projectDir);
        if (!_access.Allows(refsFile)) throw PathAccess.Refusal(nameof(refsFile), refsFile);
        if (!_access.Allows(generatedDir)) throw PathAccess.Refusal(nameof(generatedDir), generatedDir);
        if (!_access.Allows(runtimeModules)) throw PathAccess.Refusal(nameof(runtimeModules), runtimeModules);

        var watch = Stopwatch.StartNew();
        // The runtime the preview mounts with holds the code editor's family in modules of their own: a page that names
        // one imports it from the module that exports it, as a built page does (#2196).
        var modules = runtimeModules is { Length: > 0 } manifest && File.Exists(manifest)
            ? RuntimeModules.Read(manifest)
            : null;

        var sources = new List<string>();
        sources.AddRange(ProjectCompilationHelper.GetProjectSourceFiles(projectDir));
        // What <ImplicitUsings> and the SDK put in every file without an import. Without these the
        // semantic model rejects List<T>, LINQ and the whole declarative factory surface, and every
        // call falls back to the no-model path — which emits plausible, wrong JavaScript.
        //
        // From the SAME intermediate directory as the reference list, never from all of obj/: a
        // multi-TFM native project has one GlobalUsings.g.cs PER target, and the Android one says
        // `global using Android.*` — which poisons a net10.0 compilation with a namespace its
        // references do not have, and Emit refuses the whole assembly over a file nobody is editing.
        var pinned = string.IsNullOrEmpty(refsFile) ? null : Path.GetDirectoryName(refsFile);
        // The list's folder is read too, and it is outside the root when the request named the root itself as the list.
        if (!_access.Allows(pinned)) throw PathAccess.Refusal(nameof(refsFile), refsFile);
        var globalUsings = pinned is not null
            ? Directory.GetFiles(pinned, "*.GlobalUsings.g.cs", SearchOption.TopDirectoryOnly)
            : [];
        sources.AddRange(globalUsings.Length > 0
            ? globalUsings
            : ProjectCompilationHelper.GetGeneratedGlobalUsingsFiles(projectDir));
        sources.AddRange(string.IsNullOrEmpty(generatedDir)
            ? ProjectCompilationHelper.GetCompilerGeneratedFiles(projectDir)
            : GeneratedSources(projectDir, generatedDir));

        var references = ReadReferences(refsFile);

        // A degraded reference set is the one failure that produces WRONG OUTPUT WITH NO ERROR:
        // without the semantic model the compiler passes named arguments through in syntactic order,
        // so a component renders with its values in the wrong slots and nothing anywhere says so.
        // Refuse the session instead — the extension turns this into a visible message.
        if (references.Count == 0)
        {
            throw new InvalidOperationException(
                $"No assembly references resolved{(string.IsNullOrEmpty(refsFile) ? "" : $" from {refsFile}")}. "
                + "Build the project once (dotnet build) so the SDK writes equantic.refs.txt, then reopen the preview.");
        }

        // The icon packs, the source libraries and the projects a build hands the compiler beside the app's own C# (#3308).
        var handed = HandedSources.Compile(projectDir, pinned, sources, references, Documented, _access.Allows, _access.AllowsReference);
        var compilation = WithoutInterceptors(handed.Compilation);
        // A pack's sources stand beside its assembly, and C# warns at every use of a type it finds in both.
        compilation = compilation.WithOptions(((CSharpCompilationOptions)compilation.Options)
            .WithSpecificDiagnosticOptions([new("CS0436", ReportDiagnostic.Suppress)]));

        // Taken together, now that nothing can refuse the project: one that fails to open leaves the session on the one
        // it had. What belonged to the last project goes, its unsaved buffers among it.
        _projectDir = projectDir;
        _refsFile = refsFile;
        _handed = handed;
        _references = references;
        var apart = handed.Projects.Count > 0;
        _compiler.SetReferencedModules(apart ? new ReferencedModules(handed.Projects, projectDir) : null);
        _compiler.SetResourceIds(apart ? new ResourceCatalogIds(compilation) : null);
        _compiler.RuntimeModules = modules;
        _open.Clear();
        _dependencies.Clear();
        _compilation = compilation;
        _current = _compilation;
        _compiler.SetProjectCompilation(_current);

        _declaringFile.Clear();
        // The app's own first, so a name it shares with a project it references is its own.
        foreach (var tree in handed.Projects.Values.Prepend(_compilation).SelectMany(compiled => compiled.SyntaxTrees))
        {
            if (string.IsNullOrEmpty(tree.FilePath) || handed.PackFiles.Contains(tree.FilePath)) continue;
            foreach (var declaration in tree.GetRoot().DescendantNodes(node => node is not BaseTypeDeclarationSyntax).OfType<BaseTypeDeclarationSyntax>())
            {
                // First declaration wins: a partial type spread over several files is compiled from
                // whichever one holds it, and eqc emits one module per type either way.
                _declaringFile.TryAdd(declaration.Identifier.ValueText, tree.FilePath);
            }
        }

        watch.Stop();
        return new InitializeResult(compilation.AssemblyName!, sources.Count, references.Count, (int)watch.ElapsedMilliseconds);
    }

    /// <summary>
    /// The theme the preview renders under, as the same JSON the SSR shell hands the client — so
    /// <c>materializeTheme</c> in the webview rebuilds exactly what a served page would have.
    /// <para>
    /// It is the framework BASELINE, not the app's own: the app selects its theme by calling
    /// <c>AddUI(…).UseTheme(…)</c> at startup, and reading that back would mean running the app's
    /// composition root. A preview under the baseline is honest and never wrong about the shapes;
    /// matching a rebranded palette is a later question, and a visible one.
    /// </para>
    /// <para>
    /// The baseline carries Material's colour roles as a record of its values, and a record is written as the
    /// server writes it for a page, with <see cref="eQuantic.UI.Server.Json.EqJson"/>, so a component that reads a
    /// role in the preview revives the record a served page would.
    /// </para>
    /// </summary>
    public string Theme() => eQuantic.UI.Web.ThemeBridge.SerializeJson(eQuantic.UI.Material.MaterialTheme.Instance,
        record => System.Text.Json.JsonSerializer.Serialize(record, record.GetType(), eQuantic.UI.Server.Json.EqJson.Options));

    /// <summary>
    /// Leaves out the files that take the place of calls in the app's own files: .NET's configuration binder writes one
    /// for <c>Configuration.Get&lt;T&gt;()</c>, and the request delegate generator another. An interceptor names the call
    /// it replaces by the content of the file the call is in, so it answers for the build that wrote it and for no
    /// buffer edited since, and a compilation that holds one emits only where the project has allowed its namespace.
    /// The calls stay the ones the app wrote, which is what each of them means.
    /// </summary>
    private static Compilation WithoutInterceptors(Compilation compilation) =>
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

    /// <summary>
    /// Reads an assembly with its XML documentation, so the inspector can describe a framework
    /// component and not only the developer's own.
    /// <para>
    /// It has to be done by hand because MSBuild hands eqc REF ASSEMBLIES — <c>obj/…/ref/X.dll</c> —
    /// and the documentation is written a directory above them, beside the implementation. Roslyn
    /// looks only next to the file it was given, finds nothing, and every framework symbol comes back
    /// undocumented. This is the whole reason turning on <c>GenerateDocumentationFile</c> was not by
    /// itself enough.
    /// </para>
    /// </summary>
    private static MetadataReference Documented(string assembly) =>
        MetadataReference.CreateFromFile(assembly, documentation: DocumentationBeside(assembly) is { } xml ? XmlDocumentationProvider.CreateFromFile(xml) : null);

    private static string? DocumentationBeside(string assemblyPath)
    {
        var beside = Path.ChangeExtension(assemblyPath, ".xml");
        if (File.Exists(beside)) return beside;

        // `obj/<cfg>/<tfm>/ref/X.dll` → `obj/<cfg>/<tfm>/X.xml`.
        var directory = Path.GetDirectoryName(assemblyPath);
        if (directory is null || !string.Equals(Path.GetFileName(directory), "ref", StringComparison.OrdinalIgnoreCase))
            return null;

        var parent = Path.GetDirectoryName(directory);
        if (parent is null) return null;

        var above = Path.Combine(parent, Path.GetFileNameWithoutExtension(assemblyPath) + ".xml");
        return File.Exists(above) ? above : null;
    }

    private List<string> ReadReferences(string? refsFile)
    {
        if (string.IsNullOrEmpty(refsFile) || !File.Exists(refsFile)) return [];
        var paths = File.ReadAllLines(refsFile).Select(line => line.Trim()).Where(path => path.Length > 0).ToList();
        // Before any is looked for: asking whether a network path is there already asks that network's server.
        foreach (var path in paths)
            if (!_access.AllowsReference(path)) throw PathAccess.Refusal(nameof(refsFile), path);
        return paths.Where(File.Exists).ToList();
    }

    /// <summary>
    /// The squiggles, spans and all — binding without transpiling, which is a fraction of a compile
    /// and can be asked while someone is still typing.
    /// </summary>
    public DesignMark[] Diagnose(string path, string text)
    {
        if (!_access.Allows(path)) throw PathAccess.Refusal(nameof(path), path);
        if (_compilation is null) throw new InvalidOperationException("initialize first");

        var tree = CSharpSyntaxTree.ParseText(text, Compiler.Services.ParseDefaults.Options, path: path);
        var compilation = Swap(_current!, tree);

        var marks = new List<DesignMark>();
        foreach (var diagnostic in compilation.GetSemanticModel(tree).GetDiagnostics())
        {
            if (diagnostic.Severity is not (DiagnosticSeverity.Error or DiagnosticSeverity.Warning)) continue;

            var span = diagnostic.Location.GetLineSpan();
            if (!span.IsValid) continue;

            var startLine = span.StartLinePosition.Line;
            var startColumn = span.StartLinePosition.Character;
            var endLine = span.EndLinePosition.Line;
            var endColumn = span.EndLinePosition.Character;
            // A zero-width span — an expected token, a missing brace — would underline nothing.
            if (endLine == startLine && endColumn <= startColumn) endColumn = startColumn + 1;

            marks.Add(new DesignMark(startLine, startColumn, endLine, endColumn,
                diagnostic.GetMessage(), diagnostic.Id,
                diagnostic.Severity == DiagnosticSeverity.Error));
        }

        return marks.ToArray();
    }

    /// <summary>
    /// What may be done with the node an origin names — see <see cref="OriginTier"/>.
    /// <para>
    /// This is computed, not guessed: the origin is an exact span, so the question "is there a loop
    /// or a conditional between this expression and the Build method it lives in" has a real answer
    /// from the syntax tree. Structural correlation could never answer it, which is why the tiers
    /// wait on origins rather than the other way round.
    /// </para>
    /// </summary>
    public OriginTier Classify(string path, string text, string origin)
    {
        if (!_access.Allows(path)) throw PathAccess.Refusal(nameof(path), path);
        if (!_access.Allows(PathAccess.FileOf(origin))) throw PathAccess.Refusal(nameof(origin), PathAccess.FileOf(origin));
        var parts = origin.Split('|');
        if (parts.Length != 3) return new OriginTier("foreign", "This element carries no readable origin.", null);

        // Another FILE is foreign before anything is parsed: the buffer in hand is not its source.
        if (!SamePath(parts[0], path))
        {
            var file = Path.GetFileName(parts[0]);
            return new OriginTier("foreign", $"Defined in {file}, which is not the file being previewed.", file);
        }

        var tree = CSharpSyntaxTree.ParseText(text, Compiler.Services.ParseDefaults.Options, path: path);
        var root = tree.GetRoot();
        var source = tree.GetText();

        var (line, character) = ParsePosition(parts[1]);
        if (line >= source.Lines.Count) return new OriginTier("foreign", "This origin is past the end of the file.", null);

        var position = source.Lines[line].Start + character;
        if (position > source.Length) return new OriginTier("foreign", "This origin is past the end of the file.", null);

        var node = root.FindToken(position).Parent;
        if (node is null) return new OriginTier("foreign", "Nothing in this file sits at that position.", null);

        // A LOCAL FUNCTION is its own member for this purpose: a node built there is written once and
        // reached by a call, exactly like a helper method.
        foreach (var ancestor in node.AncestorsAndSelf())
        {
            switch (ancestor)
            {
                case LocalFunctionStatementSyntax local:
                    return new OriginTier("foreign",
                        $"Built by the local function {local.Identifier.ValueText}(), not here.", local.Identifier.ValueText);

                case ForEachStatementSyntax:
                case ForStatementSyntax:
                case WhileStatementSyntax:
                case DoStatementSyntax:
                    return new OriginTier("derived",
                        "Built inside a loop — every repetition comes from this one expression, so there is no single row to move or delete.",
                        null);

                case IfStatementSyntax:
                case SwitchStatementSyntax:
                case SwitchExpressionSyntax:
                case ConditionalExpressionSyntax:
                    return new OriginTier("derived",
                        "Built inside a conditional — it exists only when that branch is taken.", null);

                case SimpleLambdaExpressionSyntax:
                case ParenthesizedLambdaExpressionSyntax:
                case AnonymousMethodExpressionSyntax:
                    return new OriginTier("derived",
                        "Built inside a callback — it exists only when that callback runs.", null);

                case MethodDeclarationSyntax method:
                    return method.Identifier.ValueText == "Build"
                        ? new OriginTier("literal", "Built unconditionally — safe to edit in place.", null)
                        : new OriginTier("foreign",
                            $"Built by {method.Identifier.ValueText}(), not by Build().", method.Identifier.ValueText);

                case PropertyDeclarationSyntax property:
                    return new OriginTier("foreign",
                        $"Built by the {property.Identifier.ValueText} property, not by Build().", property.Identifier.ValueText);
            }
        }

        return new OriginTier("foreign", "Built outside any member this tool can place.", null);
    }

    /// <summary>
    /// What the node an origin names IS, and what could be set on it.
    /// <para>
    /// Read from the semantic model rather than from a generated catalogue, because the question is
    /// about THIS call: which parameters it actually supplies, what it wrote for them, and which of
    /// the type's members the form it is written in can even reach. A catalogue answers "what does
    /// Button have"; the panel needs "what does this Button say, and what may I change".
    /// </para>
    /// </summary>
    public InspectResult? Inspect(string path, string text, string origin)
    {
        if (!_access.Allows(path)) throw PathAccess.Refusal(nameof(path), path);
        if (!_access.Allows(PathAccess.FileOf(origin))) throw PathAccess.Refusal(nameof(origin), PathAccess.FileOf(origin));
        if (_compilation is null) throw new InvalidOperationException("initialize first");

        // ONE resolution, shared with SetProperty. There were two, written weeks apart, and only one
        // of them got the getInnermostNodeForTie fix — so the panel kept naming a FormInput "Void"
        // long after the edit path had stopped doing it. Two copies of "which node is this" is two
        // answers to the same question.
        if (Locate(path, text, origin) is not var (_, _, construction, model) || construction is null) return null;

        var symbol = model.GetSymbolInfo(construction).Symbol as IMethodSymbol;
        if (symbol is null) return null;

        // A factory is a method NAMED like the type it returns; a constructor carries the type
        // itself. Both end at the same component — the difference is only what may be reached.
        var isFactory = construction is InvocationExpressionSyntax;
        var component = isFactory ? symbol.ReturnType : symbol.ContainingType;
        var initializer = (construction as BaseObjectCreationExpressionSyntax)?.Initializer;

        var arguments = Construction.ArgumentsOf(construction);

        var properties = new List<NodeProperty>();
        var covered = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < symbol.Parameters.Length; i++)
        {
            var parameter = symbol.Parameters[i];
            covered.Add(parameter.Name);
            // A child is STRUCTURE, not a value. Offering `child` as a text box invites editing a
            // whole subtree as a string, which is the one edit most likely to destroy something —
            // and the tree is navigated on the canvas, by clicking into it, not typed here.
            var written = arguments is null ? null : ArgumentFor(arguments.Value, parameter, i);
            if (EditedAs(parameter.Type, written?.Expression, model) is not { } edited) continue;

            properties.Add(new NodeProperty(
                parameter.Name,
                edited.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                written is null ? "unset" : "argument",
                written?.Expression.ToString(),
                true,
                null,
                OptionsFor(new PropertyContext(parameter.Name, edited, construction, written?.Expression, model)),
                ParameterSummary(parameter, component),
                MembersOf(written?.Expression as BaseObjectCreationExpressionSyntax, model)));
        }

        // Settable members the constructor did not already cover, INHERITED ONES INCLUDED: a Row's
        // Width and Height live on FlexNode and VisualNode, and GetMembers only answers for the type
        // it is asked about — so the first version of this listed none of the properties an author
        // most often reaches for. On a factory call there is no initializer to put them in, and
        // inventing one would rewrite the form the author chose.
        foreach (var property in Inherited(component).OfType<IPropertySymbol>())
        {
            if (!Writable(property)) continue;
            // The design stamp is the TOOL's, not the author's. Offering Origin as an editable
            // property would be the inspector inviting someone to edit its own scaffolding.
            if (property.Name is "Origin" or "OriginLabel") continue;
            if (!covered.Add(property.Name)) continue;

            var written = initializer?.Expressions
                .OfType<AssignmentExpressionSyntax>()
                .FirstOrDefault(a => a.Left.ToString() == property.Name);
            if (EditedAs(property.Type, written?.Right, model) is not { } edited) continue;

            // A `new X(…)` can always be given an initializer — the braces are how that form is
            // spelled, so adding them rewrites nothing. A FACTORY call cannot, and says why.
            var reachable = written is not null || initializer is not null || !isFactory;

            properties.Add(new NodeProperty(
                property.Name,
                edited.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                written is null ? "unset" : "initializer",
                written?.Right.ToString(),
                reachable,
                reachable
                    ? null
                    : "Set through an object initializer, which this factory call does not have. Rewriting it into `new` form is a change to how the file is authored, so it is not done for you.",
                OptionsFor(new PropertyContext(property.Name, edited, construction, written?.Right, model)),
                Summary(property)));
        }

        var (childCount, insertReason) = ChildrenList(symbol, arguments) switch
        {
            { } list => (list.Elements.Count, (string?)null),
            _ => (-1, InsertRefusal(symbol, arguments)),
        };

        var (siblingIndex, siblingCount) = Sibling(construction);

        return new InspectResult(
            component.Name,
            isFactory ? "factory" : "new",
            Summary(component),
            properties.ToArray(),
            childCount,
            insertReason,
            siblingIndex,
            siblingCount,
            Lists(symbol, arguments),
            EnclosingConstruction(construction) is { } parent
            && model.GetSymbolInfo(parent).Symbol is IMethodSymbol enclosing
            && IsLayered(enclosing.MethodKind == MethodKind.Constructor
                ? enclosing.ContainingType
                : enclosing.ReturnType));
    }

    /// <summary>
    /// Sets one property on the node an origin names, as a TEXT REPLACEMENT for the editor to apply.
    /// <para>
    /// Three shapes are supported and nothing else: replace an argument that is already written,
    /// add a named argument for a constructor parameter the call omitted, and replace a member in an
    /// object initializer that already exists. What is deliberately NOT here is form transformation —
    /// turning <c>Row(…)</c> into <c>new Row(…) { … }</c> so a field becomes editable would rewrite
    /// how the author's file is authored, and that is their decision, not the panel's.
    /// </para>
    /// </summary>
    public EditResult SetProperty(string path, string text, string origin, string property, string value)
    {
        if (!_access.Allows(path)) throw PathAccess.Refusal(nameof(path), path);
        if (!_access.Allows(PathAccess.FileOf(origin))) throw PathAccess.Refusal(nameof(origin), PathAccess.FileOf(origin));
        if (_compilation is null) throw new InvalidOperationException("initialize first");

        // The value is C# and goes into a C# file; a fragment that does not parse would be written
        // verbatim and break the document.
        var parsedValue = SyntaxFactory.ParseExpression(value);
        if (parsedValue.ContainsDiagnostics || parsedValue.ToString().Trim() != value.Trim())
            return EditResult.Refused($"'{value}' is not a C# expression.");

        var located = Locate(path, text, origin);
        if (located is not var (tree, source, construction, model) || construction is null)
            return EditResult.Refused("That element's origin does not name anything in this file.");

        if (model.GetSymbolInfo(construction).Symbol is not IMethodSymbol symbol)
            return EditResult.Refused("The compiler cannot resolve that construction.");

        var arguments = Construction.ArgumentsOf(construction);

        // `style.Padding` — a member of the value an argument carries. See SetNested.
        if (property.Split('.') is [var argumentName, var member])
        {
            return SetNested(source, arguments, symbol, argumentName, member, value, text, path, construction, origin);
        }

        // 1. An argument already written — replace just its expression, so trivia and the name colon
        //    survive untouched.
        var parameterIndex = -1;
        for (var i = 0; i < symbol.Parameters.Length; i++)
        {
            if (symbol.Parameters[i].Name == property) { parameterIndex = i; break; }
        }

        if (parameterIndex >= 0 && arguments is { } list
            && ArgumentFor(list, symbol.Parameters[parameterIndex], parameterIndex) is { } written)
        {
            return Replace(source, written.Expression.Span, value, text, path, construction, origin);
        }

        // 2. A member already in an object initializer.
        var initializer = (construction as BaseObjectCreationExpressionSyntax)?.Initializer;
        if (initializer?.Expressions.OfType<AssignmentExpressionSyntax>()
                .FirstOrDefault(a => a.Left.ToString() == property) is { } assignment)
        {
            return Replace(source, assignment.Right.Span, value, text, path, construction, origin);
        }

        // 3. A constructor parameter the call omitted — added NAMED, and placed before a trailing
        //    `children:` so the tree stays last, which is how every screen in the repo is written.
        if (parameterIndex >= 0)
        {
            var argumentList = Construction.ListOf(construction);

            var addition = $"{property}: {value}";

            // `new Row { AlignSelf = … }` has no argument list at all. Writing one is not a change of
            // form — it is the same `new`, with the arguments it was always allowed to take.
            if (argumentList is null)
            {
                return construction is ObjectCreationExpressionSyntax noParens
                    ? Insert(source, noParens.Type.Span.End, $"({addition})", text, path, construction, origin)
                    : EditResult.Refused($"'{property}' cannot be added to a call with no argument list.");
            }

            var existing = argumentList.Arguments;
            var children = existing.FirstOrDefault(a => a.NameColon?.Name.Identifier.ValueText == "children");

            if (children is not null)
            {
                return Insert(source, children.SpanStart, addition + ", ", text, path, construction, origin);
            }

            // Anchored on the CLOSING PAREN, never on the end of the construction: a construction that
            // carries an object initializer ends with `}`, and the argument would land inside the
            // braces. This tool creates that shape itself the moment it sets one property, so the very
            // next edit on the same node hit it.
            return existing.Count == 0
                ? Insert(source, argumentList.CloseParenToken.SpanStart, addition, text, path, construction, origin)
                : Insert(source, existing[^1].Span.End, ", " + addition, text, path, construction, origin);
        }

        // 4. A member of an initializer that is already there — appended, not invented.
        //
        // Without this, only the FIRST property of a `new` node could be set: the branch below adds
        // the braces, and every later one fell through to a refusal that also called it a factory
        // call. Setting two things on the same node is the ordinary case, not the edge one.
        if (construction is BaseObjectCreationExpressionSyntax open && open.Initializer is not null
            && Settable(symbol.ContainingType, property))
        {
            var last = open.Initializer.Expressions.LastOrDefault();
            return last is null
                ? Insert(source, open.Initializer.OpenBraceToken.Span.End, $" {property} = {value}", text, path, construction, origin)
                : Insert(source, last.Span.End, $", {property} = {value}", text, path, construction, origin);
        }

        // 5. A member of a `new X(…)` written without an initializer — so give it one.
        //
        // The fence was drawn in the wrong place. Rewriting a FACTORY call into `new Button("Save")
        // { … }` changes the form the author chose, and the factory surface exists precisely so
        // nobody writes one. But a construction ALREADY written with `new` has chosen that form: the
        // braces are how it is spelled, and adding them refuses nothing and rewrites nothing. Without
        // this, every property of every `new Box(…)` on the screen answered "not from here", which is
        // most of the properties on most of the screens in this repo.
        if (construction is BaseObjectCreationExpressionSyntax bare && bare.Initializer is null
            && Settable(symbol.ContainingType, property))
        {
            return Insert(source, Construction.InitializerPosition(bare),
                $" {{ {property} = {value} }}", text, path, construction, origin);
        }

        var component = symbol.ContainingType?.Name ?? "this component";
        return EditResult.Refused(construction is InvocationExpressionSyntax
            ? $"'{property}' is not a parameter of {component}, and this is a factory call, which has no "
              + "object initializer to set it in. Rewriting it into `new` form is a change to how the file "
              + "is authored, so it is not done for you."
            : $"'{property}' is neither a parameter nor a settable member of {component}.");
    }

    /// <summary>
    /// A member of a VALUE an argument carries — <c>style.Padding</c>, where <c>style</c> is the
    /// argument and <c>Padding</c> a member of the <c>BoxStyle</c> written into it.
    /// <para>
    /// This exists because the things an author most wants to change — padding, background, corner
    /// radius — are not on the node at all; they are on a <c>BoxStyle</c>, which is data rather than
    /// tree and therefore carries no origin of its own. Without descending one level, the panel could
    /// offer a Box's <c>gap</c> and nothing anyone came for.
    /// </para>
    /// <para>
    /// One level, and only into an initializer that already exists: the same fence as everywhere else
    /// in this phase. <c>BoxStyle</c> is the case it was built for, and it is a <c>readonly record
    /// struct</c> with no positional parameters, so every member of it is a plain add-or-replace with
    /// no ordinal arithmetic anywhere.
    /// </para>
    /// </summary>
    private EditResult SetNested(
        SourceText source, SeparatedSyntaxList<ArgumentSyntax>? arguments, IMethodSymbol symbol,
        string argumentName, string member, string value, string text, string path,
        SyntaxNode construction, string origin)
    {
        if (arguments is not { } list) return EditResult.Refused("That construction takes no arguments.");

        var index = -1;
        for (var i = 0; i < symbol.Parameters.Length; i++)
        {
            if (symbol.Parameters[i].Name == argumentName) { index = i; break; }
        }
        if (index < 0) return EditResult.Refused($"'{argumentName}' is not a parameter of {symbol.Name}.");

        if (ArgumentFor(list, symbol.Parameters[index], index)?.Expression is not BaseObjectCreationExpressionSyntax written)
            return EditResult.Refused($"'{argumentName}' is not written as a value this panel can edit in place.");

        // Written as `new BoxStyle()` with nothing in it — the braces are part of that same form.
        if (written.Initializer is null)
        {
            return Insert(source, Construction.InitializerPosition(written), $" {{ {member} = {value} }}", text, path, construction, origin);
        }

        var assignment = written.Initializer.Expressions
            .OfType<AssignmentExpressionSyntax>()
            .FirstOrDefault(a => a.Left.ToString() == member);

        if (assignment is not null)
            return Replace(source, assignment.Right.Span, value, text, path, construction, origin);

        // Appended to the initializer that is already there — never one invented for the purpose.
        var last = written.Initializer.Expressions.LastOrDefault();
        return last is null
            ? Insert(source, written.Initializer.OpenBraceToken.Span.End, $" {member} = {value}", text, path, construction, origin)
            : Insert(source, last.Span.End, $", {member} = {value}", text, path, construction, origin);
    }

    private EditResult Replace(
        SourceText source, Microsoft.CodeAnalysis.Text.TextSpan span, string value, string text, string path,
        SyntaxNode? node = null, string? origin = null) =>
        Guarded(source, [new(span, value)], text, path, Moved(source, span, value, node, origin));

    private EditResult Insert(
        SourceText source, int position, string value, string text, string path,
        SyntaxNode? node = null, string? origin = null) =>
        Replace(source, new Microsoft.CodeAnalysis.Text.TextSpan(position, 0), value, text, path, node, origin);

    /// <summary>
    /// Where the edited node ENDS UP when the edit happens INSIDE it.
    /// <para>
    /// An origin is a span, and an edit within a node changes the node's length: unsetting a member
    /// shortens it, so the span the caller is holding now runs past its end — and a span that
    /// overshoots resolves to the smallest node CONTAINING it, which is the parent. The panel would
    /// quietly start describing, and then editing, the container of the thing it was asked about.
    /// </para>
    /// <para>
    /// The start never moves (the edit is inside), so only the end shifts, by exactly the difference
    /// in length. Nothing is computed when the caller did not say which node it was editing.
    /// </para>
    /// </summary>
    private static string? Moved(
        SourceText source, Microsoft.CodeAnalysis.Text.TextSpan edit, string value, SyntaxNode? node, string? origin)
    {
        if (node is null || origin is null) return null;
        if (!node.Span.Contains(edit.Start)) return null;

        var after = source.Replace(edit, value);
        var end = node.Span.End + value.Length - edit.Length;
        return Where(after, Microsoft.CodeAnalysis.Text.TextSpan.FromBounds(node.SpanStart, Math.Max(node.SpanStart, end)), origin);
    }

    /// <summary>
    /// The edit, checked before it is offered: the whole file is re-parsed with the change applied,
    /// and if that introduces a C# error the file did not already have, the edit is refused instead
    /// of returned. A panel that writes a broken file and lets the preview report it has still
    /// broken the file. So is one that leaves a <c>new(…)</c> it did not write as another type (<see cref="Turned"/>).
    /// </summary>
    private EditResult Guarded(
        SourceText source, IReadOnlyList<TextChange> changes, string text, string path, string? movedTo = null,
        (TextSpan Element, TextSpan Landed)? carried = null)
    {
        var change = Joined(source, changes);
        var after = source.WithChanges(change);

        // Compared as a MULTISET of (code, message), never by count and never by position: an edit
        // shifts every line after it, and a file that already had an error would otherwise have that
        // error reported back as though this edit had caused it.
        var before = _compiler.GetLanguageErrors(text, path)
            .GroupBy(e => (e.Code, e.Message))
            .ToDictionary(g => g.Key, g => g.Count());

        var introduced = _compiler.GetLanguageErrors(after.ToString(), path)
            .GroupBy(e => (e.Code, e.Message))
            .Select(g => (g.Key, Added: g.Count() - (before.TryGetValue(g.Key, out var had) ? had : 0), First: g.First()))
            .FirstOrDefault(entry => entry.Added > 0);

        if (introduced.First is { } error)
        {
            return EditResult.Refused($"That would not compile: {error.Code} {error.Message}.");
        }

        if (Turned(path, source, after, changes, carried) is { } turned) return EditResult.Refused(turned);

        var start = source.Lines.GetLinePosition(change.Span.Start);
        var end = source.Lines.GetLinePosition(change.Span.End);
        return new EditResult(true, null, start.Line, start.Character, end.Line, end.Character, change.NewText!, movedTo);
    }

    /// <summary>
    /// Why an edit is refused that compiles and leaves a <c>new(…)</c> it did not write as another component, or null.
    /// <para>
    /// What a list infers its type from is everything it holds, and which constructor a call means is every argument of it, so
    /// an element that comes or goes can turn the <c>new(…)</c> beside it into another component, with nothing said (#3259).
    /// So can a move, one inside the element it carries, where a call around it means another method in its new place.
    /// The same generic of another argument is the same component, and follows what the edit wrote. One C# reads no type
    /// for, in a list that does not compile, was no component, so the edit that repairs the list is not asked about it.
    /// </para>
    /// </summary>
    private string? Turned(
        string path, SourceText source, SourceText after, IReadOnlyList<TextChange> changes, (TextSpan Element, TextSpan Landed)? carried)
    {
        var before = Bind(path, source);
        var kept = Written(before).Where(node => !changes.Any(change => change.Span.Contains(node.SpanStart))).ToArray();
        var inside = Inside(before, carried?.Element).ToArray();
        if (kept.Length + inside.Length == 0) return null;

        var now = Bind(path, after);
        var root = now.SyntaxTree.GetRoot();
        foreach (var (node, left) in kept.Select(node => (node, root.FindToken(After(node.SpanStart)).Parent as ImplicitObjectCreationExpressionSyntax))
                     .Concat(inside.Zip(Inside(now, carried?.Landed), (node, left) => (node, (ImplicitObjectCreationExpressionSyntax?)left))))
        {
            if (left is null || ReadType(before, node) is not { } was || ReadType(now, left) is not { } other) continue;
            if (!was.IsVisualNode() || SameType(was.OriginalDefinition, other.OriginalDefinition)) continue;

            var (name, next) = (Construction.NameOf(was, before, node.SpanStart) ?? was.Name, Construction.NameOf(other, now, left.SpanStart) ?? other.Name);
            return $"That would turn {Shortened(node.ToString())}, which is a {name}, into a {next}. Write its type first: new {name}(…).";
        }

        return null;

        int After(int start) =>
            start + changes.Where(change => change.Span.End <= start).Sum(change => change.NewText!.Length - change.Span.Length);

        static IEnumerable<ImplicitObjectCreationExpressionSyntax> Written(SemanticModel page) =>
            page.SyntaxTree.GetRoot().DescendantNodes().OfType<ImplicitObjectCreationExpressionSyntax>();

        // The one the element itself is was read in its new place already, and named there where C# reads another.
        static IEnumerable<ImplicitObjectCreationExpressionSyntax> Inside(SemanticModel page, TextSpan? element) =>
            element is { } span ? Written(page).Where(node => span.Contains(node.Span) && node.SpanStart != span.Start) : [];
    }

    /// <summary>The type C# reads for a construction, or null where it reads none, which it answers with an error type.</summary>
    private static ITypeSymbol? ReadType(SemanticModel model, SyntaxNode construction) =>
        model.GetTypeInfo(construction).Type is { TypeKind: not TypeKind.Error } type ? type : null;

    /// <summary>Whether two documents' types are one. Each has a compilation of its own, and a type of the app's is a symbol of
    /// each, so they are compared by what they are called in full.</summary>
    private static bool SameType(ITypeSymbol one, ITypeSymbol other) =>
        one.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) == other.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    /// <summary>
    /// ONE Photon frame of the page in <paramref name="path"/>, rendered by a child process.
    /// <para>
    /// The buffer's REAL compilation — not the eqc transpile — is emitted to a temp assembly and
    /// handed to <c>eqphoton</c>, which loads it, instantiates the page, and rasterizes it through
    /// the Reference backend (the engine's normative pixel source, the one the GPU parity gates are
    /// measured against). A child process, and not politeness: the page's <c>Build()</c> is the
    /// user's code, and a loop that never returns must take down something disposable, never the
    /// host that owns the preview. The timeout here is that promise.
    /// </para>
    /// </summary>
    public NativeFrameResult RenderNative(string path, string text, int width, int height, string? density)
    {
        if (!_access.Allows(path)) throw PathAccess.Refusal(nameof(path), path);
        if (width is < 1 or > PhotonRendererProcess.LargestSide || height is < 1 or > PhotonRendererProcess.LargestSide)
            return NativeFrameResult.Refused(
                $"A frame is between 1 and {PhotonRendererProcess.LargestSide} pixels on each side, not {width}x{height}.");
        if (_current is null) throw new InvalidOperationException("initialize first");

        var tree = CSharpSyntaxTree.ParseText(text, Compiler.Services.ParseDefaults.Options, path: path);
        var compilation = Swap(_current, tree);
        var model = compilation.GetSemanticModel(tree);

        // The page: the first non-abstract class in THIS file whose base chain reaches VisualNode.
        // Same question the web compile answers, asked of the semantic model rather than of eqc.
        INamedTypeSymbol? page = null;
        foreach (var declaration in tree.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>())
        {
            if (model.GetDeclaredSymbol(declaration) is not { IsAbstract: false } symbol) continue;
            if (!symbol.BaseType.IsVisualNode()) continue;
            page = symbol;
            break;
        }

        string? work = null;
        try
        {
            // The user's own, as .NET makes one: the project compiled into it is nobody else's to read.
            work = Directory.CreateTempSubdirectory("eqphoton-").FullName;

            // Emit FIRST, even when no page was found: a buffer with a broken base clause has no
            // resolvable component either, and "no component here" about a file that merely does not
            // compile sends the author hunting for the wrong problem.
            //
            // Emitted in DESIGN MODE: every node construction in the project's own sources is
            // rewritten to stamp the C# span that built it — the same identity the web canvas runs
            // on, which is what lets a click on the rendered frame land on a file and a selection.
            // Spans are computed against the PRISTINE compilation before any tree is replaced, so a
            // rewritten neighbour can never shift them.
            var rewritten = new List<(SyntaxTree Old, SyntaxTree New)>();
            foreach (var candidate in compilation.SyntaxTrees)
            {
                if (string.IsNullOrEmpty(candidate.FilePath)) continue;
                if (!candidate.FilePath.StartsWith(_projectDir, StringComparison.OrdinalIgnoreCase)) continue;
                if (candidate.FilePath.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}",
                        StringComparison.OrdinalIgnoreCase)) continue;

                var root = OriginRewriter.Rewrite(candidate, compilation.GetSemanticModel(candidate));
                if (root != candidate.GetRoot()) rewritten.Add((candidate, candidate.WithRootAndOptions(root, candidate.Options)));
            }
            foreach (var (oldTree, newTree) in rewritten) compilation = compilation.ReplaceSyntaxTree(oldTree, newTree);

            // The renderer loads the packs and the projects from the assemblies the app references, so the page is compiled
            // against those, and holds none of their source.
            if (_handed is { } handed && (handed.PackFiles.Count > 0 || handed.Projects.Count > 0))
                compilation = compilation.RemoveSyntaxTrees(compilation.SyntaxTrees.Where(candidate => handed.PackFiles.Contains(candidate.FilePath)))
                    .WithReferences(ProjectCompilationHelper.LoadReferences(_references, addStandardReferences: false));

            // A Program.cs of top-level statements, which is what the web template writes, compiles into a program and
            // never into a library. The renderer loads the page out of it and runs no entry point.
            if (compilation.SyntaxTrees.Any(candidate => candidate.GetRoot() is CompilationUnitSyntax unit
                    && unit.Members.Any(member => member is GlobalStatementSyntax)))
                compilation = compilation.WithOptions(compilation.Options.WithOutputKind(OutputKind.ConsoleApplication));

            // What a project allows itself is its build's to say, and the build has said it: the unsafe code a generator
            // writes, [LibraryImport]'s above all, and the warnings it silences. An [Experimental] API is one of those, a
            // warning that stops a compilation until the project says it means to, and every Photon app's Program.cs uses
            // one, which its SDK says for it. No warning stops a frame, so none is asked for.
            compilation = compilation.WithOptions(
                ((CSharpCompilationOptions)compilation.Options).WithAllowUnsafe(true).WithWarningLevel(0));

            var assemblyPath = Path.Combine(work, "page.dll");
            var emitted = compilation.Emit(assemblyPath);
            if (!emitted.Success)
            {
                var error = emitted.Diagnostics.FirstOrDefault(d => d.Severity == DiagnosticSeverity.Error);
                return NativeFrameResult.Refused(error is null
                    ? "The project did not compile."
                    : $"The project did not compile: {error.Id} {error.GetMessage()}");
            }

            if (page is null)
                return NativeFrameResult.Refused("This file declares no component — nothing here derives from VisualNode.");

            var renderer = PhotonRendererLocation.Find(
                _options.PhotonRenderer, typeof(DesignSession).Assembly.Location, AppContext.BaseDirectory);
            if (!File.Exists(renderer))
                return NativeFrameResult.Refused($"The Photon renderer is missing at {renderer}.");

            var pngPath = Path.Combine(work, "frame.png");
            var fullName = page.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
                .Replace("global::", "", StringComparison.Ordinal);

            var watch = Stopwatch.StartNew();
            using var child = Process.Start(PhotonRendererProcess.Start(
                renderer, assemblyPath, fullName, pngPath, width, height, density, _refsFile))!;

            // The whole reason this is a process: the user's Build() may never return, and nothing by the
            // deadline is an answer — "your page hung", said to the panel, with the host still alive
            // behind it.
            (bool Ended, string Output, string Error) run = default;
            try
            {
                run = ChildOutput.Read(child, _options.FrameDeadline);
            }
            finally
            {
                if (!run.Ended) child.Kill(entireProcessTree: true);
            }
            if (!run.Ended)
            {
                return NativeFrameResult.Refused(
                    $"`dotnet {Path.GetFileName(renderer)} --type {fullName}` did not finish within {_options.FrameDeadline.TotalSeconds.ToString("0.###", CultureInfo.InvariantCulture)} seconds: its Build() may not be returning.");
            }

            if (child.ExitCode != 0 || !File.Exists(pngPath))
            {
                var reason = run.Error.Trim();
                return NativeFrameResult.Refused(reason.Length > 0 ? reason : "The Photon renderer failed.");
            }

            var status = run.Output;
            watch.Stop();

            // The frame's hit map: every laid-out node that knows where it came from, in paint order.
            // Written by the child beside the PNG, because the child dies right after — a click later
            // cannot ask it anything, so everything a click needs travels with the frame.
            var nodesPath = Path.Combine(work, "nodes.json");
            var png = PhotonRendererProcess.ReadWritten(pngPath);
            var written = PhotonRendererProcess.ReadWritten(nodesPath);
            if (png is null || (written is null && File.Exists(nodesPath)))
                return NativeFrameResult.Refused("What the renderer wrote is not a frame.");
            NativeNode[]? nodes;
            try { nodes = written is null ? null : System.Text.Json.JsonSerializer.Deserialize<NativeNode[]>(written); }
            catch (System.Text.Json.JsonException) { return NativeFrameResult.Refused("What the renderer wrote is not a frame."); }

            return new NativeFrameResult(
                true,
                Convert.ToBase64String(png),
                width, height,
                status.Contains("\"text\":true", StringComparison.Ordinal),
                null,
                (int)watch.ElapsedMilliseconds,
                nodes);
        }
        // Whatever else stops a frame is said as one that was not drawn: the panel asked for a picture and shows a reason, and an
        // exception of the engine's own is neither (#3307).
        catch (Exception thrown) when (thrown is not OutOfMemoryException)
        {
            return NativeFrameResult.Refused($"The editor could not draw this screen: {thrown.GetType().Name}, {thrown.Message}");
        }
        finally
        {
            if (work is not null)
                try { Directory.Delete(work, recursive: true); } catch { /* temp cleanup is best-effort */ }
        }
    }

    /// <summary>
    /// The buffer an operation a host adds works on: parsed, with the construction <paramref name="origin"/> names and
    /// the project's semantic model. Null when the origin names another file or is not one.
    /// </summary>
    /// <exception cref="InvalidOperationException">The session was not initialized.</exception>
    public DesignDocument? Open(string path, string text, string origin)
    {
        if (!_access.Allows(path)) throw PathAccess.Refusal(nameof(path), path);
        if (!_access.Allows(PathAccess.FileOf(origin))) throw PathAccess.Refusal(nameof(origin), PathAccess.FileOf(origin));
        if (_current is null) throw new InvalidOperationException("initialize first");
        return Locate(path, text, origin) is { } located
            ? new DesignDocument(located.Tree, located.Source, located.Construction, located.Model)
            : null;
    }

    /// <summary>The construction an origin names, with the model that can answer for it.</summary>
    private (SyntaxTree Tree, SourceText Source, SyntaxNode? Construction, SemanticModel Model)? Locate(
        string path, string text, string origin)
    {
        var parts = origin.Split('|');
        if (parts.Length != 3 || !SamePath(parts[0], path)) return null;

        var source = SourceText.From(text);
        var model = Bind(path, source);

        return (model.SyntaxTree, source, Find(model.SyntaxTree, source, origin), model);
    }

    /// <summary>What C# makes of a document, among the project's own and the buffers the editor holds.</summary>
    private SemanticModel Bind(string path, SourceText text)
    {
        var tree = CSharpSyntaxTree.ParseText(text, Compiler.Services.ParseDefaults.Options, path: path);
        return Swap(_current!, tree).GetSemanticModel(tree);
    }

    /// <summary>
    /// The construction an origin names, in a tree already parsed.
    /// <para>
    /// Separate from <see cref="Locate"/> because an edit with two ends — moving a node from one
    /// container into another — has to resolve both in the SAME tree. Parsing twice gives two nodes
    /// that describe the same text and are not each other, so "is this the list it is already in?"
    /// answers no and the move writes a duplicate.
    /// </para>
    /// </summary>
    private static SyntaxNode? Find(SyntaxTree tree, SourceText source, string origin)
    {
        var parts = origin.Split('|');
        if (parts.Length != 3) return null;

        var (startLine, startCharacter) = ParsePosition(parts[1]);
        var (endLine, endCharacter) = ParsePosition(parts[2]);
        if (startLine >= source.Lines.Count || endLine >= source.Lines.Count) return null;

        var start = source.Lines[startLine].Start + startCharacter;
        var end = source.Lines[endLine].Start + endCharacter;
        if (start > source.Length || end > source.Length || end < start) return null;

        // getInnermostNodeForTie, and it is not a nicety. `card.Add(new FormInput(…))` gives the
        // ArgumentSyntax exactly the same span as the construction inside it, and FindNode's default
        // returns the OUTERMOST of a tie — so the walk up landed on `Add(…)`, whose symbol returns
        // void. The panel then introduced a FormInput as "Void" and offered to edit `child`, the
        // Add parameter. Every node that is a call's only argument had this.
        return tree.GetRoot()
            .FindNode(TextSpan.FromBounds(start, end), getInnermostNodeForTie: true)
            .AncestorsAndSelf()
            .FirstOrDefault(Construction.Is);
    }

    /// <summary>Where a node sits among its parent's declarative children, and how many there are —
    /// (-1, 0) when it is not an element of such a list, which is most nodes.</summary>
    private static (int Index, int Count) Sibling(SyntaxNode construction)
    {
        // The element is the construction itself: a collection expression holds expressions directly,
        // with no argument or wrapper in between.
        if (construction.Parent is not ExpressionElementSyntax element
            || element.Parent is not CollectionExpressionSyntax list)
        {
            return (-1, 0);
        }

        return (list.Elements.IndexOf(element), list.Elements.Count);
    }

    /// <summary>
    /// Moves a node up or down among its siblings.
    /// <para>
    /// The two elements swap places and everything BETWEEN them stays exactly where it is — the
    /// comma, the newline, the indentation. Rewriting the whole list from its element texts would be
    /// simpler and would silently discard any comment sitting between two children, which is a note
    /// someone left for a reason.
    /// </para>
    /// <para>
    /// The imperfection this leaves is worth naming: a comment written ABOVE a child stays with the
    /// position rather than travelling with the child. Moving the text and leaving the note is the
    /// lesser wrong of the two, and the alternative loses the note entirely.
    /// </para>
    /// </summary>
    public EditResult MoveChild(string path, string text, string origin, int delta)
    {
        if (!_access.Allows(path)) throw PathAccess.Refusal(nameof(path), path);
        if (!_access.Allows(PathAccess.FileOf(origin))) throw PathAccess.Refusal(nameof(origin), PathAccess.FileOf(origin));
        if (_compilation is null) throw new InvalidOperationException("initialize first");
        if (delta is not (-1 or 1)) return EditResult.Refused("A child moves one place at a time.");

        if (Locate(path, text, origin) is not var (_, source, construction, _) || construction is null)
            return EditResult.Refused("That element's origin does not name anything in this file.");

        if (construction.Parent is not ExpressionElementSyntax element
            || element.Parent is not CollectionExpressionSyntax list)
        {
            return EditResult.Refused(
                "This node is not an element of a [ … ] list, so there is no order to move it within.");
        }

        var index = list.Elements.IndexOf(element);
        var target = index + delta;
        if (target < 0 || target >= list.Elements.Count)
        {
            return EditResult.Refused(delta < 0 ? "It is already first." : "It is already last.");
        }

        return Reorder(source, list, index, target, text, path, origin);
    }

    /// <summary>
    /// Puts a node at a given position among its siblings, however far that is.
    /// <para>
    /// The one-place move is this with a target one step away. A drag needs the general form: a child
    /// dropped three positions down is one gesture and must be one edit, not three swaps and three
    /// entries in the undo stack.
    /// </para>
    /// <para>
    /// <paramref name="index"/> is the GAP the node was dropped into, counted the way
    /// <see cref="InsertChild"/> counts one: 0 is before the first child and <c>Count</c> is after the
    /// last. Where the node ends up is one less whenever it travelled downwards, because taking it out
    /// of its old place closes that gap — arithmetic that belongs here, where a test can reach it,
    /// rather than in a pointer handler where it can only be found by dragging things about.
    /// </para>
    /// </summary>
    public EditResult ReorderChild(string path, string text, string origin, int index)
    {
        if (!_access.Allows(path)) throw PathAccess.Refusal(nameof(path), path);
        if (!_access.Allows(PathAccess.FileOf(origin))) throw PathAccess.Refusal(nameof(origin), PathAccess.FileOf(origin));
        if (_compilation is null) throw new InvalidOperationException("initialize first");

        if (Locate(path, text, origin) is not var (_, source, construction, _) || construction is null)
            return EditResult.Refused("That element's origin does not name anything in this file.");

        if (construction.Parent is not ExpressionElementSyntax element
            || element.Parent is not CollectionExpressionSyntax list)
        {
            return EditResult.Refused(
                "This node is not an element of a [ … ] list, so there is no order to move it within.");
        }

        if (index < 0 || index > list.Elements.Count)
            return EditResult.Refused($"There are {list.Elements.Count} children, so there is no gap {index}.");

        var from = list.Elements.IndexOf(element);
        var to = index > from ? index - 1 : index;
        // The gap before itself and the gap after itself are both "where it already is". Dropping a
        // node back where it started is not an edit, and writing the file to say so would put a
        // no-op in the undo stack.
        if (to == from) return EditResult.Refused("It is already there.");

        return Reorder(source, list, from, to, text, path, origin);
    }

    /// <summary>Moves an element within its list, as <see cref="WrittenList.Reordered"/> writes it, and says where the
    /// node landed: an origin the caller was holding now names the sibling it was swapped with.</summary>
    private EditResult Reorder(
        SourceText source, CollectionExpressionSyntax list, int from, int to, string text, string path,
        string origin)
    {
        var (change, offset) = new WrittenList(source, list).Reordered(from, to);
        var landed = new TextSpan(change.Span.Start + offset, list.Elements[from].Span.Length);
        return Guarded(source, [change], text, path, Where(source.WithChanges(change), landed, origin));
    }

    /// <summary>An origin string for a span, keeping the SPELLING of the path the caller sent — the
    /// editor matches origins as strings, and a path normalised on the way through would come back as
    /// a node it does not recognise.</summary>
    private static string Where(SourceText source, TextSpan span, string origin)
    {
        // Clamped rather than trusted: this is arithmetic over a text that was just rewritten, and a
        // span past the end would throw where the whole point is to hand back a coordinate.
        var start = source.Lines.GetLinePosition(Math.Clamp(span.Start, 0, source.Length));
        var end = source.Lines.GetLinePosition(Math.Clamp(span.End, 0, source.Length));
        return $"{origin.Split('|')[0]}|{start.Line}:{start.Character}|{end.Line}:{end.Character}";
    }

    /// <summary>
    /// Moves a node out of one container's children and into another's.
    /// <para>
    /// A reorder cannot express this: the node leaves one list and joins a different one, which is a
    /// removal and an insertion. They are written as ONE replacement spanning both — not because the
    /// region between them is interesting, but because one span is one <c>WorkspaceEdit</c> and
    /// therefore one Ctrl+Z, and because two edits into the same document raise an ordering question
    /// that this simply does not have.
    /// </para>
    /// <para>
    /// The moved text, its comments included, is re-indented to its new depth, and a <c>new(…)</c> names its type where the
    /// list it joins says another. It is otherwise carried across verbatim — which is what makes the compile guard the real fence here: a node written
    /// against a local of the method it came from stops compiling in its new home, and the refusal
    /// quotes the compiler rather than inventing a rule.
    /// </para>
    /// </summary>
    public EditResult MoveAcross(string path, string text, string origin, string target, int index)
    {
        if (!_access.Allows(path)) throw PathAccess.Refusal(nameof(path), path);
        if (!_access.Allows(PathAccess.FileOf(origin))) throw PathAccess.Refusal(nameof(origin), PathAccess.FileOf(origin));
        if (!_access.Allows(PathAccess.FileOf(target))) throw PathAccess.Refusal(nameof(target), PathAccess.FileOf(target));
        if (_compilation is null) throw new InvalidOperationException("initialize first");

        if (!SamePath(origin.Split('|')[0], target.Split('|')[0]))
        {
            return EditResult.Refused(
                "That container is written in another file. Moving a node between files would edit two "
                + "of them at once, which is not done for you.");
        }

        if (Locate(path, text, origin) is not var (tree, source, construction, model) || construction is null)
            return EditResult.Refused("That element's origin does not name anything in this file.");

        if (construction.Parent is not ExpressionElementSyntax element
            || element.Parent is not CollectionExpressionSyntax from)
        {
            return EditResult.Refused(
                "This node is not an element of a [ … ] list, so there is nothing to move it out of.");
        }

        // The same tree, so the two ends of this edit are comparable as nodes rather than as text.
        if (Find(tree, source, target) is not { } container)
            return EditResult.Refused("That container's origin does not name anything in this file.");

        if (model.GetSymbolInfo(container).Symbol is not IMethodSymbol symbol)
            return EditResult.Refused("The compiler cannot resolve that container.");

        var arguments = Construction.ArgumentsOf(container);

        if (ChildrenList(symbol, arguments) is not { } into)
        {
            return EditResult.Refused(InsertRefusal(symbol, arguments)
                ?? $"{symbol.Name} does not take a list of children.");
        }

        if (into == from)
            return EditResult.Refused("It is already in that list — that is a reorder, not a move.");

        // Into its own subtree the node would have to contain itself. The syntax says so before any
        // of the text arithmetic below could produce something incoherent.
        if (element.Span.Contains(container.Span))
            return EditResult.Refused("A node cannot be moved inside itself.");

        var (leaving, joining) = (new WrittenList(source, from), new WrittenList(source, into));
        var moved = leaving.Take(from.Elements.IndexOf(element), joining, index);
        var (changes, after, landed) = Placed(moved);

        // The list a `new(…)` leaves is what said its type. Where C# reads another in its new place, or none, the text names it.
        if (construction is ImplicitObjectCreationExpressionSyntax && ReadType(model, construction) is { } type
            && !(Bind(path, after) is var there && there.SyntaxTree.GetRoot().FindToken(landed.Start).Parent is { } read
                 && ReadType(there, read) is { } reads && SameType(type, reads)))
        {
            if (Construction.NameOf(type, model, into.SpanStart) is not { } name)
                return EditResult.Refused("That element's type is said by the list it is in, and has no name where it would go.");

            (changes, after, landed) = Placed(moved with { Node = Construction.Naming(moved.Node, name) });
        }

        return Guarded(source, changes, text, path, Where(after, landed, origin), (element.Span, landed));

        // The re-indented text is what actually gets WRITTEN, so it is what the landed span has to be
        // measured against. Measuring the original overshoots by exactly the indentation the move
        // removed, and an origin that overshoots resolves to the smallest node containing it — the
        // new parent. The panel would then edit the container the node was just dropped into.
        (TextChange[] Changes, SourceText After, TextSpan Landed) Placed(WrittenElement written)
        {
            var (addition, offset) = joining.With(index, written);
            var both = leaving.Without(from.Elements.IndexOf(element)).Append(addition).ToArray();
            var start = addition.Span.Start + offset + both
                .Where(other => other.Span.End <= addition.Span.Start && other != addition)
                .Sum(other => other.NewText!.Length - other.Span.Length);
            return (both, source.WithChanges(Joined(source, both)), new TextSpan(start, written.Node.Length));
        }
    }

    /// <summary>
    /// Several changes as ONE replacement covering them all, with what stands between them reproduced exactly: one span is
    /// one <c>WorkspaceEdit</c>, and so one Ctrl+Z.
    /// </summary>
    private static TextChange Joined(SourceText source, IReadOnlyList<TextChange> changes)
    {
        var ordered = changes.OrderBy(change => change.Span.Start).ToArray();
        var region = TextSpan.FromBounds(ordered[0].Span.Start, ordered[^1].Span.End);
        var length = region.Length + ordered.Sum(change => change.NewText!.Length - change.Span.Length);
        return new TextChange(region, source.WithChanges(ordered).ToString(new TextSpan(region.Start, length)));
    }

    /// <summary>
    /// Duplicates a node in place — the copy lands immediately after it, in the same list.
    /// <para>
    /// The commonest gesture in any editor, and the one this had no answer for: building a second row
    /// like the first meant picking it out of a palette and setting every property again. The text is
    /// copied verbatim and re-indented to nothing, because it stays at exactly the depth it was.
    /// </para>
    /// <para>
    /// It answers with the COPY's origin, so what you get selected is the thing you just made rather
    /// than the thing you copied.
    /// </para>
    /// </summary>
    public EditResult DuplicateChild(string path, string text, string origin)
    {
        if (!_access.Allows(path)) throw PathAccess.Refusal(nameof(path), path);
        if (!_access.Allows(PathAccess.FileOf(origin))) throw PathAccess.Refusal(nameof(origin), PathAccess.FileOf(origin));
        if (_compilation is null) throw new InvalidOperationException("initialize first");

        if (Locate(path, text, origin) is not var (_, source, construction, _) || construction is null)
            return EditResult.Refused("That element's origin does not name anything in this file.");

        if (construction.Parent is not ExpressionElementSyntax element
            || element.Parent is not CollectionExpressionSyntax list)
        {
            return EditResult.Refused(
                "This node is not an element of a [ … ] list, so there is nowhere to put a copy of it.");
        }

        var copy = new WrittenElement(source.ToString(element.Span));
        var (change, offset) = new WrittenList(source, list).With(list.Elements.IndexOf(element) + 1, copy);
        return Guarded(
            source, [change], text, path,
            Where(source.WithChanges(change), new TextSpan(change.Span.Start + offset, copy.Node.Length), origin));
    }

    /// <summary>
    /// Removes a node from its parent's children.
    /// <para>
    /// The element goes with its comments and ONE separator — the comma after it, or the comma before it when
    /// it is the last. Taking the element alone leaves a stray comma; taking both leaves a hole.
    /// </para>
    /// </summary>
    public EditResult RemoveChild(string path, string text, string origin)
    {
        if (!_access.Allows(path)) throw PathAccess.Refusal(nameof(path), path);
        if (!_access.Allows(PathAccess.FileOf(origin))) throw PathAccess.Refusal(nameof(origin), PathAccess.FileOf(origin));
        if (_compilation is null) throw new InvalidOperationException("initialize first");

        if (Locate(path, text, origin) is not var (_, source, construction, _) || construction is null)
            return EditResult.Refused("That element's origin does not name anything in this file.");

        if (construction.Parent is not ExpressionElementSyntax element
            || element.Parent is not CollectionExpressionSyntax list)
        {
            return EditResult.Refused("This node is not an element of a [ … ] list, so there is nothing to remove it from.");
        }

        // The node itself GOES, so there is no origin to answer with.
        return Guarded(source, new WrittenList(source, list).Without(list.Elements.IndexOf(element)), text, path);
    }

    /// <summary>
    /// Removes the element at a position of a named list.
    /// <para>
    /// Addressed by INDEX rather than by origin, because the things in a list are not all nodes: a
    /// <c>GridTrack</c> is data, it never renders, so nothing on the canvas carries its span. The
    /// panel points at the container and says which one.
    /// </para>
    /// </summary>
    public EditResult RemoveAt(string path, string text, string origin, string list, int index)
    {
        if (!_access.Allows(path)) throw PathAccess.Refusal(nameof(path), path);
        if (!_access.Allows(PathAccess.FileOf(origin))) throw PathAccess.Refusal(nameof(origin), PathAccess.FileOf(origin));
        if (_compilation is null) throw new InvalidOperationException("initialize first");

        if (Locate(path, text, origin) is not var (_, source, construction, model) || construction is null)
            return EditResult.Refused("That element's origin does not name anything in this file.");

        if (model.GetSymbolInfo(construction).Symbol is not IMethodSymbol symbol)
            return EditResult.Refused("The compiler cannot resolve that construction.");

        var arguments = Construction.ArgumentsOf(construction);

        if (ListArgument(symbol, arguments, list) is not { } written)
            return EditResult.Refused($"This {symbol.Name} has no `{list}: [ … ]` written on it.");

        if (index < 0 || index >= written.Elements.Count)
            return EditResult.Refused($"`{list}` has {written.Elements.Count} entries, so there is no {index}.");

        var change = Joined(source, new WrittenList(source, written).Without(index));
        return Replace(source, change.Span, change.NewText!, text, path, construction, origin);
    }

    /// <summary>
    /// What a palette can offer, and the smallest call of each that compiles.
    /// <para>
    /// Derived from the factory surface in the COMPILATION rather than from a list someone typed:
    /// the surface is generated for the app's own components too, so a hand-written list would be
    /// permanently one component behind whatever the developer just wrote.
    /// </para>
    /// <para>
    /// A component whose required parameters cannot be filled with a literal is simply not offered.
    /// Refusing to guess is the point — a palette that inserts something not compiling has broken the
    /// file to show a menu.
    /// </para>
    /// </summary>
    public PaletteEntry[] Palette(string? path = null, string? text = null, string? origin = null, string? list = null)
    {
        if (!_access.Allows(path)) throw PathAccess.Refusal(nameof(path), path);
        if (!_access.Allows(PathAccess.FileOf(origin))) throw PathAccess.Refusal(nameof(origin), PathAccess.FileOf(origin));
        if (_current is null) throw new InvalidOperationException("initialize first");

        // A list of DATA is offered its own type's ways of being written, not the component surface:
        // `columns: [ … ]` takes GridTracks, and offering it a Button would be a palette that has not
        // read the signature it is filling in.
        if (ElementType(path, text, origin, list) is { } element && !element.IsVisualNode())
            return ValuePalette(element);

        // The app's OWN components first: they are generated into an `AppUI` surface exactly like the
        // framework's, they are what the developer was writing a minute ago, and a palette that only
        // offered the framework would be a palette that cannot build this app's screens.
        var surfaces = AppSurfaces(_current).Select(type => (Type: type, Source: "app")).ToList();
        if (_current.GetTypeByMetadataName("eQuantic.UI.Components.UI") is { } framework)
            surfaces.Add((framework, "framework"));

        var entries = new List<(PaletteEntry Entry, int Rank)>();
        foreach (var (surface, source) in surfaces)
        {
            foreach (var method in surface.GetMembers().OfType<IMethodSymbol>())
            {
                if (!method.IsStatic || method.DeclaredAccessibility != Accessibility.Public) continue;
                if (!method.ReturnType.IsVisualNode()) continue;
                if (Snippet(method) is not { } snippet) continue;

                entries.Add((new PaletteEntry(method.Name, snippet, Summary(method.ReturnType), source),
                    source == "app" ? 0 : 1));
            }
        }

        // What the host registered follows, each source after the one before it. Its entries are offered for a
        // list of components only, as the framework's are.
        for (var index = 0; index < _paletteSources.Length; index++)
        {
            var rank = 2 + index;
            entries.AddRange(_paletteSources[index].Entries(_current).Select(entry => (entry, rank)));
        }

        // Distinct BEFORE ordering and with the app's entries first, so a name the app defines is the
        // app's own — which is what the generated `global using static` does in the file too.
        return entries
            .DistinctBy(e => e.Entry.Name)
            .OrderBy(e => e.Rank)
            .ThenBy(e => e.Entry.Name, StringComparer.Ordinal)
            .Select(e => e.Entry)
            .ToArray();
    }

    /// <summary>
    /// The smallest call of a factory that compiles, or null when one cannot be written. A list of components is
    /// written empty even where the call could leave it out: a container is added to be filled, and an edit goes
    /// into a list the file writes (<see cref="ListArgument"/>), never into one it does not.
    /// </summary>
    private static string? Snippet(IMethodSymbol factory, string? call = null)
    {
        var arguments = new List<string>();
        foreach (var parameter in factory.Parameters)
        {
            if (ElementOf(parameter.Type).IsVisualNode() && TakesACollectionExpression(parameter.Type))
            {
                // A symbol's name has no `@`, which a parameter called by a keyword is written with.
                var name = SyntaxFacts.GetKeywordKind(parameter.Name) == SyntaxKind.None ? parameter.Name : "@" + parameter.Name;
                arguments.Add($"{name}: []");
                continue;
            }

            if (parameter.HasExplicitDefaultValue || parameter.IsParams) continue;

            // A constructor's own Name is ".ctor", so a value takes its type's name. A factory is
            // already named after what it builds — and taking its CONTAINING type there named every
            // component after the surface it lives on: `Button("UI")`, `Card(Text("AppUI"))`.
            var named = factory.MethodKind == MethodKind.Constructor
                ? factory.ContainingType?.Name ?? factory.Name
                : factory.Name;

            var literal = Literal(parameter.Type, named);
            if (literal is null) return null;
            arguments.Add(literal);
        }

        return $"{call ?? factory.Name}({string.Join(", ", arguments)})";
    }

    /// <summary>What a list's elements are: an array's, or those of a type with one type argument.</summary>
    private static ITypeSymbol? ElementOf(ITypeSymbol? type) => type switch
    {
        IArrayTypeSymbol array => array.ElementType,
        INamedTypeSymbol { TypeArguments: [var single] } => single,
        _ => null,
    };

    /// <summary>
    /// Whether <c>[]</c> can be written for a type of one element type. A callback that answers a component has one
    /// too (<c>Func&lt;VisualNode&gt;</c>), so the type itself is asked: an array, an interface a list is read
    /// through, or a collection C# can create and add to.
    /// </summary>
    private static bool TakesACollectionExpression(ITypeSymbol type) => type switch
    {
        IArrayTypeSymbol array => array.Rank == 1,
        INamedTypeSymbol { TypeKind: TypeKind.Interface } face => face.OriginalDefinition.SpecialType is
            SpecialType.System_Collections_Generic_IEnumerable_T
            or SpecialType.System_Collections_Generic_IReadOnlyCollection_T
            or SpecialType.System_Collections_Generic_IReadOnlyList_T
            or SpecialType.System_Collections_Generic_ICollection_T
            or SpecialType.System_Collections_Generic_IList_T,
        INamedTypeSymbol { IsAbstract: false } collection =>
            collection.InstanceConstructors.Any(constructor =>
                constructor is { DeclaredAccessibility: Accessibility.Public, Parameters.IsEmpty: true })
            && collection.AllInterfaces.Any(face =>
                face.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_ICollection_T),
        _ => false,
    };

    /// <summary>
    /// A literal for a required parameter. Deliberately narrow: a type this cannot write is a
    /// component the palette does not offer, which is better than offering one that will not compile.
    /// </summary>
    private static string? Literal(ITypeSymbol type, string componentName)
    {
        var bare = type is INamedTypeSymbol { Name: "Nullable" } nullable && nullable.TypeArguments.Length == 1
            ? nullable.TypeArguments[0]
            : type;

        // A child slot gets something VISIBLE. An empty Box inside a Card is indistinguishable from
        // the insert having done nothing at all.
        //
        // A node-typed slot is not always a slot for ANY node: `EmptyState(Icon icon, …)` and
        // `IconButton(Icon glyph, …)` name the concrete node they draw, so a Text placeholder does
        // not compile there. The placeholder follows the DECLARED type — the same rule, read one
        // level more carefully.
        if (bare.IsVisualNode())
        {
            return bare.Name switch
            {
                "Icon" => "Icon(Icons.Info)",
                _ => $"Text(\"{componentName}\")",
            };
        }

        if (bare.TypeKind == TypeKind.Enum)
        {
            var first = bare.GetMembers().OfType<IFieldSymbol>().FirstOrDefault(f => f.HasConstantValue);
            return first is null ? null : $"{bare.Name}.{first.Name}";
        }

        return bare.SpecialType switch
        {
            SpecialType.System_String => $"\"{componentName}\"",
            SpecialType.System_Boolean => "false",
            SpecialType.System_Int32 or SpecialType.System_Int64 or SpecialType.System_Int16 => "0",
            SpecialType.System_Single or SpecialType.System_Double or SpecialType.System_Decimal => "0",
            _ => null,
        };
    }

    /// <summary>
    /// Inserts a child into a declarative <c>children: [ … ]</c> at a position.
    /// <para>
    /// Anchored on an ELEMENT's span, never on the brackets: the list is written multi-line with a
    /// trailing comma in every screen in this repo, and a naive splice before the <c>]</c> lands
    /// after that comma and produces a list with a hole in it. Inserting after element N-1 puts the
    /// text exactly where a person would have typed it.
    /// </para>
    /// </summary>
    public EditResult InsertChild(
        string path, string text, string origin, int index, string snippet, string? list = null)
    {
        if (!_access.Allows(path)) throw PathAccess.Refusal(nameof(path), path);
        if (!_access.Allows(PathAccess.FileOf(origin))) throw PathAccess.Refusal(nameof(origin), PathAccess.FileOf(origin));
        if (_compilation is null) throw new InvalidOperationException("initialize first");

        var parsed = SyntaxFactory.ParseExpression(snippet);
        if (parsed.ContainsDiagnostics) return EditResult.Refused($"'{snippet}' is not a C# expression.");

        if (Locate(path, text, origin) is not var (_, source, construction, model) || construction is null)
            return EditResult.Refused("That element's origin does not name anything in this file.");

        if (model.GetSymbolInfo(construction).Symbol is not IMethodSymbol symbol)
            return EditResult.Refused("The compiler cannot resolve that container.");

        var arguments = Construction.ArgumentsOf(construction);

        var named = list ?? "children";
        if (ListArgument(symbol, arguments, named) is not { } children)
        {
            return EditResult.Refused(named == "children"
                ? InsertRefusal(symbol, arguments) ?? $"{symbol.Name} does not take a list of children."
                : $"This {symbol.Name} has no `{named}: [ … ]` written on it.");
        }

        // Indented like the element it lands beside, so the new line reads as one the author wrote
        // rather than one a tool dropped in.
        var (change, _) = new WrittenList(source, children).With(index, new WrittenElement(snippet));
        return Replace(source, change.Span, change.NewText!, text, path, construction, origin);
    }

    /// <summary>What a named list's elements are, when the caller named one and it resolves.</summary>
    private ITypeSymbol? ElementType(string? path, string? text, string? origin, string? list)
    {
        if (path is null || text is null || origin is null || list is null) return null;
        if (Locate(path, text, origin) is not var (_, _, construction, model) || construction is null) return null;
        if (model.GetSymbolInfo(construction).Symbol is not IMethodSymbol symbol) return null;

        return ElementOf(symbol.Parameters.FirstOrDefault(p => p.Name == list)?.Type);
    }

    /// <summary>
    /// The ways a VALUE is written: its own static factories, and target-typed <c>new(…)</c>.
    /// <para>
    /// The framework deliberately gives value records no factory of their own — they are data, and
    /// data reads fine as <c>new(…)</c> inside a list whose type is already known. So this reads the
    /// type rather than a surface, which is also why it works for a record the app just defined.
    /// </para>
    /// </summary>
    private static PaletteEntry[] ValuePalette(ITypeSymbol type)
    {
        // A list of strings or of numbers is offered a VALUE, not the type's static surface. Scanning
        // `string` for static members returning string offers Concat, Copy, Empty, Format, Intern and
        // Join — none of which is what anyone adding an item to a list meant.
        if (type.SpecialType != SpecialType.None)
        {
            return Literal(type, type.Name) is { } literal
                ? [new PaletteEntry(type.Name, literal, null, "value")]
                : [];
        }

        var entries = new List<PaletteEntry>();

        foreach (var member in type.GetMembers())
        {
            if (!member.IsStatic || member.DeclaredAccessibility != Accessibility.Public) continue;

            switch (member)
            {
                case IMethodSymbol method when method.MethodKind == MethodKind.Ordinary
                                               && SymbolEqualityComparer.Default.Equals(method.ReturnType, type)
                                               && Snippet(method, $"{type.Name}.{method.Name}") is { } call:
                    entries.Add(new PaletteEntry($"{type.Name}.{method.Name}", call, Summary(method), "value"));
                    break;

                // `GridTrack.Auto` — a whole value with no call at all.
                case IPropertySymbol property when SymbolEqualityComparer.Default.Equals(property.Type, type):
                    entries.Add(new PaletteEntry(
                        $"{type.Name}.{property.Name}", $"{type.Name}.{property.Name}", Summary(property), "value"));
                    break;

                case IFieldSymbol field when SymbolEqualityComparer.Default.Equals(field.Type, type):
                    entries.Add(new PaletteEntry(
                        $"{type.Name}.{field.Name}", $"{type.Name}.{field.Name}", Summary(field), "value"));
                    break;
            }
        }

        foreach (var constructor in (type as INamedTypeSymbol)?.InstanceConstructors ?? [])
        {
            if (constructor.DeclaredAccessibility != Accessibility.Public) continue;
            if (constructor.Parameters.Length == 0) continue;
            if (Snippet(constructor, "new") is not { } call) continue;

            entries.Add(new PaletteEntry($"new {type.Name}(…)", call, Summary(type), "value"));
        }

        return entries.DistinctBy(entry => entry.Snippet).OrderBy(entry => entry.Name, StringComparer.Ordinal).ToArray();
    }

    /// <summary>
    /// The app's own generated factory surfaces — every static <c>AppUI</c> the compilation declares.
    /// <para>
    /// Its namespace is the shortest one the app's components share, so it cannot be looked up by a
    /// fixed metadata name. Only the compilation's OWN assembly is walked: a referenced library's
    /// components reach this app through its own surface, not through a class this palette invented.
    /// </para>
    /// </summary>
    private static IEnumerable<INamedTypeSymbol> AppSurfaces(Compilation compilation)
    {
        var pending = new Queue<INamespaceSymbol>();
        pending.Enqueue(compilation.Assembly.GlobalNamespace);

        while (pending.Count > 0)
        {
            var space = pending.Dequeue();
            foreach (var nested in space.GetNamespaceMembers()) pending.Enqueue(nested);
            foreach (var type in space.GetTypeMembers("AppUI"))
            {
                if (type.IsStatic) yield return type;
            }
        }
    }

    /// <summary>
    /// Whether a component paints its children in LAYERS — a <c>Stack</c>, where spec A3 makes paint
    /// order the child order.
    /// <para>
    /// Asked of the compilation rather than matched on a name in the author's file: the type resolves
    /// through the semantic model or the answer is simply no. It is what tells the canvas that a caret
    /// between two children would mark a place that does not exist, and the panel that "move up"
    /// means "send backward" there.
    /// </para>
    /// </summary>
    private bool IsLayered(ITypeSymbol? type)
    {
        if (type is null || _current is null) return false;
        if (_current.GetTypeByMetadataName("eQuantic.UI.Primitives.Stack") is not { } stack) return false;

        for (var current = type; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current, stack)) return true;
        }
        return false;
    }

    /// <summary>The construction a node's own list belongs to — its parent in the tree as WRITTEN.</summary>
    private static SyntaxNode? EnclosingConstruction(SyntaxNode construction) =>
        construction.Parent is ExpressionElementSyntax { Parent: CollectionExpressionSyntax list }
            ? list.Ancestors().FirstOrDefault(Construction.Is)
            : null;

    /// <summary>One line, and not a long one: this is a label in a panel, not the source of record.</summary>
    private static string Shortened(string text)
    {
        var single = string.Join(' ', text.Split('\n').Select(line => line.Trim()));
        return single.Length <= 60 ? single : single[..57] + "…";
    }

    /// <summary>
    /// The declarative <c>children: [ … ]</c> of a container call, or null when there is not one.
    /// <para>
    /// A collection expression is the ONLY shape an insertion can be spliced into safely: its
    /// elements are a list with real spans, so a new one goes between two of them without touching
    /// anything else. The other two shapes a container is written in — a collection initializer, and
    /// <c>.Add(…)</c> statements — are not lists at all in the place that matters, and inserting into
    /// them is statement-level dataflow.
    /// </para>
    /// </summary>
    private static CollectionExpressionSyntax? ListArgument(
        IMethodSymbol symbol, SeparatedSyntaxList<ArgumentSyntax>? arguments, string name)
    {
        if (arguments is not { } list) return null;

        for (var i = 0; i < symbol.Parameters.Length; i++)
        {
            if (symbol.Parameters[i].Name != name) continue;
            return ArgumentFor(list, symbol.Parameters[i], i)?.Expression as CollectionExpressionSyntax;
        }
        return null;
    }

    private static CollectionExpressionSyntax? ChildrenList(
        IMethodSymbol symbol, SeparatedSyntaxList<ArgumentSyntax>? arguments) =>
        ListArgument(symbol, arguments, "children");

    /// <summary>
    /// Every list this call is written with — not only <c>children</c>.
    /// <para>
    /// A <c>Grid</c>'s <c>columns</c> is the same shape as a <c>children</c>: a collection expression
    /// whose elements have real spans, so everything built for children works on it unchanged. So do
    /// a menu's items and a dialog's actions. Withholding those would have been a fence around the
    /// word "children" rather than around anything real.
    /// </para>
    /// </summary>
    private NodeList[] Lists(IMethodSymbol symbol, SeparatedSyntaxList<ArgumentSyntax>? arguments)
    {
        var found = new List<NodeList>();
        var layered = IsLayered(symbol.MethodKind == MethodKind.Constructor ? symbol.ContainingType : symbol.ReturnType);
        foreach (var parameter in symbol.Parameters)
        {
            if (ListArgument(symbol, arguments, parameter.Name) is not { } list) continue;

            if (ElementOf(parameter.Type) is not { } element) continue;

            var visual = element.IsVisualNode();
            found.Add(new NodeList(
                parameter.Name,
                element.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                list.Elements.Count,
                visual,
                visual && layered,
                visual ? null : list.Elements.Select(entry => Shortened(entry.ToString())).ToArray()));
        }

        return found.ToArray();
    }

    /// <summary>
    /// Why a container cannot take an insertion. ALWAYS a reason when there is no list — an
    /// affordance that appears and then refuses reads as a bug, so the panel needs to know before it
    /// offers anything.
    /// </summary>
    private static string InsertRefusal(IMethodSymbol symbol, SeparatedSyntaxList<ArgumentSyntax>? arguments)
    {
        // A CONSTRUCTOR takes only the layout knobs — children are appended by the factory, or added
        // by statements afterwards. So `new Column(gap: …)` has no children parameter at all, and the
        // first version of this said nothing about the commonest container in the repo.
        if (!symbol.Parameters.Any(p => p.Name == "children"))
        {
            // A constructor's own Name is ".ctor"; what the reader recognises is the type.
            var named = symbol.MethodKind == MethodKind.Constructor
                ? symbol.ContainingType?.Name ?? symbol.Name
                : symbol.Name;
            return $"This {named} is written as `new {named}(…)`, whose "
                + "children are added one statement at a time. Inserting there is a change to the method's flow, "
                + "not to a list, so it is not done for you.";
        }

        return arguments is { } list && list.Any(a => a.NameColon?.Name.Identifier.ValueText == "children")
            ? "This container's children are not written as a [ … ] list, so there is no list to insert into."
            : "This container was called without a children list. Adding one would change how it is written, "
                + "so it is not done for you.";
    }

    /// <summary>
    /// The settable members of a value written as <c>new T { … }</c>, each an ordinary property.
    /// <para>
    /// A <c>BoxStyle</c> arrives at the panel as one long line of C#, and the things inside it —
    /// padding, background, corner radius — are exactly what an author reaches for. Reported as rows
    /// rather than as text, they get the same editor and the same refusals as any other property.
    /// </para>
    /// </summary>
    private NodeProperty[]? MembersOf(BaseObjectCreationExpressionSyntax? creation, SemanticModel model)
    {
        if (creation is null) return null;
        if (model.GetTypeInfo(creation).Type is not INamedTypeSymbol type) return null;
        // Written with `new`, so the braces are how this form is spelled: they can be added.
        var reachable = true;

        var members = new List<NodeProperty>();
        // Nearest declaration wins. A property that is overridden, or shadowed with `new`, is declared
        // at more than one level of the hierarchy and would otherwise be listed once per level.
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var member in Inherited(type).OfType<IPropertySymbol>())
        {
            if (!Writable(member)) continue;
            if (!seen.Add(member.Name)) continue;

            var assignment = creation.Initializer?.Expressions
                .OfType<AssignmentExpressionSyntax>()
                .FirstOrDefault(a => a.Left.ToString() == member.Name);
            if (EditedAs(member.Type, assignment?.Right, model) is not { } edited) continue;

            members.Add(new NodeProperty(
                member.Name,
                edited.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                assignment is null ? "unset" : "initializer",
                assignment?.Right.ToString(),
                reachable,
                null,
                OptionsFor(new PropertyContext(member.Name, edited, creation, assignment?.Right, model)),
                Summary(member)));
        }

        return members.Count == 0 ? null : members.ToArray();
    }

    /// <summary>
    /// Takes a member back OUT of a value's initializer — <c>style.Padding</c>, unset.
    /// <para>
    /// A spreadsheet you can only add rows to is a spreadsheet with a leak. The assignment goes and
    /// exactly one separator with it, the same bite every other removal here takes.
    /// </para>
    /// </summary>
    public EditResult UnsetProperty(string path, string text, string origin, string property)
    {
        if (!_access.Allows(path)) throw PathAccess.Refusal(nameof(path), path);
        if (!_access.Allows(PathAccess.FileOf(origin))) throw PathAccess.Refusal(nameof(origin), PathAccess.FileOf(origin));
        if (_compilation is null) throw new InvalidOperationException("initialize first");

        if (property.Split('.') is not [var argumentName, var member])
            return EditResult.Refused($"'{property}' does not name a member of a value.");

        if (Locate(path, text, origin) is not var (_, source, construction, model) || construction is null)
            return EditResult.Refused("That element's origin does not name anything in this file.");

        if (model.GetSymbolInfo(construction).Symbol is not IMethodSymbol symbol)
            return EditResult.Refused("The compiler cannot resolve that construction.");

        var arguments = Construction.ArgumentsOf(construction);
        if (arguments is not { } list) return EditResult.Refused("That construction takes no arguments.");

        var index = -1;
        for (var i = 0; i < symbol.Parameters.Length; i++)
        {
            if (symbol.Parameters[i].Name == argumentName) { index = i; break; }
        }
        if (index < 0) return EditResult.Refused($"'{argumentName}' is not a parameter of {symbol.Name}.");

        if (ArgumentFor(list, symbol.Parameters[index], index)?.Expression is not BaseObjectCreationExpressionSyntax written
            || written.Initializer is null)
        {
            return EditResult.Refused($"'{argumentName}' is not written as a value with members to unset.");
        }

        var assignment = written.Initializer.Expressions
            .OfType<AssignmentExpressionSyntax>()
            .FirstOrDefault(a => a.Left.ToString() == member);
        if (assignment is null) return EditResult.Refused($"'{member}' is not set here.");

        var change = Joined(
            source, new WrittenList(source, written.Initializer).Without(written.Initializer.Expressions.IndexOf(assignment)));
        return Replace(source, change.Span, change.NewText!, text, path, construction, origin);
    }

    /// <summary>Whether a name is a member this tool may write into an object initializer: settable,
    /// and settable from OUTSIDE the type — a private setter is not an offer.</summary>
    private static bool Settable(ITypeSymbol? type, string name) =>
        type is not null && Inherited(type).OfType<IPropertySymbol>().Any(member =>
            member.Name == name && Writable(member));

    /// <summary>
    /// A property this panel may set: public, instance, with a setter that is public too.
    /// <para>
    /// <c>SetMethod is not null</c> is not enough — a <c>private set</c> has one, and offering it
    /// produces a row whose every edit is refused by the compiler rather than by the tool.
    /// </para>
    /// </summary>
    private static bool Writable(IPropertySymbol property) =>
        property.DeclaredAccessibility == Accessibility.Public
        && !property.IsStatic
        && !property.IsIndexer
        && property.SetMethod is { DeclaredAccessibility: Accessibility.Public };

    /// <summary>A type's own members and every base's, nearest first — <c>object</c> excluded, which
    /// contributes nothing an inspector would show.</summary>
    private static IEnumerable<ISymbol> Inherited(ITypeSymbol type)
    {
        for (var current = type; current is not null && current.SpecialType != SpecialType.System_Object; current = current.BaseType)
        {
            foreach (var member in current.GetMembers()) yield return member;
        }
    }

    /// <summary>The argument bound to a parameter — by NAME first, because the declarative surface is
    /// written with named arguments and their order is the author's, not the signature's.</summary>
    private static ArgumentSyntax? ArgumentFor(
        SeparatedSyntaxList<ArgumentSyntax> arguments, IParameterSymbol parameter, int position)
    {
        var named = arguments.FirstOrDefault(a => a.NameColon?.Name.Identifier.ValueText == parameter.Name);
        if (named is not null) return named;

        // Positional only up to the first named one: after that, position means nothing.
        var firstNamed = arguments.IndexOf(a => a.NameColon is not null);
        var positional = firstNamed < 0 ? arguments.Count : firstNamed;
        return position < positional ? arguments[position] : null;
    }

    /// <summary>
    /// The type a panel edits a member as, or null when what it holds is TREE, which is never typed.
    /// <para>
    /// A content is declared as a node, and most of them are written as a string: a button's label, a dialog's title.
    /// The string is a value there, which C# converts to a node, so what is WRITTEN decides and not the declared type
    /// alone (#2623). Its own type is asked, before the conversion: a call that builds a node, or a choice between a
    /// string and a node, has none, and stays on the canvas. So does a content nobody wrote, since nothing says whether
    /// the author would put a word or a subtree there.
    /// </para>
    /// </summary>
    private static ITypeSymbol? EditedAs(ITypeSymbol declared, ExpressionSyntax? written, SemanticModel model)
    {
        if (!IsStructural(declared)) return declared;
        if (written is null || model.GetTypeInfo(written).Type is not { SpecialType: SpecialType.System_String } text)
            return null;

        return model.Compilation.ClassifyConversion(text, declared).IsImplicit
            ? text.WithNullableAnnotation(NullableAnnotation.None)
            : null;
    }

    /// <summary>
    /// Whether a member holds TREE rather than a value — a node, or a collection of them.
    /// <para>
    /// Those are navigated, never typed: a text box over a subtree is an invitation to replace a
    /// screen with a typo. The canvas already offers the gesture that belongs here — click the child.
    /// </para>
    /// </summary>
    private static bool IsStructural(ITypeSymbol type)
    {
        var bare = type is INamedTypeSymbol { Name: "Nullable" } nullable && nullable.TypeArguments.Length == 1
            ? nullable.TypeArguments[0]
            : type;

        if (bare is IArrayTypeSymbol array) return array.ElementType.IsVisualNode();
        if (bare is INamedTypeSymbol { TypeArguments.Length: 1 } generic && generic.TypeArguments[0].IsVisualNode())
            return true;

        return bare.IsVisualNode();
    }

    /// <summary>An enum's members — the closed set a panel offers instead of a text box.</summary>
    /// <summary>
    /// The closed set a value may take, WIDENED by what is written there.
    /// <para>
    /// Half the framework's tokens are not enums at all. <c>Space</c> holds its steps as
    /// <c>const float</c>, so a <c>float gap</c> parameter is typed as a number and a panel reading
    /// only the type offers a number box — for a value that must come off a 4dp scale. The written
    /// expression is what says otherwise: <c>Space.S3</c> names a constant of a static class or of a
    /// value type, and every sibling of the same type is a value that belongs in that slot. An app's
    /// class that holds constants beside everything else is no scale.
    /// </para>
    /// </summary>
    private string[]? OptionsFor(PropertyContext context)
    {
        var (_, type, _, written, model) = context;
        if (OptionsFor(type) is { } members) return members;

        // What the host registered, in its order: a type the engine knows nothing of (a theme's colour, say), or
        // values that depend on what is in scope where the construction is written.
        foreach (var source in _propertyOptions)
            if (source.For(context) is { } offered) return offered;

        if (written is not MemberAccessExpressionSyntax access) return null;
        if (model.GetSymbolInfo(access).Symbol is not IFieldSymbol field) return null;
        if (!field.IsStatic || field.ContainingType is not { } scale) return null;
        if (!scale.IsStatic && !(field.IsConst && scale is { TypeKind: TypeKind.Struct, SpecialType: SpecialType.None })) return null;

        // Qualified the way the AUTHOR qualified it. The panel writes what it offers straight into the
        // file, and the scale's simple name is only certainly in scope if that is how it is already
        // written there — `Primitives.Space.S3` would otherwise be answered with an unresolvable
        // `Space.S4`.
        var prefix = access.Expression.ToString();

        var siblings = scale.GetMembers().OfType<IFieldSymbol>()
            .Where(sibling => sibling.IsStatic
                              && sibling.DeclaredAccessibility == Accessibility.Public
                              && SymbolEqualityComparer.Default.Equals(sibling.Type, field.Type))
            .Select(sibling => $"{prefix}.{sibling.Name}")
            .ToArray();

        return siblings.Length > 1 ? siblings : null;
    }

    private static string[]? OptionsFor(ITypeSymbol type)
    {
        var underlying = type is INamedTypeSymbol { Name: "Nullable" } nullable && nullable.TypeArguments.Length == 1
            ? nullable.TypeArguments[0]
            : type;

        // QUALIFIED — `CrossAlign.Center`, not `Center`. What the panel offers is what gets written
        // into the file, so a bare member name would be a pick that cannot compile.
        return underlying.TypeKind == TypeKind.Enum
            ? underlying.GetMembers().OfType<IFieldSymbol>()
                .Where(f => f.HasConstantValue)
                .Select(f => $"{underlying.Name}.{f.Name}")
                .ToArray()
            : null;
    }

    /// <summary>
    /// The <c>&lt;summary&gt;</c> of a symbol's doc comment, flattened to one line.
    /// <para>
    /// It comes from wherever the symbol does: the app's OWN components are in this compilation as
    /// source, so their prose is in the tree; the framework's arrive as metadata, and Roslyn can only
    /// read their comments from the XML file beside the assembly — which is why the framework builds
    /// one. A component whose project does not is simply undocumented here, never wrong.
    /// </para>
    /// </summary>
    private static string? Summary(ISymbol symbol) =>
        Prose(symbol.GetDocumentationCommentXml(), "summary");

    /// <summary>
    /// A parameter's description, which lives in its METHOD's doc comment as
    /// <c>&lt;param name="gap"&gt;</c> — asking the parameter symbol for its own XML returns nothing,
    /// so the first version of this showed a constructor's summary against every one of its
    /// parameters, or more often nothing at all.
    /// <para>
    /// A component writes a knob's prose once, on the PROPERTY the parameter sets, so a parameter its method says
    /// nothing about is described by the property of its name on <paramref name="component"/>. Without it a knob lost
    /// its description the day it moved from an initializer to an argument (#2143).
    /// </para>
    /// </summary>
    private static string? ParameterSummary(IParameterSymbol parameter, ITypeSymbol component) =>
        Prose(parameter.ContainingSymbol?.GetDocumentationCommentXml(), $"param name=\"{parameter.Name}\"", "param")
        ?? (Inherited(component).OfType<IPropertySymbol>().FirstOrDefault(property =>
                property.DeclaredAccessibility == Accessibility.Public
                && string.Equals(property.Name, parameter.Name, StringComparison.OrdinalIgnoreCase)) is { } property
            ? Summary(property)
            : null);

    private static string? Prose(string? xml, string open, string? close = null)
    {
        if (string.IsNullOrWhiteSpace(xml)) return null;

        var match = Regex.Match(xml, $"<{Regex.Escape(open)}>(.*?)</{close ?? open}>", RegexOptions.Singleline);
        if (!match.Success) return null;

        var prose = Regex.Replace(match.Groups[1].Value, @"<[^>]+>", "");
        prose = Regex.Replace(prose, @"\s+", " ").Trim();
        return prose.Length == 0 ? null : prose;
    }

    private static (int Line, int Character) ParsePosition(string value)
    {
        var parts = value.Split(':');
        return parts.Length == 2 && int.TryParse(parts[0], out var line) && int.TryParse(parts[1], out var character)
            ? (line, character)
            : (0, 0);
    }

    private static Compilation Swap(Compilation compilation, SyntaxTree tree)
    {
        var existing = compilation.SyntaxTrees.FirstOrDefault(t => SamePath(t.FilePath, tree.FilePath));
        return existing is null ? compilation.AddSyntaxTrees(tree) : compilation.ReplaceSyntaxTree(existing, tree);
    }

    private static bool SamePath(string? a, string? b) =>
        !string.IsNullOrEmpty(a) && !string.IsNullOrEmpty(b)
        && string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Buffer in, browser-ready JavaScript out.
    /// <para>
    /// C# errors are checked FIRST and stop the compile. Roslyn parses leniently, so a missing brace
    /// still yields a tree the transpiler will happily walk, emitting a module that mounts and
    /// throws — which arrives on screen as a blank white frame with nothing to explain it. A missing
    /// semicolon has to read as "CS1002 on line 12".
    /// </para>
    /// </summary>
    public CompileResult Compile(string path, string text)
    {
        if (!_access.Allows(path)) throw PathAccess.Refusal(nameof(path), path);
        if (_compilation is null) throw new InvalidOperationException("initialize first");

        var watch = Stopwatch.StartNew();

        var languageErrors = _compiler.GetLanguageErrors(text, path);
        if (languageErrors.Count > 0)
        {
            watch.Stop();
            return new CompileResult(false, "", "", Marks(languageErrors), (int)watch.ElapsedMilliseconds);
        }

        var results = _compiler.CompileSource(text, path).ToList();
        // What the build refuses of the file is what is wrong with it: a type of a library the editor was handed no source of,
        // an API the browser has none of. Its page read as no component at all.
        if (results.SelectMany(result => result.Success ? [] : result.Errors).ToList() is { Count: > 0 } refused)
        {
            watch.Stop();
            return new CompileResult(false, "", "", Marks(refused), (int)watch.ElapsedMilliseconds);
        }
        var modules = results.Where(r => r.TypeScript.Length > 0).ToList();

        if (modules.Count == 0)
        {
            watch.Stop();
            return new CompileResult(false, "", "", [new DesignMark(0, 0, 0, 1,
                "No component in this file. Declare a class extending StatefulComponent or StatelessComponent.",
                "EQD001", true)], (int)watch.ElapsedMilliseconds);
        }

        // One FILE yields one module per TYPE, so a page beside a record comes back as several. The
        // one to mount is the page, then the last class that extends something — never simply the
        // first, which is how a page declaring `record Row` mounted `Row` and reported
        // ".mount is not a function" while the page itself never loaded.
        var component = modules.FirstOrDefault(r => r.IsPage)
            ?? modules.LastOrDefault(r => r.TypeScript.Contains(" extends "))
            ?? modules[^1];

        var unreachable = new List<DesignMark>();
        var js = Bundle(modules, component, unreachable);
        watch.Stop();
        if (unreachable.Count > 0) return new CompileResult(false, "", "", [.. unreachable.Take(MaxReportedErrors)], (int)watch.ElapsedMilliseconds);
        return new CompileResult(true, js, component.ComponentName, [], (int)watch.ElapsedMilliseconds);
    }

    /// <summary>The first of <paramref name="errors"/>, in the order of the file. An error is 1-based and span-less where the
    /// editor's own model is 0-based, and one character is the least that can be drawn; one that names no place is at the file's
    /// start.</summary>
    private static DesignMark[] Marks(IEnumerable<Compiler.CompilationError> errors) => errors
        .Select(error => (Line: Math.Max(error.Line, 1), Column: Math.Max(error.Column, 1), error.Message, error.Code))
        .OrderBy(error => error.Line).ThenBy(error => error.Column)
        .Take(MaxReportedErrors)
        .Select(error => new DesignMark(error.Line - 1, error.Column - 1, error.Line - 1, error.Column, error.Message, error.Code, true))
        .ToArray();

    /// <summary>One broken token cascades into dozens of CS errors; past the first few they are
    /// noise, and the gutter cannot draw them anyway.</summary>
    private const int MaxReportedErrors = 8;

    private static readonly Regex RuntimeImport =
        new(@"^import\s*\{([^}]*)\}\s*from\s*""@equantic/runtime"";?", RegexOptions.Compiled);

    private static readonly Regex LocalImport =
        new(@"^import\s*\{([^}]*)\}\s*from\s*""\./([^""]+)"";?", RegexOptions.Compiled);

    /// <summary>
    /// The modules as ONE inline script. There is no server behind the preview to resolve
    /// <c>./StatTile</c> from, so a local import is not dropped but FOLLOWED: the file that declares
    /// the type is compiled too and inlined ahead of its user. Dependencies first and the mounted
    /// component last, because a class must be declared before the line that constructs it —
    /// <c>class</c> does not hoist the way <c>function</c> does.
    /// </summary>
    /// <param name="modules">Those of the file being shown.</param>
    /// <param name="component">The one to mount.</param>
    /// <param name="unreachable">What the build refuses of a type these reach in another file, said at the start of this one, as
    /// the page would stop at a name nothing defines.</param>
    private string Bundle(IReadOnlyList<CompilationResult> modules, CompilationResult component, List<DesignMark> unreachable)
    {
        var runtimeImports = new SortedSet<string>(StringComparer.Ordinal);
        var bodies = new Dictionary<string, string>(StringComparer.Ordinal);
        var bases = new Dictionary<string, string?>(StringComparer.Ordinal);
        var taken = new List<string>();
        var emitted = new HashSet<string>(StringComparer.Ordinal);

        void Take(CompilationResult module)
        {
            if (!emitted.Add(module.ComponentName)) return;

            var body = new List<string>();
            foreach (var line in module.TypeScript.Split('\n'))
            {
                var trimmed = line.TrimStart();

                if (RuntimeImport.Match(trimmed) is { Success: true } runtime)
                {
                    foreach (var name in runtime.Groups[1].Value.Split(','))
                        if (name.Trim().Length > 0) runtimeImports.Add(name.Trim());
                    continue;
                }

                if (LocalImport.Match(trimmed) is { Success: true } local)
                {
                    // A component graph that points back at the page is legal C#, and each module is taken once. One of the
                    // file being shown is as its text is now, never as the file on the disk is.
                    var name = local.Groups[2].Value;
                    if (emitted.Contains(name)) continue;
                    if (modules.FirstOrDefault(own => own.ComponentName == name) is { } shown)
                    {
                        Take(shown);
                        continue;
                    }
                    var (file, found) = ResolveDependency(name);
                    foreach (var error in found.Where(result => !result.Success && IsOf(name, result.ComponentName)).SelectMany(result => result.Errors))
                        unreachable.Add(new DesignMark(0, 0, 0, 1, $"{Path.GetFileName(file)}({error.Line},{error.Column}): {error.Message}", error.Code, true));
                    foreach (var sibling in found.Where(result => result.Success && result.TypeScript.Length > 0)) Take(sibling);
                    continue;
                }

                body.Add(line);
            }

            taken.Add(module.ComponentName);
            bodies[module.ComponentName] = string.Join("\n", body).Trim();
            bases[module.ComponentName] = module.Base;
        }

        foreach (var module in modules.Where(m => !ReferenceEquals(m, component))) Take(module);
        Take(component);

        var header = runtimeImports.Count > 0
            ? $"import {{ {string.Join(", ", runtimeImports)} }} from \"@equantic/runtime\";\n\n"
            : "";
        // A base whose own code makes a class that extends it was reached first and took that class ahead of itself, so what a
        // class extends is put before it, as the app's build puts it (#2915).
        return header + string.Join("\n\n", ModuleFiles.BasesFirst(taken, name => bases[name]).Select(name => bodies[name])) + "\n";
    }

    /// <summary>Whether <paramref name="module"/> is the twin of the type named <paramref name="type"/> or of what that type
    /// holds: a nested type's and a function's are <c>Owner$Name</c>, and a name JavaScript keeps for itself ends in one.</summary>
    private static bool IsOf(string module, string type) => module == type || module.StartsWith(type + "$", StringComparison.Ordinal);

    /// <summary>
    /// The project file that declares a module the page imported, compiled WHOLE, with what the build refuses of it.
    /// <para>
    /// Whole, not just the type that was named: one C# file yields one module per TYPE, and a helper
    /// class almost always sits beside the records it hands back. Taking only the imported name
    /// inlined <c>ConsoleData</c> without the <c>Payment</c> record its own getter constructs, and
    /// the preview mounted and then died on "Payment is not defined".
    /// </para>
    /// <para>
    /// From DISK, deliberately: the buffer is the file being edited, and its neighbours are whatever
    /// was last saved — which is also what the running app would be using.
    /// </para>
    /// </summary>
    private (string File, List<CompilationResult> Results) ResolveDependency(string moduleName)
    {
        // Asked of the COMPILATION, not of the filesystem. Matching a file NAME was wrong twice over:
        // a file may declare a type called something else, and a source generator's output is called
        // `SignUpForm.g.cs` and lives under obj/ — which the old search excluded on purpose, to avoid
        // build artifacts. Generated types are part of the program csc compiled, so a page that calls
        // one has to find it here or fail at runtime with "X is not defined".
        // A static class of functions is a module a function, and a nested type is one of its own: the file is the outer type's.
        var owner = moduleName;
        string? file;
        while (!_declaringFile.TryGetValue(owner, out file))
        {
            if (owner.LastIndexOf('$') is not (> 0 and var end)) return ("", []);
            owner = owner[..end];
        }

        // An OPEN file is never cached by write time: its text changes without the file being touched,
        // which is exactly the case the cache would answer wrongly and never notice.
        var open = _open.TryGetValue(Path.GetFullPath(file), out var buffer);
        var stamp = File.GetLastWriteTimeUtc(file);
        if (!open && _dependencies.TryGetValue(file, out var cached) && cached.Stamp == stamp) return (file, cached.Modules);

        // What a package's component draws is its author's, as what the framework's draws is: it carries no origin, so a click on it
        // chooses what the app made. A project of the solution is the developer's own, and its nodes say their file.
        _compiler.DesignMode = _handed?.IsAPackages(file) != true;
        List<CompilationResult> modules;
        try
        {
            modules = _compiler.CompileSource(open ? buffer! : File.ReadAllText(file), file).ToList();
        }
        finally
        {
            _compiler.DesignMode = true;
        }

        if (!open) _dependencies[file] = (stamp, modules);
        return (file, modules);
    }
}
