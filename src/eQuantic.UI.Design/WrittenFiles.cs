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
    private static readonly StringComparer Paths = StringComparer.OrdinalIgnoreCase;

    /// <summary>The buffers the editor holds unsaved, by full path.</summary>
    private readonly Dictionary<string, string> _open = new(Paths);

    /// <summary>When each file was last written, as of the time it was read.</summary>
    private readonly Dictionary<string, DateTime> _read = new(Paths);

    /// <summary>Each folder that was looked in, and when a file was last made in it, renamed or deleted.</summary>
    private readonly Dictionary<string, DateTime> _folders = new(StringComparer.Ordinal);

    /// <summary>Every C# file found in them. One a project leaves out is found and stays out.</summary>
    private readonly HashSet<string> _found = new(Paths);

    /// <summary>What each file that is gone was of, the app or a project, which it is of again once it is back.</summary>
    private readonly Dictionary<string, IReadOnlyList<ReferencedProject?>> _gone = new(Paths);

    /// <summary>The app's folder, whose files are no project's here, and the folder of each project it references.</summary>
    private readonly Dictionary<string, ReferencedProject?> _roots = new(Paths);

    /// <summary>Takes the files of <paramref name="app"/> as read, all but those written since <paramref name="opened"/>, and holds no buffer.</summary>
    public void Start(HandedSources app, string projectDirectory, DateTime opened)
    {
        _open.Clear();
        _read.Clear();
        _folders.Clear();
        _found.Clear();
        _gone.Clear();
        _roots.Clear();
        _roots[FullPath(projectDirectory)] = null;
        foreach (var project in app.Projects.Keys.Where(project => !HandedSources.IsAPackage(project))) _roots.TryAdd(FullPath(project.Directory), project);
        foreach (var file in _roots.Keys.SelectMany(Look)) _found.Add(file);
        // One written while the app was being read is read again.
        foreach (var file in app.Written.Select(tree => Path.GetFullPath(tree.FilePath)))
            if (File.GetLastWriteTimeUtc(file) is var written && written < opened) _read[file] = Settled(written);
    }

    /// <summary>What has changed in <paramref name="app"/> once the editor holds <paramref name="buffers"/> unsaved and no other, or the ones it
    /// held where they are null. Taken together: a buffer that cannot be read leaves the ones held as they were.</summary>
    public IReadOnlyList<SourceEdit> Follow(HandedSources app, IReadOnlyList<OpenBuffer>? buffers)
    {
        var open = buffers is null ? new Dictionary<string, string>(_open, Paths) : new Dictionary<string, string>(Paths);
        foreach (var buffer in buffers ?? [])
            if (!string.IsNullOrEmpty(buffer.Path)) open[Path.GetFullPath(buffer.Path)] = buffer.Text ?? "";

        var edits = new List<SourceEdit>();
        var held = new HashSet<string>(Paths);
        // A file two projects compile has a tree in each, and one text.
        foreach (var file in app.Written.GroupBy(tree => Path.GetFullPath(tree.FilePath), Paths))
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

        foreach (var file in Made().Concat(open.Keys.Where(file => !_found.Contains(file))).Distinct(Paths).ToList())
        {
            // One of a package, whose files are its author's, or of a project the app does not reference declares nothing here.
            if (held.Contains(file) || app.PackFiles.Contains(file) || app.ProjectThatHolds(file) is not null) continue;
            if (!_gone.TryGetValue(file, out var holders)) holders = IsOfARoot(file, out var root) ? [root] : [];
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
            if (!closed && _read.TryGetValue(file, out var read) && read == File.GetLastWriteTimeUtc(file)) return false;
            if (File.Exists(file))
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
            var written = File.GetLastWriteTimeUtc(file);
            text = File.ReadAllText(file);
            _read[file] = Settled(written);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            text = "";
            // Looked for again at the next question.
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

    /// <summary>The C# files of <paramref name="folder"/> and below: what a build writes is no source, and a folder that holds a project of its own
    /// is that project's.</summary>
    private List<string> Look(string folder)
    {
        var files = new List<string>();
        var folders = new Stack<string>([folder]);
        while (folders.TryPop(out var at))
        {
            try
            {
                // Before what it holds is read: a file made meanwhile is met at the next look.
                _folders[at] = Settled(Directory.GetLastWriteTimeUtc(at));
                files.AddRange(Directory.EnumerateFiles(at, "*.cs"));
                foreach (var below in Directory.EnumerateDirectories(at))
                    if (!IsABuilds(below) && !HoldsAProject(below)) folders.Push(below);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // A folder that went while it was looked for holds nothing.
            }
        }
        return files;
    }

    /// <summary>Whether <paramref name="file"/> is one of the app, or of a <paramref name="project"/> it references: the first folder above it that
    /// holds a project is that one's.</summary>
    private bool IsOfARoot(string file, out ReferencedProject? project)
    {
        project = null;
        for (var at = Path.GetDirectoryName(file); at is not null; at = Path.GetDirectoryName(at))
        {
            if (_roots.TryGetValue(at, out project)) return true;
            if (IsABuilds(at) || HoldsAProject(at)) return false;
        }
        return false;
    }

    /// <summary>A time that says what it was read for has not changed since, or none: a disk keeps no time finer than its own, two seconds on
    /// some, and what is written twice within one says so once.</summary>
    private static DateTime Settled(DateTime written) => written < DateTime.UtcNow.AddSeconds(-2) ? written : default;

    private static bool IsABuilds(string folder) => Path.GetFileName(folder) is "bin" or "obj" or "node_modules" or ['.', ..];

    private static bool HoldsAProject(string folder) => Directory.Exists(folder) && Directory.EnumerateFiles(folder, "*.*proj").Any();

    private static string FullPath(string folder) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
}
