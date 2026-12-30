using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// What the C# compiler compiled for one project: its evaluated <c>Compile</c> items and the symbols its
/// <c>DefineConstants</c> defined (#828). eqc walked a project's directory and parsed every file with no
/// symbol, so a file the project removed became a module, a file it linked from outside was never read,
/// and <c>#if DEBUG</c> took the branch neither configuration builds. The SDK hands eqc what MSBuild
/// evaluated instead, for the app and for each project it references, and the one rule reads both.
/// </summary>
internal sealed class ProjectSources
{
    private ProjectSources(string projectFile, IReadOnlyList<string> files, IReadOnlyList<string> ownFiles,
        IReadOnlyList<string> symbols)
    {
        ProjectFile = projectFile;
        Files = files;
        OwnFiles = ownFiles;
        Symbols = symbols;
        ParseOptions = ParseDefaults.Options.WithPreprocessorSymbols(symbols);
        _files = new HashSet<string>(files, StringComparer.Ordinal);
    }

    private readonly HashSet<string> _files;

    /// <summary>The project file's full path.</summary>
    public string ProjectFile { get; }

    /// <summary>The C# files the project compiled, by their full paths, in the order MSBuild listed them:
    /// its generated global usings among them, and a file it links from outside its directory.</summary>
    public IReadOnlyList<string> Files { get; }

    /// <summary>The project's own source among <see cref="Files"/>: what its directory holds outside <c>obj</c>,
    /// and what it links from outside. A file its build generated under <c>obj</c> and C# a package hands it
    /// are compiled and never written as a module of the app, which is what the walk, that entered neither,
    /// always did.</summary>
    public IReadOnlyList<string> OwnFiles { get; }

    /// <summary>The preprocessor symbols the project defined (<c>DEBUG</c>, <c>NET10_0_OR_GREATER</c>…).</summary>
    public IReadOnlyList<string> Symbols { get; }

    /// <summary>What a file of the project is parsed with: eqc's language version and the project's symbols.</summary>
    public CSharpParseOptions ParseOptions { get; }

    /// <summary>Whether <paramref name="file"/> is one the project compiled.</summary>
    public bool Compiles(string file) => _files.Contains(Path.GetFullPath(file));

    /// <summary>Takes <paramref name="file"/> for one the project compiles: it was made after the build that wrote the list, and the next one
    /// will list it.</summary>
    internal void Take(string file) => _files.Add(Path.GetFullPath(file));

    /// <summary>The symbols a <c>DefineConstants</c> value defines: separated by <c>;</c> or <c>,</c>, as csc
    /// reads them, with the space around each dropped and an empty one none.</summary>
    public static IReadOnlyList<string> SymbolsOf(string? defineConstants) =>
        (defineConstants ?? "").Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.Ordinal).ToList();

    /// <summary>The file a package of write-once C# carries at the root of its <c>tools/source</c>, which is
    /// the package's own statement that its sources reach the browser, and what its compiler compiled: the
    /// marker an icon pack declares itself with (<c>EqIconPack.marker</c>), taken further.</summary>
    internal const string MarkerName = "EqSourceLibrary.marker";

    /// <summary>Whether <paramref name="projectFile"/>, as the list of projects names it, is a package's marker
    /// and no project file: a package has no project file, and its marker is what stands for one.</summary>
    public static bool IsMarker(string projectFile) =>
        string.Equals(Path.GetFileName(projectFile), MarkerName, StringComparison.Ordinal);

    /// <summary>The line that opens the app's section of a sources file.</summary>
    internal const string AppHeader = "app: ";

    /// <summary>The line that opens a referenced project's section.</summary>
    internal const string ProjectHeader = "project: ";

    /// <summary>The line after a header: the project's <c>DefineConstants</c>, as it evaluates them.</summary>
    internal const string SymbolsHeader = "symbols: ";

    /// <summary>What opens the line of a file the project compiles that is not its own source: one its build
    /// generated under <c>obj</c>, or one a package hands it.</summary>
    internal const string CompiledOnly = "compiled: ";

    /// <summary>
    /// The sections a <c>--sources</c> file holds, as the SDK writes it: for the app and for each project it
    /// references, a header naming the project file (<c>app: </c> or <c>project: </c>), then its symbols
    /// (<c>symbols: </c> and the <c>DefineConstants</c>, a line kept even when they are empty), then the full
    /// path of each C# file it compiled, one a line, after <c>compiled: </c> where it is not the project's own
    /// source. A file handed that does not hold is never read as fewer projects: it throws, and the build
    /// stops on it (EQ0001), as a projects list does. A listed file that is not on disk is passed over: a
    /// target that writes it before the C# compiler runs has not run when the compile target is run alone, as
    /// hot reload runs it.
    /// </summary>
    /// <param name="sourcesFile">The list.</param>
    /// <param name="mayRead">Whether a listed file may be read, asked before anything asks the disk for it or makes its path
    /// absolute; null reads each.</param>
    /// <returns>The app's sources, and the referenced projects' by their project files' full paths.</returns>
    public static (ProjectSources? App, IReadOnlyDictionary<string, ProjectSources> Projects) ReadAll(string? sourcesFile, Func<string, bool>? mayRead = null)
    {
        var projects = new Dictionary<string, ProjectSources>(StringComparer.Ordinal);
        if (string.IsNullOrEmpty(sourcesFile)) return (null, projects);
        if (!File.Exists(sourcesFile))
            throw new FileNotFoundException($"the list of sources is not there: '{sourcesFile}'", sourcesFile);

        ProjectSources? app = null;
        var lines = File.ReadAllLines(sourcesFile);
        for (var at = 0; at < lines.Length;)
        {
            var header = lines[at];
            if (header.Length == 0) { at++; continue; }
            var isApp = header.StartsWith(AppHeader, StringComparison.Ordinal);
            if (!isApp && !header.StartsWith(ProjectHeader, StringComparison.Ordinal))
                throw new InvalidDataException($"line {at + 1} opens no project's sources: '{header}'");
            var projectFile = header[(isApp ? AppHeader : ProjectHeader).Length..];
            if (mayRead?.Invoke(projectFile) != false) projectFile = Path.GetFullPath(projectFile);
            if (at + 1 >= lines.Length || !lines[at + 1].StartsWith(SymbolsHeader, StringComparison.Ordinal))
                throw new InvalidDataException($"line {at + 2} is not the symbols of '{projectFile}'");
            var symbols = SymbolsOf(lines[at + 1][SymbolsHeader.Length..]);

            var files = new List<string>();
            var listed = new HashSet<string>(StringComparer.Ordinal);
            var own = new List<string>();
            for (at += 2; at < lines.Length && !lines[at].StartsWith(AppHeader, StringComparison.Ordinal)
                    && !lines[at].StartsWith(ProjectHeader, StringComparison.Ordinal); at++)
            {
                if (lines[at].Length == 0) continue;
                var compiledOnly = lines[at].StartsWith(CompiledOnly, StringComparison.Ordinal);
                var written = compiledOnly ? lines[at][CompiledOnly.Length..] : lines[at];
                if (mayRead?.Invoke(written) == false) continue;
                var file = Path.GetFullPath(written);
                if (!File.Exists(file) || !listed.Add(file)) continue;
                files.Add(file);
                if (!compiledOnly) own.Add(file);
            }

            var sources = new ProjectSources(projectFile, files, own, symbols);
            if (isApp)
            {
                if (app is not null) throw new InvalidDataException($"the list of sources names two apps: '{sourcesFile}'");
                app = sources;
            }
            else projects[projectFile] = sources;
        }
        return (app, projects);
    }

    /// <summary>
    /// What a package's <paramref name="marker"/> says its compiler compiled: the same lines a section of a
    /// sources file holds, with no header, and each file's path from the marker's own directory, written with
    /// <c>/</c> on every system: <c>symbols: </c> and the <c>DefineConstants</c>, then a file a line, after
    /// <c>compiled: </c> where it is not the package's own source (a global using its build generated).
    /// The package is read as its compiler read it (#828, #1003). A marker that does not hold that shape, or
    /// that names a file the package does not carry, throws, and the build stops on it (EQ0001): the package
    /// would otherwise be compiled from fewer files than it was written in, and fail on a name nothing declares.
    /// </summary>
    public static ProjectSources ReadMarker(string marker)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(marker))!;
        var lines = File.ReadAllLines(marker).Where(line => line.Length > 0).ToList();
        if (lines.Count == 0 || !lines[0].StartsWith(SymbolsHeader, StringComparison.Ordinal))
            throw new InvalidDataException($"the marker '{marker}' does not start with the package's symbols ('{SymbolsHeader}')");

        var files = new List<string>();
        var own = new List<string>();
        var listed = new HashSet<string>(StringComparer.Ordinal);
        foreach (var line in lines.Skip(1))
        {
            var compiledOnly = line.StartsWith(CompiledOnly, StringComparison.Ordinal);
            var relative = compiledOnly ? line[CompiledOnly.Length..] : line;
            // A path that leaves the package's own directory is a marker written by hand to read a file of the machine. One that
            // starts at a root is refused by its spelling: to make a network's absolute can ask the network for it.
            var file = Path.IsPathRooted(relative) ? "" : Path.GetFullPath(Path.Combine(directory, relative.Replace('/', Path.DirectorySeparatorChar)));
            if (!file.StartsWith(directory + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                throw new InvalidDataException($"the marker '{marker}' names a file outside its package: '{relative}'");
            if (!File.Exists(file))
                throw new InvalidDataException($"the marker '{marker}' names a file the package does not carry: '{relative}'");
            if (!listed.Add(file)) continue;
            files.Add(file);
            if (!compiledOnly) own.Add(file);
        }
        return new ProjectSources(Path.GetFullPath(marker), files, own, SymbolsOf(lines[0][SymbolsHeader.Length..]));
    }
}
