using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;

namespace eQuantic.UI.Tests;

/// <summary>
/// How a test starts a program and reads what it wrote (#971): its arguments go to it as a
/// list, never through a shell, both of its streams drain from the start, so a child that fills the
/// pipe nobody is reading never stops on it, and ONE deadline holds the whole run, the exit and the
/// end of both streams alike.
/// <para>
/// A stream ends when the last process holding its write end closes it, not when the program exits.
/// A program that leaves a child running with its output is a program whose output does not end while
/// that child lives, and the Web suite hung on exactly that, every thread waiting, until someone killed
/// it: a probe's <c>dotnet build</c> exited, a worker node it had started kept the probe's stdout and
/// stderr, idle and reusable, and the reads waited for it with no deadline. So a run that has not
/// ended by its deadline fails as a <see cref="TimeoutException"/> naming the command, whichever part
/// of it is late, and never holds the test host.
/// </para>
/// <para>
/// Linked into each test project that starts a program, and every process a test starts goes through
/// it: <see cref="Run"/> for one whose end the test waits for, <see cref="Dotnet"/> for <c>dotnet</c>,
/// which also starts it so that nothing it starts outlives it, and <see cref="Started"/> for one the
/// code under test owns. <c>ChildProcessTests</c> fails on one started anywhere else.
/// </para>
/// </summary>
internal static class ChildProcess
{
    /// <summary>
    /// What a <c>dotnet</c> a test starts runs under, beneath what the caller hands it: a build that
    /// leaves nothing running behind it, and no worker node handed the test's pipes.
    /// <list type="bullet">
    /// <item><c>MSBUILDENSURESTDOUTFORTASKPROCESSES</c> is taken away. <c>dotnet test</c> sets it for its
    /// own build, the test host carries it, and every child the host starts inherits it. With it, MSBuild
    /// starts each worker node on its own stdout and stderr, which are the test's pipes, and a node is
    /// reusable: it outlives the build, idle, for as long as later builds keep taking it. Measured on a
    /// probe's build (#971): it exited after two seconds and its streams were still open thirty seconds
    /// later, held by the node it started; without the variable, the node held neither.</item>
    /// <item><c>MSBUILDDISABLENODEREUSE=1</c>: the worker nodes end with the build.</item>
    /// <item><c>DOTNET_CLI_USE_MSBUILD_SERVER=0</c>, and <c>UseSharedCompilation=false</c>, a property
    /// MSBuild reads from the environment as it reads every variable: no MSBuild server and no compiler
    /// server outlives the build either.</item>
    /// <item><c>MSBUILDLOGALLENVIRONMENTVARIABLES</c> and <c>MSBUILDLOGPROPERTYTRACKING</c> are taken away: the first
    /// writes every variable of the environment into the logs of a build, the second every read and reassignment of a
    /// property, so a case that reads a binary log back for a value that must not be in it would answer for the machine
    /// it ran on and not for the build.</item>
    /// </list>
    /// </summary>
    private static readonly KeyValuePair<string, string?>[] OwnBuild =
    [
        new("MSBUILDENSURESTDOUTFORTASKPROCESSES", null),
        new("MSBUILDLOGALLENVIRONMENTVARIABLES", null),
        new("MSBUILDLOGPROPERTYTRACKING", null),
        new("MSBUILDDISABLENODEREUSE", "1"),
        new("DOTNET_CLI_USE_MSBUILD_SERVER", "0"),
        new("UseSharedCompilation", "false"),
    ];

    /// <summary>
    /// <c>dotnet</c> with <paramref name="arguments"/>, as <see cref="Run"/> starts a program, under
    /// <see cref="OwnBuild"/>, then the recording <see cref="Recording"/> sets up, then
    /// <paramref name="environment"/>, so that a caller's own setting of any of those variables wins.
    /// <para>
    /// Whatever the build answers, the run fails when a project the build ran a target on keeps its
    /// outputs inside this checkout (#2011). Those outputs are the checkout's own, and every other
    /// test's build that reaches the same project writes them too: two builds compiling
    /// <c>src/eQuantic.UI.Primitives</c> into its <c>obj</c> at once is how the macOS job read its
    /// reference assembly half written. A test that builds a project of the checkout hands the build a
    /// folder of its own with <c>-p:ArtifactsPath=</c>, which takes every project's <c>obj</c>, <c>bin</c>
    /// and restore output there.
    /// </para>
    /// </summary>
    public static (int ExitCode, string Output, string Error) Dotnet(
        IReadOnlyList<string> arguments,
        TimeSpan deadline,
        string? workingDirectory = null,
        IReadOnlyDictionary<string, string>? environment = null)
    {
        var record = Directory.CreateTempSubdirectory("eq-outputs-");
        try
        {
            var ran = Run("dotnet", arguments, deadline, workingDirectory,
                [.. OwnBuild, .. Recording(record.FullName),
                 .. environment?.Select(setting => KeyValuePair.Create(setting.Key, (string?)setting.Value)) ?? []]);
            if (SharedOutputs(record.FullName) is { Count: > 0 } shared)
                throw new InvalidOperationException(
                    $"dotnet {string.Join(' ', arguments)} ran a target on a project that keeps its outputs inside the "
                    + "checkout, where every other test's build that reaches it writes them too, and two builds writing the "
                    + "same obj at once is how a reference assembly was read half written (#2011). Hand the build a folder "
                    + "of the test's own with -p:ArtifactsPath=<folder>, which takes every project's obj, bin and restore "
                    + "output there.\n" + string.Join('\n', shared));
            return ran;
        }
        finally
        {
            try { record.Delete(recursive: true); }
            catch (IOException) { /* a temporary folder */ }
        }
    }

    /// <summary>
    /// <c>git</c> with <paramref name="arguments"/>, as <see cref="Run"/> starts a program, both of its
    /// streams read as UTF-8 (#2172).
    /// <para>
    /// Git writes what it holds as bytes: a file's content as the file holds it, and paths and commit
    /// messages in UTF-8, its default for both. Handed no encoding, .NET reads a program's streams on
    /// Windows in the console's code page, 437 on the Windows 11 host that measured it, where Linux and
    /// macOS read UTF-8. So "—" arrived as "ΓÇö" there, and the cases that write what git showed them and
    /// diff it again read the patch mangled twice and failed on lines that are equal. Every test that
    /// runs git goes through here, and <c>ChildProcessTests</c> fails on one that does not.
    /// </para>
    /// </summary>
    public static (int ExitCode, string Output, string Error) Git(
        IReadOnlyList<string> arguments,
        TimeSpan deadline,
        string? workingDirectory = null) =>
        Run("git", arguments, deadline, workingDirectory, encoding: GitText);

    /// <summary>What git writes, read without the byte-order mark a decoder never needs.</summary>
    private static readonly Encoding GitText = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    /// <summary>
    /// What MSBuild imports into every project it evaluates for a <c>dotnet</c> a test starts: a target
    /// it runs before any other target of the project, which writes the project's path and where it
    /// keeps its outputs into a file of its own in the folder <c>EqTestOutputsRecord</c> names. The
    /// values are the project's own evaluation, read at the moment it builds, so no list of folders is
    /// written here by hand. A project MSBuild only evaluates, for <c>-getProperty</c>, runs no target
    /// and writes nothing, and records nothing either.
    /// </summary>
    private const string OutputsRecorder = """
        <Project InitialTargets="_EqTestRecordOutputs">
          <Target Name="_EqTestRecordOutputs" Condition="'$(EqTestOutputsRecord)' != ''">
            <WriteLinesToFile
              File="$(EqTestOutputsRecord)/$([System.Guid]::NewGuid().ToString('n')).txt"
              Lines="$(MSBuildProjectFullPath);BaseIntermediateOutputPath=$(BaseIntermediateOutputPath);IntermediateOutputPath=$(IntermediateOutputPath);MSBuildProjectExtensionsPath=$(MSBuildProjectExtensionsPath);BaseOutputPath=$(BaseOutputPath);OutDir=$(OutDir)" />
          </Target>
        </Project>

        """;

    /// <summary>
    /// <see cref="OutputsRecorder"/> on disk, written once and named by its content, so two test hosts
    /// running at once share the one file and an older recorder is never read for a newer one. It is
    /// written beside its final name and moved there, so a build never reads it half written, and a move
    /// that finds the name taken leaves it alone: another host moved the same bytes there first, and
    /// replacing a file a build of that host has open fails on Windows.
    /// </summary>
    private static readonly Lazy<string> RecorderFile = new(() =>
    {
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(OutputsRecorder)))[..16];
        var path = Path.Combine(Path.GetTempPath(), $"eq-outputs-recorder-{hash}.targets");
        if (!File.Exists(path))
        {
            var staged = $"{path}.{Guid.NewGuid():n}";
            File.WriteAllText(staged, OutputsRecorder);
            try { File.Move(staged, path); }
            catch (IOException) when (File.Exists(path)) { File.Delete(staged); }
        }
        return path;
    });

    /// <summary>
    /// The variables that make MSBuild run <see cref="OutputsRecorder"/> in every project, the inner
    /// builds and the outer build of one that targets several frameworks alike, writing into
    /// <paramref name="record"/>. MSBuild reads each variable as a property. The web SDK hands
    /// <c>CustomAfterMicrosoftCommonTargets</c> to the projects it reads the sources of, so the
    /// recorder takes the import that comes before.
    /// </summary>
    private static KeyValuePair<string, string?>[] Recording(string record) =>
    [
        new("CustomBeforeMicrosoftCommonTargets", RecorderFile.Value),
        new("CustomBeforeMicrosoftCommonCrossTargetingTargets", RecorderFile.Value),
        new("EqTestOutputsRecord", record),
    ];

    /// <summary>
    /// This checkout's root, from this file's place in it, ending in a separator. It holds the
    /// repository's <c>global.json</c>, or the source path this file was compiled under is not the
    /// checkout's (a build that maps it, as a deterministic one does), and every output would read as
    /// outside it: that fails here, at the first start, rather than letting every build through.
    /// </summary>
    private static readonly string Checkout = CheckoutRoot();

    private static string CheckoutRoot()
    {
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Here())!, "..", "..")));
        if (!File.Exists(Path.Combine(root, "global.json")))
            throw new InvalidOperationException(
                $"'{root}', the checkout this file was compiled in, holds no global.json, so the guard of #2011 cannot "
                + "tell a build's outputs inside it from those outside.");
        return root + Path.DirectorySeparatorChar;
    }

    private static string Here([CallerFilePath] string path = "") => path;

    /// <summary>
    /// Every output a project recorded in <paramref name="record"/> keeps inside <see cref="Checkout"/>,
    /// once each, as "project: property = path". A record is the project's full path on its first line,
    /// then one property a line, read against the project's folder as MSBuild reads it.
    /// </summary>
    private static List<string> SharedOutputs(string record)
    {
        var comparison = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var shared = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(record))
        {
            var lines = File.ReadAllLines(file);
            var folder = Path.GetDirectoryName(lines[0])!;
            foreach (var line in lines.Skip(1))
            {
                var at = line.IndexOf('=');
                if (at < 0 || at == line.Length - 1) continue;
                var path = Path.GetFullPath(Path.Combine(folder, line[(at + 1)..]));
                if (path.StartsWith(Checkout, comparison)) shared.Add($"{lines[0]}: {line[..at]} = {path}");
            }
        }
        return [.. shared];
    }

    /// <summary>
    /// Runs <paramref name="program"/> with <paramref name="arguments"/> in
    /// <paramref name="workingDirectory"/>, this process's own when it is null, with
    /// <paramref name="environment"/> over this process's own, in order, a null value removing the
    /// variable it names, and answers its exit code and what it wrote to each stream, read as
    /// <paramref name="encoding"/> when one is given. A program still running at
    /// <paramref name="deadline"/> is killed with every process it started; one that exited while a
    /// process it left behind still holds its output is left to it. Either way the run fails as a
    /// <see cref="TimeoutException"/> naming the command.
    /// <para>
    /// With <paramref name="work"/>, the program is held to its own processor time as well, and killed
    /// once it has used that much: a deadline on the WORK it does, which a loop that never ends exhausts
    /// whatever the machine's load, and which a run waiting for a processor does not spend (#1850). The
    /// clock deadline then only catches a program that waits without working. A conformance case on a
    /// machine at a load of 160 over 14 cores gets about a ninth of a core, so a walk of three seconds
    /// alone took longer than the twenty a clock deadline gave it and failed with nothing wrong with it.
    /// </para>
    /// <para>
    /// The conformance suite runs a program through here thousands of times, so the run costs what
    /// starting a process costs and the deadline nothing more: blocking waits on one clock read as a
    /// timestamp, and the command written out only for the failure that names it.
    /// </para>
    /// </summary>
    public static (int ExitCode, string Output, string Error) Run(
        string program,
        IReadOnlyList<string> arguments,
        TimeSpan deadline,
        string? workingDirectory = null,
        IEnumerable<KeyValuePair<string, string?>>? environment = null,
        Encoding? encoding = null,
        TimeSpan? work = null,
        string? input = null)
    {
        var started = Stopwatch.GetTimestamp();
        using var process = Started(program, arguments, workingDirectory, environment, encoding, input is not null);
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        // What a program reads from stdin, written whole and then closed, so a program that reads to the end of its
        // input ends: a host of a line protocol, say. Beside the wait, since a pipe holds little and a program that
        // reads none of it would hold this run past its deadline.
        if (input is not null)
        {
            var stdin = process.StandardInput;
            _ = Task.Run(() => Say(stdin, input));
        }

        if (WaitForExit(process, started, deadline, work) is { } late)
        {
            try { process.Kill(entireProcessTree: true); }
            catch (InvalidOperationException) { /* it exited between the deadline and the kill */ }
            // What it said before it was stopped is what says WHERE it stopped: a timeout with no output is a failure
            // nobody can read, as the Mac's real-window test was on its first GitHub runner (#2234).
            throw new TimeoutException($"{Command(process.StartInfo)} did not finish within {late}, and was killed with every process it started."
                + Said("stdout", output) + Said("stderr", error));
        }
        if (!output.Wait(Left()) || !error.Wait(Left()))
            throw new TimeoutException(
                $"{Command(process.StartInfo)} exited with code {process.ExitCode}, and its output had not ended within {deadline}: "
                + "a process it started still holds its stdout or stderr.");
        return (process.ExitCode, output.Result, error.Result);

        TimeSpan Left() => deadline - Stopwatch.GetElapsedTime(started) is var left && left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }

    /// <summary>Writes a program's whole input and closes it. A program that ended, or was stopped, before it read it all
    /// is no failure of the write: its exit code and what it said are the answer.</summary>
    private static void Say(StreamWriter stdin, string input)
    {
        try
        {
            using (stdin) stdin.Write(input);
        }
        catch (Exception ended) when (ended is IOException or ObjectDisposedException) { }
    }

    /// <summary>The last lines a stopped process wrote to one of its streams, for the message that says it was
    /// stopped; nothing when the stream did not end in a few seconds or said nothing.</summary>
    private static string Said(string stream, Task<string> text)
    {
        // A read that failed (a pipe broken by the kill) says nothing rather than taking the timeout's place.
        try { if (!text.Wait(TimeSpan.FromSeconds(5))) return ""; }
        catch (AggregateException) { return ""; }
        if (text.Result.Length == 0) return "";
        var lines = text.Result.TrimEnd('\n').Split('\n');
        return $"\nIts {stream}, last {Math.Min(lines.Length, 40)} lines:\n" + string.Join('\n', lines.TakeLast(40));
    }

    /// <summary>
    /// Waits for <paramref name="process"/> to exit, and answers null when it did, or what it ran out of:
    /// <paramref name="deadline"/> on the clock, or <paramref name="work"/> of its own processor time. The
    /// wait for the work is taken on the clock in slices of the work still left, and the time is read only
    /// when a slice ends: a process of one busy thread spends at most the slice, and one of several may
    /// spend a multiple of it before it is read, which a deadline allows. A slice is a whole millisecond
    /// at least, as the wait counts in milliseconds and would not wait at all for less.
    /// </summary>
    /// <para>
    /// <paramref name="read"/> reads the time, the process's own <see cref="Process.TotalProcessorTime"/>
    /// unless a test hands another, to fail as a platform's read fails.
    /// </para>
    internal static string? WaitForExit(Process process, long started, TimeSpan deadline, TimeSpan? work,
        Func<Process, TimeSpan>? read = null)
    {
        if (work is not { } budget) return process.WaitForExit(deadline) ? null : $"{deadline}";
        while (true)
        {
            var clockLeft = deadline - Stopwatch.GetElapsedTime(started);
            if (clockLeft <= TimeSpan.Zero) return process.WaitForExit(0) ? null : $"{deadline}";
            var used = ProcessorTime(process, read ?? (running => running.TotalProcessorTime));
            if (used is null) return process.WaitForExit(clockLeft) ? null : $"{deadline}";
            var workLeft = budget - used.Value;
            if (workLeft <= TimeSpan.Zero) return process.WaitForExit(0) ? null : $"{budget} of its own processor time";
            var slice = workLeft < clockLeft ? workLeft : clockLeft;
            if (process.WaitForExit(TimeSpan.FromMilliseconds(Math.Ceiling(slice.TotalMilliseconds)))) return null;
        }
    }

    /// <summary>
    /// The processor time a running process has used, every thread of it, or null where there is none to
    /// read: it has exited, or it cannot be read, and the wait is then left to the clock, which answers at
    /// once for a process that has exited. A read never fails the run. A process may exit between the check
    /// for its exit and the read, and the read then fails in the platform's words: .NET answers an
    /// <see cref="InvalidOperationException"/> where it saw the exit, and on Linux a
    /// <see cref="Win32Exception"/> ("Unable to retrieve the specified information about the process or
    /// thread") once the process's <c>/proc</c> entry went with its reaping, which a conformance case on
    /// CI met as its answer (#1850).
    /// </summary>
    private static TimeSpan? ProcessorTime(Process process, Func<Process, TimeSpan> read)
    {
        try
        {
            process.Refresh();
            return process.HasExited ? null : read(process);
        }
        catch (Exception unread) when (unread is InvalidOperationException or Win32Exception or NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>
    /// <paramref name="program"/> started as <see cref="Run"/> starts one, both streams redirected,
    /// and handed back running, for the code under test that owns its run: a test that waits for a
    /// program's end and reads what it wrote goes through <see cref="Run"/>, which holds both to the
    /// deadline. Whoever takes it waits for it, reads it, and stops it.
    /// </summary>
    public static Process Started(
        string program,
        IReadOnlyList<string> arguments,
        string? workingDirectory = null,
        IEnumerable<KeyValuePair<string, string?>>? environment = null,
        Encoding? encoding = null,
        bool redirectInput = false)
    {
        var info = new ProcessStartInfo(program)
        {
            RedirectStandardInput = redirectInput,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            // UTF-8 with no mark before it, which a line protocol would read as part of its first line.
            StandardInputEncoding = redirectInput ? new UTF8Encoding(encoderShouldEmitUTF8Identifier: false) : null,
            StandardOutputEncoding = encoding,
            StandardErrorEncoding = encoding,
            CreateNoWindow = true,
            WorkingDirectory = workingDirectory ?? string.Empty,
        };
        // By index, and the environment only when there is one: enumerating either through its
        // interface would allocate on every run of the conformance suite's hot path.
        for (var i = 0; i < arguments.Count; i++) info.ArgumentList.Add(arguments[i]);
        if (environment is not null)
            foreach (var (name, value) in environment)
            {
                if (value is null) info.Environment.Remove(name);
                else info.Environment[name] = value;
            }
        // A program a test has just written may be held open for writing by a process another test forked
        // in that moment, until that process execs, and Linux refuses to start it meanwhile (ETXTBSY,
        // "Text file busy"). It goes away by itself, so the start is tried again, on that error alone and
        // for a bounded time (#1206).
        var busySince = Stopwatch.GetTimestamp();
        while (true)
        {
            try
            {
                return Process.Start(info)!;
            }
            catch (Win32Exception busy) when (busy.NativeErrorCode == TextFileBusy
                && Stopwatch.GetElapsedTime(busySince) < BusyDeadline)
            {
                Thread.Sleep(10);
            }
        }
    }

    /// <summary>The <c>errno</c> a start answers while the program is open for writing somewhere.</summary>
    private const int TextFileBusy = 26;

    /// <summary>How long a start waits for a program to be let go of: a forked process lets go when it
    /// execs, which takes milliseconds, so ten seconds is a program something keeps writing.</summary>
    private static readonly TimeSpan BusyDeadline = TimeSpan.FromSeconds(10);

    private static string Command(ProcessStartInfo info) => string.Join(' ', [info.FileName, .. info.ArgumentList]);
}
