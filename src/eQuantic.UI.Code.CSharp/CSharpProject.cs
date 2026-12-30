using eQuantic.UI.Primitives;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Completion;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Host.Mef;
using Microsoft.CodeAnalysis.Text;

namespace eQuantic.UI.Code.CSharp;

/// <summary>
/// A C# project an editor answers from: its files, its references and its settings, held in memory by Roslyn. An app makes one,
/// adds the files it has, and hands <see cref="File"/>, the file being edited, to its editor:
/// <code>
/// var project = new CSharpProject();
/// project.Add("Shapes.cs", shapes);
/// new CodeEditor(text, "csharp") { Completions = [project.File("Program.cs")] };
/// </code>
/// <para>
/// It runs where .NET runs: in a desktop app, or on a server. Making one starts Roslyn's services, once a process, and naming a
/// file starts reading the project, so an editor opened a moment later waits for neither. Every question is answered off the
/// thread that asks it, and from any thread.
/// </para>
/// <para>
/// A project is one text of each of its files. A server that answers several people makes one, with the files they all start from,
/// and hands each of them a <see cref="Fork"/>.
/// </para>
/// </summary>
[ServerOnly]
public sealed class CSharpProject
{
    private static readonly string[] Implicit =
        ["System", "System.Collections.Generic", "System.IO", "System.Linq", "System.Net.Http", "System.Threading", "System.Threading.Tasks"];

    /// <summary>Roslyn's services, composed once a process.</summary>
    private static readonly Lazy<Task<MefHostServices>> Services =
        new(() => Task.Run(() => MefHostServices.Create(MefHostServices.DefaultAssemblies)));

    private readonly Lock _gate = new();
    private readonly Dictionary<string, CSharpFile> _files = new(StringComparer.Ordinal);
    private readonly ProjectId _id;
    /// <summary>The project with its settings and none of its files.</summary>
    private readonly Task<Solution> _empty;
    /// <summary>The project with its files as they were last read, once <see cref="_empty"/> is there.</summary>
    private Solution? _solution;
    private bool _reading;

    /// <summary>A project with no file, of <paramref name="settings"/> or of a new project's.</summary>
    /// <exception cref="ArgumentException"><see cref="CSharpProjectSettings.LangVersion"/> is no version of the language.</exception>
    /// <exception cref="InvalidOperationException">No references were given, and there are none on disk: an app in a single file,
    /// moved without the folder it was published with.</exception>
    public CSharpProject(CSharpProjectSettings? settings = null)
    {
        settings ??= new CSharpProjectSettings();
        if (!LanguageVersionFacts.TryParse(settings.LangVersion, out var version))
            throw new ArgumentException($"'{settings.LangVersion}' is no version of C#. A csproj's LangVersion takes 'latest', 'preview' or a number such as '13'.", nameof(settings));
        var references = settings.References ?? CSharpProjectSettings.FrameworkReferences;
        if (settings.References is null && references.Count == 0)
            throw new InvalidOperationException("There is no .NET on disk for the project to reference. An app published as a single file has it in the folder csharp-references beside it, which goes where the app goes. CSharpProjectSettings.References takes other assemblies.");
        _id = ProjectId.CreateNewId();
        _empty = Task.Run(() => Empty(settings, version, references));
    }

    /// <summary><paramref name="other"/> as it stands, its lock held: what it holds is immutable, but for its files, which are
    /// copied.</summary>
    private CSharpProject(CSharpProject other)
    {
        _id = other._id;
        _empty = other._empty;
        _solution = other._solution;
        // Reading what the two share is the other's work, once for all of its forks.
        _reading = true;
        foreach (var (path, file) in other._files) _files[path] = file.In(this);
    }

    /// <summary>
    /// The file at <paramref name="path"/>, which an editor asks: the one added under that name, or a new one, empty until an
    /// editor asks it with its text. The path is a name the project knows it by, and nothing is read from the disk.
    /// </summary>
    public CSharpFile File(string path)
    {
        var file = Named(path);
        lock (_gate)
        {
            if (_reading) return file;
            _reading = true;
        }
        // What fails here fails again for the question that needs it, which is where an editor hears of it.
        _ = Task.Run(WarmAsync);
        return file;
    }

    /// <summary>
    /// A project that starts as this one stands: its settings, its references and its files, each with the text it has now. From
    /// then on what is typed, added or removed in one is not in the other. A fork is for one person's text among several people's,
    /// and costs what they change of it: the references, which are nearly all a project weighs, are this one's.
    /// </summary>
    public CSharpProject Fork()
    {
        CSharpProject fork;
        bool first;
        lock (_gate)
        {
            // Read here, the files are parsed and bound once, and not by each fork.
            if (_empty.IsCompletedSuccessfully) _solution = Brought(_empty.Result);
            fork = new CSharpProject(this);
            first = !_reading;
            _reading = true;
        }
        if (first) _ = Task.Run(WarmAsync);
        return fork;
    }

    /// <summary>Puts <paramref name="text"/> in the project as the file at <paramref name="path"/>, in place of the one that was
    /// there.</summary>
    public CSharpFile Add(string path, string text)
    {
        var file = Named(path);
        file.Document = CodeDocument.FromText(text);
        return file;
    }

    /// <summary>Takes the file at <paramref name="path"/> out of the project. False when it has none.</summary>
    public bool Remove(string path)
    {
        lock (_gate)
        {
            if (!_files.Remove(path, out var file)) return false;
            if (_solution?.ContainsDocument(file.Id) == true) _solution = _solution.RemoveDocument(file.Id);
            return true;
        }
    }

    /// <summary>
    /// <paramref name="file"/> as <paramref name="document"/>, in the project as its other files stand now. What is answered from
    /// it is answered from that moment: a file edited meanwhile is another project.
    /// </summary>
    internal async Task<Document> ReadAsync(CSharpFile file, CodeDocument document, CancellationToken cancellation)
    {
        var empty = await _empty.WaitAsync(cancellation).ConfigureAwait(false);
        cancellation.ThrowIfCancellationRequested();
        lock (_gate)
        {
            var solution = _solution = Brought(empty);
            // For this question alone, a file taken out of the project whose editor has not closed yet. One of the project's was
            // brought above, and never twice: a text set in between would be read into a solution nobody keeps.
            if (!solution.ContainsDocument(file.Id)) solution = file.Bring(solution, _id);
            return file.As(solution.GetDocument(file.Id)!, document);
        }
    }

    /// <summary>The project with every one of its files as it was last said. Called with the lock held.</summary>
    private Solution Brought(Solution empty)
    {
        var solution = _solution ?? empty;
        foreach (var each in _files.Values) solution = each.Bring(solution, _id);
        return solution;
    }

    /// <summary>Asks what an editor will ask first, for nobody: the project is read, its references are bound, and the services
    /// that answer have run once.</summary>
    private async Task WarmAsync()
    {
        var empty = await _empty.ConfigureAwait(false);
        Document document;
        // The usings, which every project has: a project forked before it has a file is read as well.
        lock (_gate) document = (_solution = Brought(empty)).GetProject(_id)!.Documents.First();
        await CompletionService.GetService(document)!.GetCompletionsAsync(document, 0).ConfigureAwait(false);
    }

    private CSharpFile Named(string path)
    {
        lock (_gate)
        {
            if (!_files.TryGetValue(path, out var file)) _files[path] = file = new CSharpFile(this, path, DocumentId.CreateNewId(_id, path));
            return file;
        }
    }

    private async Task<Solution> Empty(CSharpProjectSettings settings, LanguageVersion version, IReadOnlyList<string> references)
    {
        var workspace = new AdhocWorkspace(await Services.Value.ConfigureAwait(false));
        var project = ProjectInfo.Create(_id, VersionStamp.Create(), settings.AssemblyName, settings.AssemblyName, LanguageNames.CSharp,
            // Statements at the top of a file are a program's, and a library's file reads the same.
            compilationOptions: new CSharpCompilationOptions(OutputKind.ConsoleApplication, allowUnsafe: settings.AllowUnsafeBlocks,
                nullableContextOptions: settings.Nullable ? NullableContextOptions.Enable : NullableContextOptions.Disable),
            parseOptions: new CSharpParseOptions(version, preprocessorSymbols: FrameworkAssemblies.Symbols(references).Concat(settings.DefineConstants)),
            metadataReferences: references.Select(Reference));
        var usings = (settings.ImplicitUsings ? Implicit : []).Concat(settings.Usings).Distinct(StringComparer.Ordinal);
        return workspace.CurrentSolution.AddProject(project).AddDocument(DocumentId.CreateNewId(_id), "GlobalUsings.g.cs",
            SourceText.From(string.Concat(usings.Select(space => $"global using {space};\n"))))
            // An editor's lines end with \n on every system, and what Roslyn writes ends as the system's do unless it is told.
            .AddAnalyzerConfigDocument(DocumentId.CreateNewId(_id), ".globalconfig", SourceText.From("is_global = true\nend_of_line = lf\n"),
                filePath: "/.globalconfig");
    }

    private static MetadataReference Reference(string path)
    {
        var words = Path.ChangeExtension(path, ".xml");
        return MetadataReference.CreateFromFile(path,
            documentation: System.IO.File.Exists(words) ? XmlDocumentationProvider.CreateFromFile(words) : null);
    }
}
