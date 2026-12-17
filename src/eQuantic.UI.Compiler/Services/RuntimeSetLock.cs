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
/// The lock is a file in the temporary folder named by a hash of the folder's full path, opened with no sharing, which
/// .NET makes an exclusive lock on every system and which the system releases when the process ends, however it ends.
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

    /// <summary>The lock file that guards <paramref name="folder"/>, the same for every build that names that folder.</summary>
    public static string FileFor(string folder) => Path.Combine(Path.GetTempPath(), "equantic-runtime-set",
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFullPath(folder))))[..32].ToLowerInvariant() + ".lock");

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
        return Alive(holder)
            ? $"It is held by process {holder} ({Line("command")}), since {Line("since")}."
            : $"The note beside the lock names process {holder}, which has ended, so which process holds it is unknown.";
    }

    /// <summary>Whether a process with <paramref name="pid"/> is running.</summary>
    private static bool Alive(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            return !process.HasExited;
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
