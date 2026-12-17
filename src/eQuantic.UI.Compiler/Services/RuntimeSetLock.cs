using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// A folder <see cref="RuntimeSetBuild"/> writes, held by one build of the runtime's set at a time, across processes
/// (#2473). Two builds of the Server from one checkout in different configurations, <c>dotnet watch</c> rebuilding Debug
/// beside <c>dotnet test -c Release</c>, share the scratch folder and the served one: each run deleted the scratch folder
/// the other's bun was still reading, and both wrote the one served folder, so one of them failed on a missing entry or
/// chunk.
/// <para>
/// The lock is a file in the user's own data folder, named by a hash of the folder's IDENTITY, opened with no sharing,
/// which .NET makes an exclusive lock on every system and which the system releases when the process ends, however it
/// ends. The identity is the path with every link resolved and its case folded, so one folder reached as
/// <c>~/projects/…</c> through a link and as the path the link leads to, or typed in another case on a system that
/// matches names regardless of it, is one lock. The user's data folder, not the temporary one, since a process can be
/// started with a temporary folder of its own. So the lock is the user's: builds of one checkout by two accounts, or under
/// another <c>HOME</c>, keep two locks, and the flows this serves, a developer's own builds side by side, are one user's.
/// It is the mechanism NuGet uses for the same problem (its concurrency utilities key a lock file by a hash of the path
/// they guard). A second build waits for the first, then finds the set it would write already in place: the served
/// folder is written file by file, a file of the same bytes left alone (#2416), so it writes nothing.
/// </para>
/// <para>
/// The holder writes a note beside the lock, its process and since when, which only a build that gave up waiting reads,
/// to say who held the folder. The lock decides and the note only informs: a note whose process has ended says so.
/// </para>
/// </summary>
public sealed class RuntimeSetLock : IDisposable
{
    private readonly FileStream _held;
    private readonly string _note;

    private RuntimeSetLock(FileStream held, string note)
    {
        _held = held;
        _note = note;
    }

    /// <summary>The lock file that guards <paramref name="folder"/>, the same for every build that names that folder,
    /// however it names it.</summary>
    public static string FileFor(string folder) => Path.Combine(Locks,
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Identity(folder))))[..32].ToLowerInvariant() + ".lock");

    /// <summary>Where the locks are: the user's own data folder, or the temporary one where a system has none.</summary>
    private static string Locks =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) is { Length: > 0 } data
            ? data : Path.GetTempPath(), "eQuantic", "runtime-set-locks");

    /// <summary>
    /// <paramref name="folder"/> as the file system knows it: the nearest folder of it that exists, with every link on its
    /// path resolved, the rest as written, in one Unicode form and its case folded, as macOS and Windows match names. Folding
    /// where a system tells two names apart only makes two such folders share a lock, which costs a wait and never a
    /// clobbered set.
    /// </summary>
    private static string Identity(string folder)
    {
        var existing = Path.GetFullPath(folder);
        var rest = new Stack<string>();
        while (!Directory.Exists(existing) && Path.GetDirectoryName(existing) is { } parent)
        {
            rest.Push(Path.GetFileName(existing));
            existing = parent;
        }
        return rest.Aggregate(Resolved(existing, links: 0), Path.Combine).Normalize(NormalizationForm.FormC).ToUpperInvariant();
    }

    /// <summary><paramref name="path"/> with every link on it resolved, from its root down, past 40 links taken as
    /// written, the limit the systems put on a chain.</summary>
    private static string Resolved(string path, int links)
    {
        var root = Path.GetPathRoot(path)!;
        var resolved = root;
        foreach (var part in path[root.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            var next = Path.Combine(resolved, part);
            resolved = new DirectoryInfo(next).LinkTarget is { } target && links < 40
                ? Resolved(Path.GetFullPath(target, resolved), links + 1)
                : next;
        }
        return resolved;
    }

    /// <summary>The note beside the lock of <paramref name="folder"/>: the process holding it, and since when.</summary>
    public static string NoteFor(string folder) => FileFor(folder) + ".holder";

    /// <summary>
    /// Holds <paramref name="folder"/>, waiting while another build holds it, and saying so once in <paramref name="log"/>.
    /// </summary>
    /// <exception cref="TimeoutException">Another build held the folder for longer than <paramref name="patience"/>.</exception>
    public static RuntimeSetLock Take(string folder, TextWriter log, TimeSpan patience)
    {
        var path = FileFor(folder);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var waited = Stopwatch.StartNew();
        var told = false;
        while (true)
        {
            FileStream held;
            try
            {
                held = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (waited.Elapsed < patience)
            {
                if (!told)
                {
                    log.WriteLine($"eqc: another build is writing the runtime's set in {folder}, waiting for it");
                    told = true;
                }
                Thread.Sleep(200);
                continue;
            }
            catch (IOException exception)
            {
                throw new TimeoutException(
                    $"eqc: another build held {folder} for {patience.TotalSeconds:0} seconds, and the runtime's set was not "
                    + $"written. {Holder(folder)} The lock is {path}, which the system releases when the process holding it "
                    + "ends.", exception);
            }
            var note = NoteFor(folder);
            try
            {
                File.WriteAllText(note, $"pid {Environment.ProcessId}\nsince {DateTime.UtcNow:O}\ncommand {Environment.CommandLine}\n");
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // The note only informs, so the folder is held without it.
            }
            return new RuntimeSetLock(held, note);
        }
    }

    /// <summary>What the note beside the lock says of its holder, read when a build gives up waiting.</summary>
    private static string Holder(string folder)
    {
        var note = NoteFor(folder);
        var lines = File.Exists(note) ? File.ReadAllLines(note) : [];
        var pid = lines.Select(line => line.StartsWith("pid ", StringComparison.Ordinal) && int.TryParse(line[4..], out var id) ? id : (int?)null)
            .FirstOrDefault(id => id is not null);
        if (pid is not { } holder) return "No note says which process holds it.";
        string Line(string key) => lines.FirstOrDefault(line => line.StartsWith(key + " ", StringComparison.Ordinal))?[(key.Length + 1)..] ?? "?";
        DateTime? since = DateTime.TryParse(Line("since"), null, System.Globalization.DateTimeStyles.RoundtripKind, out var at) ? at : null;
        return Alive(holder, since)
            ? $"It is held by process {holder} ({Line("command")}), since {Line("since")}."
            : $"The note beside the lock names process {holder}, which has ended, so which process holds it is unknown.";
    }

    /// <summary>Whether the process with <paramref name="pid"/> that wrote a note at <paramref name="since"/> is running:
    /// a process of that id started after the note is another one, the id having been given again.</summary>
    private static bool Alive(int pid, DateTime? since)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            if (process.HasExited) return false;
            try
            {
                // Two seconds of slack: on Linux .NET derives a start time from the boot time in whole seconds, so a holder
                // that wrote its note within a second of starting can read as started after it.
                return since is not { } wrote || process.StartTime.ToUniversalTime() <= wrote.ToUniversalTime().AddSeconds(2);
            }
            catch (Exception exception) when (exception is InvalidOperationException or NotSupportedException
                                                  or System.ComponentModel.Win32Exception)
            {
                return true;
            }
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            return false;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return true; // There, but another user's: it is running.
        }
    }

    /// <summary>Lets the next build in, its note removed first, while the folder is still held.</summary>
    public void Dispose()
    {
        try
        {
            File.Delete(_note);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A note left behind only informs: the next holder writes its own.
        }
        _held.Dispose();
    }
}
