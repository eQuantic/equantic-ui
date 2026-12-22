using System.Diagnostics;
using eQuantic.UI.Server.HotReload;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The eqc a server keeps running for an app in development (#1276), played by a script that speaks
/// its protocol: <c>compile</c> on its standard input, one <c>@eqc</c> line of JSON in answer. Every
/// save used to start a new MSBuild and a new eqc, measured at 6.8s of MSBuild alone on CI (#900).
/// </summary>
public class RunningCompilerTests
{
    private const string Compiled = """{"compiled":true,"errors":[]}""";

    /// <summary>A stand-in eqc that answers every compile with <paramref name="answer"/>.</summary>
    private static ProcessStartInfo Answering(string answer)
    {
        var folder = Directory.CreateTempSubdirectory("eq-eqc-").FullName;
        ProcessStartInfo start;
        if (OperatingSystem.IsWindows())
        {
            var script = Path.Combine(folder, "eqc.cmd");
            File.WriteAllText(script, string.Join("\r\n",
                "@echo off", ":loop", "set \"line=\"", "set /p line=", "if not defined line exit /b 0",
                $"echo {RunningCompiler.AnswerPrefix}{answer}", "goto loop", ""));
            start = RunningCompiler.Started("cmd", folder, ["/c", script]);
        }
        else
        {
            var script = Path.Combine(folder, "eqc.sh");
            File.WriteAllText(script, $"while read line; do echo '{RunningCompiler.AnswerPrefix}{answer}'; done\n");
            start = RunningCompiler.Started("/bin/sh", folder, [script]);
        }
        start.RedirectStandardInput = true;
        return start;
    }

    /// <summary>
    /// The MSBuild asked how to start eqc cannot hold the save that asked by exiting with its output still
    /// held: a worker node or a server it left running keeps the streams open, they do not end at its
    /// exit, and the read after it had no deadline, so the save, and every save after it, waited on a
    /// stream nothing would close (#997, where the rebuild MSBuild then ran per save did the same).
    /// </summary>
    [Fact]
    public async Task AnMsBuildThatLeavesItsOutputHeld_DoesNotHoldTheSaveThatAsked()
    {
        if (OperatingSystem.IsWindows()) return;
        using var compiler = new RunningCompiler(_ => null);
        var folder = Directory.CreateTempSubdirectory("eq-held-").FullName;
        // The output is held until the test lets go of it, so an ask that answered did not wait for its end, however long
        // the machine took over it (#2692). The turns are counted, so nothing outlives a test that was stopped.
        var held = RunningCompiler.Started("/bin/sh", folder,
            ["-c", "i=0; while [ ! -e released ] && [ $i -lt 600 ]; do sleep 0.5; i=$((i+1)); done & exit 1"]);

        var ask = Task.Run(() => compiler.Asked(held, folder, TimeSpan.FromSeconds(1)));
        var first = await Task.WhenAny(ask, Task.Delay(TimeSpan.FromMinutes(2)));
        File.WriteAllText(Path.Combine(folder, "released"), "");

        first.Should().BeSameAs(ask, "what it wrote is read within what is left of its time, and the output is still held");
        (await ask).Should().BeNull();
    }

    /// <summary>What the server starts leaves no MSBuild node, MSBuild server or compiler server behind
    /// to hold its streams (#997).</summary>
    [Fact]
    public void WhatTheServerStarts_LeavesNoBuildServerBehind()
    {
        var start = RunningCompiler.Started("dotnet", Path.GetTempPath(), ["msbuild"]);

        start.Environment["MSBUILDDISABLENODEREUSE"].Should().Be("1");
        start.Environment["DOTNET_CLI_USE_MSBUILD_SERVER"].Should().Be("0");
        start.Environment["UseSharedCompilation"].Should().Be("false");
        start.Environment.ContainsKey("MSBUILDENSURESTDOUTFORTASKPROCESSES").Should().BeFalse();
    }

    /// <summary>A stand-in eqc that never answers.</summary>
    private static ProcessStartInfo Silent()
    {
        var start = OperatingSystem.IsWindows()
            ? RunningCompiler.Started("ping", Path.GetTempPath(), ["-n", "120", "127.0.0.1"])
            : RunningCompiler.Started("sleep", Path.GetTempPath(), ["120"]);
        start.RedirectStandardInput = true;
        return start;
    }

    private static bool Running(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            return !process.HasExited;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static void EndIfRunning(int? pid)
    {
        if (pid is not { } id || !Running(id)) return;
        using var process = Process.GetProcessById(id);
        process.Kill(entireProcessTree: true);
    }

    [Fact]
    public void ACompile_IsAnsweredByTheRunningEqc_AndTheNextOneGoesToTheSameProcess()
    {
        var found = 0;
        using var compiler = new RunningCompiler(_ =>
        {
            found++;
            return Answering(Compiled);
        });

        var first = compiler.Compile(TimeSpan.FromSeconds(30));
        var pid = compiler.ProcessId;
        var second = compiler.Compile(TimeSpan.FromSeconds(30));

        first.Should().Be(CompileOutcome.Done);
        second.Compiled.Should().BeTrue();
        compiler.ProcessId.Should().Be(pid, "a save goes to the eqc already running, with no process started for it");
        found.Should().Be(1, "MSBuild says how to start eqc once for a run of the server");
    }

    /// <summary>
    /// The server's start gets eqc ready while a save may already be asking for it: they meet, and one
    /// eqc is started. Two were, and the second assignment orphaned the first, which nothing stopped.
    /// </summary>
    [Fact]
    public async Task GettingReady_AndTheFirstSave_StartOneEqc()
    {
        var found = 0;
        using var compiler = new RunningCompiler(_ =>
        {
            Interlocked.Increment(ref found);
            Thread.Sleep(500);
            return Answering(Compiled);
        });

        var ready = Task.Run(compiler.Prepare);
        var save = Task.Run(() => compiler.Compile(TimeSpan.FromSeconds(30)));
        await Task.WhenAll(ready, save).WaitAsync(TimeSpan.FromSeconds(30));

        (await save).Compiled.Should().BeTrue();
        found.Should().Be(1, "the second waits for the first one's eqc instead of starting another");
    }

    [Fact]
    public void AFailedCompile_AnswersWithItsErrorLines()
    {
        using var compiler = new RunningCompiler(_ =>
            Answering("""{"compiled":false,"errors":["Screens/A.cs(3,7): error CS1002: expected"]}"""));

        var outcome = compiler.Compile(TimeSpan.FromSeconds(30));

        outcome.Compiled.Should().BeFalse();
        outcome.Errors.Should().Equal("Screens/A.cs(3,7): error CS1002: expected");
    }

    /// <summary>An eqc that died is the next save's to start again, with what MSBuild said before.</summary>
    [Fact]
    public void AnEqcThatDied_IsStartedAgainByTheNextSave()
    {
        var found = 0;
        using var compiler = new RunningCompiler(_ =>
        {
            found++;
            return Answering(Compiled);
        });
        compiler.Compile(TimeSpan.FromSeconds(30)).Compiled.Should().BeTrue();
        var first = compiler.ProcessId!.Value;
        using (var process = Process.GetProcessById(first)) process.Kill(entireProcessTree: true);
        SpinWait.SpinUntil(() => !Running(first), TimeSpan.FromSeconds(10));

        var again = compiler.Compile(TimeSpan.FromSeconds(30));

        again.Compiled.Should().BeTrue();
        compiler.ProcessId.Should().NotBe(first);
        found.Should().Be(1);
    }

    /// <summary>
    /// A save that finds eqc dead never waits on that process while it holds the compiler's gate. The
    /// process's exit event runs inside the process's own lock and reads the compile in flight through
    /// the gate, so a save that released the dead eqc under the gate, as releasing takes that same lock,
    /// waited on the event while the event waited on it, and the hot reload hung for good (#1491, a
    /// Server suite that stopped for its 15 minutes on CI). Here the test holds the process's lock, as
    /// the event does, while the next save runs, and asks for the gate as the event's handler does.
    /// It waits for the exit first, which raises the event, so it covers the RELEASE of the dead eqc and
    /// not the question whether it exited, which hung on: that is
    /// <see cref="ASaveThatIsTheFirstToSeeEqcDead_NeverHoldsTheGateWhileItAsksTheProcess"/>.
    /// </summary>
    [Fact]
    public void ASaveThatFindsEqcDead_NeverHoldsTheGateWhileItWaitsOnTheProcess()
    {
        var compiler = new RunningCompiler(_ => Answering(Compiled));
        compiler.Compile(HangLimit).Compiled.Should().BeTrue();
        var dead = compiler.Running!;
        dead.Kill(entireProcessTree: true);
        dead.WaitForExit(HangLimit).Should().BeTrue();

        OwnThread<CompileOutcome> save;
        lock (dead)
        {
            save = SaveWaitingOnTheProcess(compiler);
            GateAnswers(compiler).Should().BeTrue(
                "the save waits on the dead process without the gate, which the process's exit event needs");
        }
        save.Answer().Compiled.Should().BeTrue();
        // Only here: once the gate was found held, releasing the compiler could wait on it for good, and the
        // test would hang in place of failing.
        compiler.Dispose();
    }

    /// <summary>
    /// A save that is the FIRST to see eqc dead never asks the process while it holds the compiler's gate.
    /// Asking a process whether it exited raises its exit event when nothing has seen the exit yet, and
    /// raising it takes the process's own lock, which the exit event of the process watcher holds while it
    /// reads the compile in flight through the gate: a save that asked under the gate waited on the event
    /// while the event waited on it (#1491, which #1496 did not cure, since its test had already seen the
    /// exit before the save looked). Here eqc is killed through a handle of its own, so the compiler's
    /// process has not seen the exit, and its lock is held, as the watcher's event holds it, from before
    /// the kill until the gate has answered.
    /// </summary>
    [Fact]
    public void ASaveThatIsTheFirstToSeeEqcDead_NeverHoldsTheGateWhileItAsksTheProcess()
    {
        var compiler = new RunningCompiler(_ => Answering(Compiled));
        compiler.Compile(HangLimit).Compiled.Should().BeTrue();
        var watched = compiler.Running!;
        var pid = watched.Id;

        OwnThread<CompileOutcome> save;
        lock (watched)
        {
            using (var other = Process.GetProcessById(pid)) other.Kill(entireProcessTree: true);
            SpinWait.SpinUntil(() => !Running(pid), HangLimit).Should().BeTrue();

            save = SaveWaitingOnTheProcess(compiler);
            GateAnswers(compiler).Should().BeTrue(
                "the save asks the dead process without the gate, which the process's exit event needs");
        }
        save.Answer().Compiled.Should().BeTrue();
        // Only here, as above: a held gate is where the save and the exit event wait on each other for good.
        compiler.Dispose();
    }

    /// <summary>
    /// When a test says that something hung. It decides nothing else: a test that passes never waits it out,
    /// and however long a stalled machine takes to run a thread, the answer is what is read (#2618, where 5 s
    /// read a stalled runner as a held gate).
    /// </summary>
    private static readonly TimeSpan HangLimit = TimeSpan.FromMinutes(2);

    /// <summary>
    /// The next save, on a thread of its own and already waiting: the caller holds the dead process's lock,
    /// the only thing on a save's way there that another thread holds. The gate is worth asking for only from
    /// here on. Before it, the gate is free because no save has reached it yet, whatever a save does with it.
    /// </summary>
    private static OwnThread<CompileOutcome> SaveWaitingOnTheProcess(RunningCompiler compiler)
    {
        var save = new OwnThread<CompileOutcome>(() => compiler.Compile(HangLimit));
        SpinWait.SpinUntil(() => save.Waits, HangLimit).Should().BeTrue("the save reaches the dead process, whose lock is held");
        return save;
    }

    /// <summary>Whether the compiler's gate is given to a thread that asks for it, as the exit event's handler
    /// does. A gate that is held stays held for as long as the caller holds the process's lock.</summary>
    private static bool GateAnswers(RunningCompiler compiler) => new OwnThread<int?>(() => compiler.ProcessId).Ends();

    /// <summary>Work on a thread of its own, which starts whatever the thread pool is busy with, and what it
    /// answered or threw.</summary>
    private sealed class OwnThread<T>
    {
        private readonly TaskCompletionSource<T> _answer = new();
        private readonly Thread _thread;

        public OwnThread(Func<T> work)
        {
            _thread = new Thread(() =>
            {
                try
                {
                    _answer.SetResult(work());
                }
                catch (Exception thrown)
                {
                    _answer.SetException(thrown);
                }
            }) { IsBackground = true };
            _thread.Start();
        }

        /// <summary>Whether it is blocked, on a lock another thread holds or on anything else it waits for.</summary>
        public bool Waits => _thread.ThreadState.HasFlag(System.Threading.ThreadState.WaitSleepJoin);

        /// <summary>Whether it ends, which it is given until <see cref="HangLimit"/> to do.</summary>
        public bool Ends() => _thread.Join(HangLimit);

        /// <summary>What the work answered, once it has ended; what it threw is thrown here.</summary>
        public T Answer()
        {
            Ends().Should().BeTrue("the work ends once nothing holds it");
            return _answer.Task.GetAwaiter().GetResult();
        }
    }

    /// <summary>
    /// eqc killed, and the save after it, round after round, each under a deadline: every killed eqc's exit
    /// event races the save that finds it dead, as when eqc dies under a server. A round that hangs fails
    /// naming itself, and the compiler is then left as it is, since releasing it would wait on the gate the
    /// hung save holds (#1491); any other outcome releases it.
    /// </summary>
    [Fact]
    public async Task AnEqcKilledRoundAfterRound_IsStartedAgainByEverySave()
    {
        var compiler = new RunningCompiler(_ => Answering(Compiled));
        var hung = false;
        try
        {
            for (var round = 1; round <= 60; round++)
            {
                var save = Task.Run(() => compiler.Compile(TimeSpan.FromSeconds(30)));
                if (await Task.WhenAny(save, Task.Delay(TimeSpan.FromSeconds(45))) != save)
                {
                    hung = true;
                    throw new TimeoutException($"round {round}: the save after eqc was killed never answered");
                }
                (await save).Compiled.Should().BeTrue($"round {round} compiles on an eqc started again");

                var pid = compiler.ProcessId!.Value;
                using (var other = Process.GetProcessById(pid)) other.Kill(entireProcessTree: true);
                SpinWait.SpinUntil(() => !Running(pid), TimeSpan.FromSeconds(10));
            }
        }
        finally
        {
            if (!hung) compiler.Dispose();
        }
    }

    /// <summary>A compile past its limit stops eqc rather than leaving it to write beside the next one.</summary>
    [Fact]
    public void ACompilePastItsLimit_StopsEqc_NotAbandoned()
    {
        using var compiler = new RunningCompiler(_ => Silent());
        try
        {
            var outcome = compiler.Compile(TimeSpan.FromSeconds(1));

            outcome.Compiled.Should().BeFalse();
            SpinWait.SpinUntil(() => !Running(compiler.ProcessId!.Value), TimeSpan.FromSeconds(10));
            Running(compiler.ProcessId!.Value).Should().BeFalse("a compile past its limit is stopped, never abandoned");
        }
        finally
        {
            EndIfRunning(compiler.ProcessId);
        }
    }

    /// <summary>Stopping the app stops eqc, and the compile in flight answers at once.</summary>
    [Fact]
    public async Task Disposing_StopsACompileInFlight()
    {
        var compiler = new RunningCompiler(_ => Silent());
        int? pid = null;
        try
        {
            var compile = Task.Run(() => compiler.Compile(TimeSpan.FromMinutes(2)));
            SpinWait.SpinUntil(() => compiler.ProcessId is not null, TimeSpan.FromSeconds(30));
            pid = compiler.ProcessId;

            compiler.Dispose();
            var outcome = await compile.WaitAsync(TimeSpan.FromSeconds(30));

            outcome.Compiled.Should().BeFalse();
            Running(pid!.Value).Should().BeFalse("eqc belongs to the app, and stops with it");
        }
        finally
        {
            EndIfRunning(pid);
        }
    }

    /// <summary>
    /// A shutdown while MSBuild is still saying how to start eqc starts no eqc after it: the process
    /// started late was nobody's to stop (Copilot's second review of #666, for the rebuild before).
    /// </summary>
    [Fact]
    public async Task Disposing_WhileEqcIsBeingFound_StartsNoProcess()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var compiler = new RunningCompiler(_ =>
        {
            entered.Set();
            release.Wait(TimeSpan.FromSeconds(30));
            return Answering(Compiled);
        });

        var compile = Task.Run(() => compiler.Compile(TimeSpan.FromSeconds(30)));
        entered.Wait(TimeSpan.FromSeconds(30)).Should().BeTrue();
        compiler.Dispose();
        release.Set();
        var outcome = await compile.WaitAsync(TimeSpan.FromSeconds(30));

        outcome.Compiled.Should().BeFalse();
        compiler.ProcessId.Should().BeNull("nothing starts once the app has stopped");
    }

    /// <summary>
    /// A shutdown while MSBuild is still being asked stops it and throws nothing, however the asking's own
    /// release of it falls against the wait. Disposing read the MSBuild under the gate and stopped it
    /// outside, so the asking, woken by the kill, released it between the look and the wait, and Windows
    /// refused the wait with an invalid handle, which the host's disposal threw (#1375, measured on CI's
    /// Windows leg). Repeated, because the release races the wait.
    /// </summary>
    [Fact]
    public async Task Disposing_WhileMsBuildIsAsked_StopsIt_AndThrowsNothing()
    {
        for (var round = 0; round < 25; round++)
        {
            var compiler = new RunningCompiler(c => c.Asked(Silent(), Path.GetTempPath(), TimeSpan.FromMinutes(2)));
            var asking = Task.Run(compiler.Prepare);
            SpinWait.SpinUntil(() => compiler.AskingId is not null, TimeSpan.FromSeconds(30)).Should().BeTrue();
            var pid = compiler.AskingId!.Value;
            try
            {
                compiler.Invoking(c => c.Dispose()).Should().NotThrow($"round {round}");
                await asking.WaitAsync(TimeSpan.FromSeconds(30));
                Running(pid).Should().BeFalse("the MSBuild being asked belongs to the app, and stops with it");
            }
            finally
            {
                EndIfRunning(pid);
            }
        }
    }

    /// <summary>
    /// eqc is started without the variables dotnet watch gives the app it runs: with them, eqc loaded
    /// dotnet watch's agent and reached for the app's own channel to it.
    /// </summary>
    [Fact]
    public void Eqc_StartsWithoutDotnetWatchsVariables()
    {
        // The one of them no other test's process reads, set as dotnet watch sets it on the app.
        const string channel = "DOTNET_WATCH_HOTRELOAD_NAMEDPIPE_NAME";
        var before = Environment.GetEnvironmentVariable(channel);
        Environment.SetEnvironmentVariable(channel, "app-channel");
        try
        {
            var started = RunningCompiler.Started("dotnet", Path.GetTempPath(), ["eqc.dll"]);

            started.Environment.ContainsKey(channel).Should().BeFalse();
            started.Environment.Keys.Should().NotContain(["DOTNET_STARTUP_HOOKS", "DOTNET_MODIFIABLE_ASSEMBLIES",
                "ASPNETCORE_HOSTINGSTARTUPASSEMBLIES"]);
        }
        finally
        {
            Environment.SetEnvironmentVariable(channel, before);
        }
    }
}
