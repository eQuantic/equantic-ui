using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace eQuantic.UI.Design;

/// <summary>
/// The C# files a session reads, as their author sees them: the buffer the editor holds unsaved, or else what the disk holds. A screen is
/// rarely one file (a shell, a row, a data helper), and its neighbours are saved by other programs too: git, a formatter, an agent. So a file
/// written, made, renamed or deleted in a folder of the app, or of a project it references, is one at the next question (#3308).
/// </summary>
internal sealed class WrittenFiles
{
    /// <summary>How two paths are one, as the disk of the app says.</summary>
    private StringComparer _paths = StringComparer.OrdinalIgnoreCase;

    /// <summary>The buffers the editor holds unsaved, by full path.</summary>
    private Dictionary<string, string> _open = [];

    /// <summary>When each file was last written and how long it was, as of the time it was read.</summary>
    private Dictionary<string, (DateTime Written, long Length)> _read = [];

    /// <summary>Each folder that was looked in, and when a file was last made in it, renamed or deleted.</summary>
    private readonly Dictionary<string, DateTime> _folders = new(StringComparer.Ordinal);

    /// <summary>Every C# file found in them. One a project leaves out is found and stays out.</summary>
    private HashSet<string> _found = [];

    /// <summary>Each of them that is in a library's folder and that the library leaves out.</summary>
    private HashSet<string> _left = [];

    /// <summary>What each file that is gone was of, the app or a project, which it is of again once it is back.</summary>
    private Dictionary<string, IReadOnlyList<ReferencedProject?>> _gone = [];

    /// <summary>The app's folder, whose files are no project's here, and the folder of each project it references.</summary>
    private Dictionary<string, ReferencedProject?> _roots = [];

    /// <summary>Takes the files of <paramref name="app"/> as read, all but those written since <paramref name="opened"/>, and holds no buffer.</summary>
    public void Start(HandedSources app, string projectDirectory, DateTime opened)
    {
        _paths = ProjectGraph.PathsWhere(FullPath(projectDirectory));
        _open = new(_paths);
        _read = new(_paths);
        _folders.Clear();
        _found = new(_paths);
        _left = new(_paths);
        _gone = new(_paths);
        _roots = new(_paths) { [FullPath(projectDirectory)] = null };
        foreach (var project in app.Projects.Keys.Where(project => !HandedSources.IsAPackage(project))) _roots.TryAdd(FullPath(project.Directory), project);
        foreach (var file in app.Written.Select(tree => Path.GetFullPath(tree.FilePath)))
        {
            // One a build writes goes and comes back with it, and no look finds it.
            if (IsOfARoot(file, out _)) _found.Add(file);
            // One written while the app was being read is read again.
            if (StampOf(file) is { } stamp && stamp.Written < opened) _read[file] = stamp with { Written = Settled(stamp.Written) };
        }
        // One a library's list does not name was left out of it, or was made since: it is met at the first question then.
        foreach (var (root, project) in _roots)
            foreach (var file in Look(root))
                if (project is not null && !project.Holds(file) && IsMadeSince(app.BuiltAt(project), file)) _folders[Path.GetDirectoryName(file)!] = default;
                else if (_found.Add(file) && project?.Holds(file) == false) _left.Add(file);
    }

    /// <summary>What has changed in <paramref name="app"/> once the editor holds <paramref name="buffers"/> unsaved and no other, or the ones it
    /// held where they are null. Taken together: a buffer that cannot be read leaves the ones held as they were.</summary>
    public IReadOnlyList<SourceEdit> Follow(HandedSources app, IReadOnlyList<OpenBuffer>? buffers)
    {
        var open = buffers is null ? new Dictionary<string, string>(_open, _paths) : new Dictionary<string, string>(_paths);
        foreach (var buffer in buffers ?? [])
            if (!string.IsNullOrEmpty(buffer.Path)) open[Path.GetFullPath(buffer.Path)] = buffer.Text ?? "";

        var edits = new List<SourceEdit>();
        var held = new HashSet<string>(_paths);
        // A file two projects compile has a tree in each, and one text.
        foreach (var file in app.Written.GroupBy(tree => Path.GetFullPath(tree.FilePath), _paths))
        {
            held.Add(file.Key);
            var closed = !open.TryGetValue(file.Key, out var text) && _open.ContainsKey(file.Key);
            if (text is null && IsGone(file.Key, closed, out text))
            {
                _gone[file.Key] = file.Select(app.ProjectOf).ToList();
                edits.AddRange(file.Select(tree => new SourceEdit(tree, null)));
            }
            else if (text is not null)
                edits.AddRange(file.Where(tree => tree.GetText().ToString() != text).Select(tree => new SourceEdit(tree, tree.WithChangedText(SourceText.From(text)))));
        }

        foreach (var file in Made().Concat(open.Keys.Where(file => !_found.Contains(file))).Distinct(_paths).ToList())
        {
            // One of a package, whose files are its author's, or of a project the app does not reference declares nothing here.
            if (held.Contains(file) || app.PackFiles.Contains(file) || IsOfAPackage(app, file)) continue;
            if (!_gone.TryGetValue(file, out var holders)) holders = IsOfARoot(file, out var root) && (root is null || !IsLeftOut(file, root)) ? [root] : [];
            if (holders.Count == 0 || !open.TryGetValue(file, out var text) && !Read(file, out text)) continue;
            _gone.Remove(file);
            foreach (var project in holders)
            {
                project?.Take(file);
                edits.Add(new SourceEdit(null, CSharpSyntaxTree.ParseText(text, project?.ParseOptions ?? ParseDefaults.Options, file), project));
            }
        }

        _open.Clear();
        foreach (var buffer in open) _open[buffer.Key] = buffer.Value;
        return edits;
    }

    /// <summary>Whether <paramref name="file"/> is no longer there, and otherwise the <paramref name="text"/> it holds now, or null where it was not written since it was
    /// read. One another program holds for a moment is as it was read, and so is one that was never in a folder looked in: a project names
    /// it, or a build writes it.</summary>
    private bool IsGone(string file, bool closed, out string? text)
    {
        text = null;
        try
        {
            var stamp = StampOf(file);
            if (!closed && stamp is not null && _read.TryGetValue(file, out var read) && read == stamp) return false;
            if (stamp is not null)
            {
                if (Read(file, out var now)) text = now;
                return false;
            }
            // A disk that is not there has lost none of its files.
            if (!closed && !_found.Contains(file) || !_roots.Keys.Any(root => PathAccess.Inside(root, file) && Directory.Exists(root))) return false;
            _found.Remove(file);
            _read.Remove(file);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private bool Read(string file, out string text)
    {
        try
        {
            var stamp = StampOf(file) ?? default;
            text = File.ReadAllText(file);
            _read[file] = stamp with { Written = Settled(stamp.Written) };
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            text = "";
            // Read again at the next question, and looked for.
            _read.Remove(file);
            if (_found.Remove(file) && Path.GetDirectoryName(file) is { } folder) _folders[folder] = default;
            return false;
        }
    }

    /// <summary>The files made since the last look. A folder says when an entry of its was last made, renamed or deleted, so none is read
    /// that says nothing.</summary>
    private IReadOnlyList<string> Made()
    {
        if (_folders.All(folder => Directory.GetLastWriteTimeUtc(folder.Key) == folder.Value)) return [];
        _folders.Clear();
        return _roots.Keys.SelectMany(Look).Where(_found.Add).ToList();
    }

    /// <summary>The C# files of <paramref name="root"/> and below, as eqc finds an app's (<see cref="ProjectCompilationHelper.GetProjectSourceFiles"/>): all but
    /// what a build of it writes. The folder of a library in it is that one's, and nobody's C# is made in one a tool keeps for itself.</summary>
    private List<string> Look(string root)
    {
        var files = new List<string>();
        var folders = new Stack<string>([root]);
        while (folders.TryPop(out var at))
        {
            try
            {
                // Before what it holds is read: a file made meanwhile is met at the next look.
                _folders[at] = Settled(Directory.GetLastWriteTimeUtc(at));
                files.AddRange(Directory.EnumerateFiles(at, "*.cs"));
                foreach (var below in Directory.EnumerateDirectories(at))
                    if (!IsATools(below) && !_roots.ContainsKey(below) && !ProjectCompilationHelper.IsBuilt(root, below)) folders.Push(below);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // A folder that went while it was looked for holds nothing.
            }
        }
        return files;
    }

    /// <summary>Whether <paramref name="file"/> is one of the app, or of a <paramref name="project"/> it references: the innermost folder of one that it is in
    /// says which. No folder above them is asked for.</summary>
    private bool IsOfARoot(string file, out ReferencedProject? project)
    {
        project = null;
        for (var at = Path.GetDirectoryName(file); at is not null && _roots.Keys.Any(root => PathAccess.Inside(root, at)); at = Path.GetDirectoryName(at))
            if (_roots.TryGetValue(at, out project)) return !ProjectCompilationHelper.IsBuilt(at, file);
        return false;
    }

    /// <summary>Whether <paramref name="project"/> leaves out <paramref name="file"/>, as it did all there was in its folder, or in the first above it that held any.</summary>
    private bool IsLeftOut(string file, ReferencedProject project)
    {
        for (var at = Path.GetDirectoryName(file); at is not null && PathAccess.Inside(project.Directory, at); at = Path.GetDirectoryName(at))
        {
            bool IsHere(string each) => _paths.Equals(Path.GetDirectoryName(each), at);
            if (_found.Any(each => IsHere(each) && !_paths.Equals(each, file) && project.Holds(each))) return false;
            if (_left.Any(IsHere)) return _left.Add(file) || true;
        }
        return false;
    }

    private bool IsOfAPackage(HandedSources app, string file) =>
        app.Projects.Any(project => HandedSources.IsAPackage(project.Key) && project.Value.SyntaxTrees.Any(tree => _paths.Equals(Path.GetFullPath(tree.FilePath), file)));

    /// <summary>Whether <paramref name="file"/> was made after a project was <paramref name="built"/>. One left out and written since was made before.</summary>
    private static bool IsMadeSince(DateTime built, string file) => File.GetCreationTimeUtc(file) > built;

    private static (DateTime Written, long Length)? StampOf(string file) => new FileInfo(file) is { Exists: true } info ? (info.LastWriteTimeUtc, info.Length) : null;

    /// <summary>A time that says what it was read for has not changed since, or none: a disk keeps no time finer than its own, two seconds on
    /// some, and what is written twice within one says so once.</summary>
    private static DateTime Settled(DateTime written) => written < DateTime.UtcNow.AddSeconds(-2) ? written : default;

    private static bool IsATools(string folder) => Path.GetFileName(folder) is "node_modules" or ['.', ..];

    private static string FullPath(string folder) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
}
