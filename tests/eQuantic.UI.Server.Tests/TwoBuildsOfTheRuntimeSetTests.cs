using System.Diagnostics;
using System.Text.Json;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// Two builds of the runtime's set into the same folders write them one at a time (#2473). Two builds of the Server from
/// one checkout in different configurations share the scratch folder and the served one: each run deleted the scratch
/// folder the other's bun was still reading, both wrote the one served folder, and one of them failed on a missing entry
/// or chunk. Each folder is now held by one run at a time (<see cref="RuntimeSetLock"/>).
/// </summary>
public class TwoBuildsOfTheRuntimeSetTests
{
    /// <summary>
    /// A run waits while another holds a folder it writes, and writes nothing until that one lets go: held here by the
    /// test, as a build of the other configuration would hold it. Without the lock, the run wrote the whole set at once.
    /// </summary>
    [Fact]
    public void ARun_WaitsWhileAnotherHoldsTheServedFolder_ThenWritesTheSet()
    {
        WithFolders((served, scratch) =>
        {
            using var other = new FileStream(LockFile(served), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            using var run = ChildProcess.Started("dotnet", RuntimeSetRun.Arguments(served, scratch));
            var output = run.StandardOutput.ReadToEndAsync();
            var error = run.StandardError.ReadToEndAsync();

            // A set takes a few seconds to build, even on a loaded machine: a run that does not wait writes it well within this.
            var wrote = Poll(TimeSpan.FromSeconds(40), () => run.HasExited || File.Exists(Path.Combine(served, "runtime.js")));
            if (run.HasExited)
                run.ExitCode.Should().Be(-1, $"eqc ended while the folder was held, which it never does: {output.Result}{error.Result}");
            wrote.Should().BeFalse("the run waits for the build that holds the served folder, and writes nothing meanwhile");

            other.Dispose();
            run.WaitForExit(TimeSpan.FromMinutes(5)).Should().BeTrue("the run goes on once the other build lets go");
            run.ExitCode.Should().Be(0, $"eqc builds the runtime's set: {output.Result}{error.Result}");
            output.Result.Should().Contain("another build is writing the runtime's set", "it says why it waited");
            File.Exists(Path.Combine(served, "runtime.js")).Should().BeTrue("the set is written once it may be");
        });
    }

    /// <summary>
    /// Two runs started together into the same scratch folder and the same served one, as two configurations build the
    /// Server, both succeed, and the served folder holds every file the set's manifest names.
    /// </summary>
    [Fact]
    public void TwoRunsAtOnce_BothSucceed_AndTheServedFolderHoldsTheWholeSet()
    {
        WithFolders((served, scratch) =>
        {
            var runs = Enumerable.Range(0, 2).Select(_ => ChildProcess.Started("dotnet", RuntimeSetRun.Arguments(served, scratch)))
                .Select(run => (Run: run, Output: run.StandardOutput.ReadToEndAsync(), Error: run.StandardError.ReadToEndAsync()))
                .ToList();
            // Both are waited for before either is judged, so a run that failed never leaves the other writing into
            // the folders the test removes.
            var ended = runs.Select(run => run.Run.WaitForExit(TimeSpan.FromMinutes(10))).ToList();
            var results = runs.Select(run => (Code: run.Run.HasExited ? run.Run.ExitCode : -1,
                Said: run.Output.IsCompleted && run.Error.IsCompleted ? run.Output.Result + run.Error.Result : "")).ToList();
            foreach (var (run, _, _) in runs)
            {
                if (!run.HasExited) run.Kill(entireProcessTree: true);
                run.Dispose();
            }
            ended.Should().AllBeEquivalentTo(true, "each run ends");
            foreach (var (code, said) in results)
                code.Should().Be(0, $"each run builds the runtime's set: {said}");

            using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(served, "runtime.modules.json")));
            var named = manifest.RootElement.GetProperty("imports").EnumerateObject()
                .SelectMany(file => file.Value.EnumerateArray().Select(import => import.GetString()!).Prepend(file.Name))
                .Distinct(StringComparer.Ordinal).ToList();
            named.Should().NotBeEmpty("the manifest names the set's files");
            named.Where(file => !File.Exists(Path.Combine(served, file))).Should().BeEmpty(
                "the served folder holds every file the manifest names, whichever run wrote it last");
        });
    }

    /// <summary>
    /// One folder named two ways is one lock: through a link, as this machine's checkout is reached both as
    /// <c>~/projects/…</c> and as the path the link leads to, and in another case, which macOS and Windows match regardless
    /// of it. Keyed by the path as written, two builds of one checkout started from either took two locks and wrote the
    /// folders at once. The folder need not exist yet: a served folder does not before its first build.
    /// </summary>
    [Fact]
    public void OneFolderNamedTwoWays_IsOneLock()
    {
        var real = Directory.CreateTempSubdirectory("eq-runtime-set-real-").FullName;
        var link = real + "-link";
        var served = Path.Combine(real, "runtime");
        try
        {
            try
            {
                Directory.CreateSymbolicLink(link, real);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                return; // A Windows account without the right to make links: no folder is named through one there.
            }
            var names = new[] { Path.Combine(link, "runtime"), Path.Combine(real, "RUNTIME"), Path.Combine(link, "Runtime") };
            var one = RuntimeSetLock.FileFor(served);
            names.Select(RuntimeSetLock.FileFor).Should().OnlyContain(file => file == one,
                "a folder is one lock, whichever way a build names it");
            RuntimeSetLock.FileFor(Path.Combine(real, "caf\u00e9")).Should().Be(RuntimeSetLock.FileFor(Path.Combine(real, "cafe\u0301")),
                "one name written in its two Unicode forms is one folder to macOS, and one lock");

            using var holder = RuntimeSetLock.Take(served, TextWriter.Null, TimeSpan.FromSeconds(1));
            var throughTheLink = () => RuntimeSetLock.Take(names[0], TextWriter.Null, TimeSpan.FromSeconds(1));
            throughTheLink.Should().Throw<TimeoutException>("a build naming the folder through the link waits for its holder");
        }
        finally
        {
            Forget(served);
            if (Directory.Exists(link)) Directory.Delete(link);
            Directory.Delete(real, recursive: true);
        }
    }

    /// <summary>
    /// A run that cannot hold a folder in time fails, never waits for good, and its message names the folder and the
    /// process holding it, read from the note the holder wrote. A build's patience is ten minutes, this one's two seconds.
    /// </summary>
    [Fact]
    public void ARun_ThatCannotHoldTheFolderInTime_Fails_NamingTheFolderAndItsHolder()
    {
        var folder = Path.Combine(Path.GetTempPath(), $"eq-runtime-set-held-{Guid.NewGuid():N}");
        try
        {
            using var holder = RuntimeSetLock.Take(folder, TextWriter.Null, TimeSpan.FromSeconds(1));
            var log = new StringWriter();

            var waiting = () => RuntimeSetLock.Take(folder, log, TimeSpan.FromSeconds(2));

            waiting.Should().Throw<TimeoutException>().Which.Message.Should()
                .Contain(folder, "the message names the folder it could not hold")
                .And.Contain($"held by process {Environment.ProcessId}", "and the process holding it, from its note");
            log.ToString().Should().Contain("waiting for it", "it said why it waited before it gave up");
        }
        finally
        {
            Forget(folder);
        }
    }

    /// <summary>
    /// The note only informs, and the lock decides: a note left by a process that has ended is said to be one, never
    /// named as the holder.
    /// </summary>
    [Fact]
    public void ANoteWhoseProcessHasEnded_IsSaidToBeOne()
    {
        var folder = Path.Combine(Path.GetTempPath(), $"eq-runtime-set-held-{Guid.NewGuid():N}");
        using var ended = ChildProcess.Started("dotnet", ["--version"]);
        ended.StandardOutput.ReadToEnd();
        ended.StandardError.ReadToEnd();
        ended.WaitForExit();
        using var other = new FileStream(LockFile(folder), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        File.WriteAllText(RuntimeSetLock.NoteFor(folder), $"pid {ended.Id}\nsince 2026-12-17T00:00:00Z\ncommand dotnet\n");
        try
        {
            var waiting = () => RuntimeSetLock.Take(folder, TextWriter.Null, TimeSpan.FromSeconds(1));

            waiting.Should().Throw<TimeoutException>().Which.Message.Should().Contain(
                $"names process {ended.Id}, which has ended", "a note whose process has ended is no holder");
        }
        finally
        {
            other.Dispose();
            Forget(folder);
        }
    }

    /// <summary>The lock file a build holds <paramref name="folder"/> by, as eqc names it.</summary>
    private static string LockFile(string folder)
    {
        var path = RuntimeSetLock.FileFor(folder);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        return path;
    }

    /// <summary>Removes the lock file of <paramref name="folder"/> and its note, once nothing holds it: each test names
    /// folders of its own, which would otherwise leave a lock file behind every run.</summary>
    private static void Forget(string folder)
    {
        File.Delete(RuntimeSetLock.NoteFor(folder));
        File.Delete(RuntimeSetLock.FileFor(folder));
    }

    /// <summary>Whether <paramref name="happened"/> came true within <paramref name="patience"/>.</summary>
    private static bool Poll(TimeSpan patience, Func<bool> happened)
    {
        var watch = Stopwatch.StartNew();
        while (watch.Elapsed < patience)
        {
            if (happened()) return true;
            Thread.Sleep(250);
        }
        return happened();
    }

    /// <summary>Runs <paramref name="test"/> with a served folder of its own and a scratch folder beside the runtime's source.</summary>
    private static void WithFolders(Action<string, string> test)
    {
        var work = Directory.CreateTempSubdirectory("eq-runtime-set-").FullName;
        var scratch = RuntimeSetRun.ScratchBesideTheSource();
        var served = Path.Combine(work, "runtime");
        try
        {
            test(served, scratch);
        }
        finally
        {
            Forget(served);
            Forget(scratch);
            Directory.Delete(work, recursive: true);
            if (Directory.Exists(scratch)) Directory.Delete(scratch, recursive: true);
        }
    }
}
