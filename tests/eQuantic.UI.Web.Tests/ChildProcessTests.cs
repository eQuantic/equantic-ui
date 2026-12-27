using FluentAssertions;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// How a test starts a program, held to the hang it exists for (#971), and the guard that keeps every
/// process a test starts on it. A stream ends when the last process holding its write end closes
/// it, not when the program exits, so a program that leaves a child running with its output is a
/// program whose output does not end.
/// </summary>
public class ChildProcessTests
{
    private const string Owner = "tests/Shared/ChildProcess.cs";

    /// <summary>
    /// The Web suite's hang, made deterministic: the shell exits at once, and the sleep it leaves
    /// running holds its stdout for thirty seconds. The run answers within its two-second deadline,
    /// as a <see cref="TimeoutException"/> naming the command, instead of waiting out the child. The
    /// case gives it twenty seconds, so a run still waiting by then is waiting for the sleep.
    /// </summary>
    [UnixFact]
    public void AProgramThatLeavesAChildHoldingItsOutput_FailsWithinItsDeadline_InsteadOfWaitingForTheChild()
    {
        var run = Task.Run(() => ChildProcess.Run("/bin/sh", ["-c", "sleep 30 & echo done"], TimeSpan.FromSeconds(2)));

        Task.WaitAny([run], TimeSpan.FromSeconds(20)).Should().Be(0,
            "the run's deadline is two seconds, and a run still waiting after twenty is waiting for the "
            + "thirty-second sleep the shell left holding its stdout");
        (run.Exception?.InnerException).Should().BeOfType<TimeoutException>()
            .Which.Message.Should().Contain("/bin/sh -c sleep 30 & echo done", "the failure names the command");
    }

    /// <summary>A program that ends before it reads its input is reported by its own exit code and words, and not by the
    /// write that found nobody reading.</summary>
    [UnixFact]
    public void AProgramThatEndsWithoutReadingItsInput_IsReportedByWhatItSaid()
    {
        var (exitCode, _, error) = ChildProcess.Run("/bin/sh", ["-c", "echo broken >&2; exit 3"], TimeSpan.FromMinutes(1),
            input: new string('x', 1 << 20));

        exitCode.Should().Be(3);
        error.Trim().Should().Be("broken");
    }

    /// <summary>A program that never reads its input is stopped at its deadline: a pipe holds less than the input, so a
    /// write the run waited for would last as long as the program.</summary>
    [UnixFact]
    public void AProgramThatNeverReadsItsInput_IsStoppedAtItsDeadline()
    {
        var run = Task.Run(() => ChildProcess.Run("/bin/sh", ["-c", "sleep 30"], TimeSpan.FromSeconds(2),
            input: new string('x', 1 << 20)));

        Task.WaitAny([run], TimeSpan.FromSeconds(20)).Should().Be(0, "the deadline is two seconds, and the program sleeps for thirty");
        (run.Exception?.InnerException).Should().BeOfType<TimeoutException>();
    }

    /// <summary>
    /// A deadline on WORK (#1850): a program that waits three seconds doing nothing, as one waiting for a
    /// processor on a loaded machine does, finishes under a work budget of one second, which a deadline on
    /// the clock of one second would have killed. A conformance case at a load of 160 over 14 cores did
    /// exactly that, and failed with nothing wrong with it.
    /// </summary>
    [UnixFact]
    public void AProgramThatWaitsWithoutWorking_IsNotHeldToItsWork()
    {
        var (exitCode, output, _) = ChildProcess.Run("/bin/sh", ["-c", "sleep 3; echo done"], TimeSpan.FromMinutes(1),
            work: TimeSpan.FromSeconds(1));

        exitCode.Should().Be(0);
        output.Trim().Should().Be("done", "three seconds of waiting spend none of the second of work it was given");
    }

    /// <summary>
    /// A processor time that cannot be read leaves the wait to the clock, and never fails the run. On Linux a
    /// process that exits between the check for its exit and the read takes its <c>/proc</c> entry with it,
    /// and the read answers a <see cref="System.ComponentModel.Win32Exception"/>: a conformance case on CI
    /// answered with that exception's message (#1850). The read here fails that way on every slice, for a
    /// program that exits after half a second: the wait answers that it exited.
    /// </summary>
    [UnixFact]
    public void AProcessorTimeThatCannotBeRead_LeavesTheWaitToTheClock()
    {
        using var process = ChildProcess.Started("/bin/sh", ["-c", "sleep 0.5"]);
        var late = ChildProcess.WaitForExit(process, System.Diagnostics.Stopwatch.GetTimestamp(), TimeSpan.FromMinutes(1),
            TimeSpan.FromMilliseconds(100),
            _ => throw new System.ComponentModel.Win32Exception(
                "Unable to retrieve the specified information about the process or thread. It may have exited or may be privileged."));

        late.Should().BeNull("the program exited, and a time that could not be read is no reason to fail its run");
        process.HasExited.Should().BeTrue();
    }

    /// <summary>A program that never stops working is killed once it has used its work, long before its clock
    /// deadline: the loop a bad translation writes still fails, on a loaded machine as on an idle one.</summary>
    [UnixFact]
    public void AProgramThatNeverStopsWorking_IsKilledAtItsWork()
    {
        var run = Task.Run(() => ChildProcess.Run("/bin/sh", ["-c", "while :; do :; done"], TimeSpan.FromMinutes(10),
            work: TimeSpan.FromSeconds(1)));

        Task.WaitAny([run], TimeSpan.FromMinutes(2)).Should().Be(0,
            "a second of a processor's time passes within two minutes on any machine this runs on, and the clock "
            + "deadline is ten");
        (run.Exception?.InnerException).Should().BeOfType<TimeoutException>()
            .Which.Message.Should().Contain("of its own processor time", "the failure says what ran out");
    }

    /// <summary>A program that waits without working is still killed at its clock deadline: the work budget
    /// never runs out for it, and the clock is what holds it.</summary>
    [UnixFact]
    public void AProgramThatWaitsPastItsClock_IsKilledAtTheClock()
    {
        var run = Task.Run(() => ChildProcess.Run("/bin/sh", ["-c", "sleep 30"], TimeSpan.FromSeconds(2),
            work: TimeSpan.FromSeconds(1)));

        Task.WaitAny([run], TimeSpan.FromSeconds(20)).Should().Be(0,
            "the clock deadline is two seconds, and a run still waiting after twenty is waiting for the sleep");
        (run.Exception?.InnerException).Should().BeOfType<TimeoutException>()
            .Which.Message.Should().Contain("00:00:02", "the clock ran out, not the work");
    }

    /// <summary>A program killed at its deadline is reported with what it wrote before it, the line that says how far
    /// it got: the Mac's real-window test timed out on a runner with nothing to read (#2234).</summary>
    [UnixFact]
    public void AProgramKilledAtItsDeadline_IsReportedWithWhatItWroteBefore()
    {
        // Written by printf from parts, so the message's own quote of the command cannot hold the words looked for.
        var run = Task.Run(() => ChildProcess.Run("/bin/sh",
            ["-c", "printf 'step: %s\\n' minia''turize; printf '%s\\n' to''ld >&2; sleep 30"], TimeSpan.FromSeconds(2)));

        Task.WaitAny([run], TimeSpan.FromSeconds(20)).Should().Be(0, "the deadline is two seconds");
        var message = (run.Exception?.InnerException).Should().BeOfType<TimeoutException>().Which.Message;
        message.Should().Contain("step: miniaturize", "its stdout says how far it got");
        message.Should().Contain("told", "and its stderr is read too");
    }

    /// <summary>
    /// The build the suite hung in, under the conditions that made it hang, on every run rather than on
    /// about every other one. <c>dotnet test</c> hands the test host
    /// <c>MSBUILDENSURESTDOUTFORTASKPROCESSES</c>, given here as well so the case does not depend on
    /// what started this host, and with it MSBuild starts each worker node on the probe's own stdout and
    /// stderr. Every project builds out of process, so the build starts a node, and under a handshake
    /// salt no other build's node carries, so the node is its own rather than an idle one an earlier
    /// build left. That node outlived the build, reusable, and the probe's read waited for it. Under the
    /// probe's environment it ends with the build, and the probe returns: were anything still holding
    /// the pipes, the probe would fail at its deadline instead, saying so.
    /// </summary>
    [Fact]
    public void AProbeBuild_LeavesNoWorkerNodeHoldingItsOutput_EvenOneStartedOnIt()
    {
        var scratch = Directory.CreateTempSubdirectory("eq-probe-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(scratch, "Probe.csproj"), """
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <TargetFramework>net10.0</TargetFramework>
                  </PropertyGroup>
                </Project>
                """);
            File.WriteAllText(Path.Combine(scratch, "Probe.cs"), "public static class Probe { public static int One() => 1; }\n");

            var (exitCode, output, error) = SdkProbe.Run(scratch, new Dictionary<string, string>
            {
                ["MSBUILDENSURESTDOUTFORTASKPROCESSES"] = "1",
                ["MSBUILDNOINPROCNODE"] = "1",
                ["MSBUILDNODEHANDSHAKESALT"] = Path.GetFileName(scratch),
            }, "build", "-nologo", "-v:m");

            exitCode.Should().Be(0, output + error);
        }
        finally
        {
            Directory.Delete(scratch, recursive: true);
        }
    }

    /// <summary>
    /// The guard of #2011, on a target that writes nothing: MSBuild runs <c>GetTargetPath</c> on the
    /// checkout's own <c>eQuantic.UI.Primitives</c>, whose outputs are the checkout's, and the run fails
    /// naming the project and its <c>obj</c>, so a build that would have compiled it there is stopped by
    /// the same record. Handed a folder of the test's own with <c>-p:ArtifactsPath=</c>, the same run
    /// passes, and the project's output is in that folder.
    /// </summary>
    [Fact]
    public void ARunOnAProjectThatKeepsItsOutputsInTheCheckout_FailsNamingThem_UntilItHandsAFolderOfItsOwn()
    {
        var root = SdkProbe.RepoRoot();
        var primitives = Path.Combine(root, "src", "eQuantic.UI.Primitives", "eQuantic.UI.Primitives.csproj");
        string[] run = ["msbuild", primitives, "-nologo", "-v:q", "-getTargetResult:GetTargetPath"];

        var shared = () => ChildProcess.Dotnet(run, TimeSpan.FromMinutes(3), root);
        shared.Should().Throw<InvalidOperationException>()
            .WithMessage($"*{primitives}: BaseIntermediateOutputPath = {Path.Combine(root, "src", "eQuantic.UI.Primitives", "obj")}*")
            .WithMessage("*-p:ArtifactsPath=*", "the failure says what to hand the build instead");

        var own = Directory.CreateTempSubdirectory("eq-own-outputs-").FullName;
        try
        {
            var (exitCode, output, error) = ChildProcess.Dotnet([.. run, $"-p:ArtifactsPath={own}"], TimeSpan.FromMinutes(3), root);
            exitCode.Should().Be(0, output + error);
            using var result = System.Text.Json.JsonDocument.Parse(output);
            result.RootElement.GetProperty("TargetResults").GetProperty("GetTargetPath").GetProperty("Items")[0]
                .GetProperty("Identity").GetString().Should().StartWith(Path.Combine(own, "bin", "eQuantic.UI.Primitives"),
                    "every output of the project goes to the test's own folder");
        }
        finally
        {
            Directory.Delete(own, recursive: true);
        }
    }

    /// <summary>
    /// The places <paramref name="source"/> starts a process, by the syntax tree: a
    /// <c>Process.Start</c>, a <c>Process</c> or a <c>ProcessStartInfo</c> created, by its type's name
    /// or, for a target-typed <c>new</c>, by the type of the variable it is written into. A mention in a
    /// comment or a string starts nothing, and neither does reading a process another start made
    /// (<c>Process.GetProcessById</c>).
    /// </summary>
    internal static int ProcessStarts(string source) =>
        CSharpSyntaxTree.ParseText(source).GetRoot().DescendantNodes().Count(node => node switch
        {
            ObjectCreationExpressionSyntax creation => NamesAProcess(creation.Type),
            ImplicitObjectCreationExpressionSyntax creation =>
                creation.FirstAncestorOrSelf<VariableDeclarationSyntax>() is { } declaration && NamesAProcess(declaration.Type),
            InvocationExpressionSyntax invocation =>
                invocation.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Start" } start
                && start.Expression.ToString() is "Process" or "System.Diagnostics.Process",
            _ => false,
        });

    private static bool NamesAProcess(TypeSyntax type) => type switch
    {
        IdentifierNameSyntax name => name.Identifier.ValueText is "Process" or "ProcessStartInfo",
        QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText is "Process" or "ProcessStartInfo",
        _ => false,
    };

    /// <summary>
    /// A test starts a process through <see cref="ChildProcess"/> alone. Five copies of the same few
    /// lines started <c>dotnet</c> before #971, none of them held the end of the child's streams to a
    /// deadline, and the one SdkProbe carried hung the suite; eight more started git, Bun and Node the
    /// same way. A new one fails here, and the failure names every copy.
    /// </summary>
    [Fact]
    public void NoTestStartsAProcessButThroughTheOwner()
    {
        var root = SdkProbe.RepoRoot();

        var copies = TestSources(root).Where(file => ProcessStarts(File.ReadAllText(Path.Combine(root, file))) > 0).ToList();

        // Joined, so the failure names every copy: a collection's BeEmpty names only the first.
        string.Join(Environment.NewLine, copies).Should().BeEmpty(
            $"a test starts a process through {Owner}: ChildProcess.Run, which holds the exit and the end of "
            + "both streams to one deadline, ChildProcess.Dotnet, which also starts a build that leaves nothing "
            + "holding its output, or ChildProcess.Started, for code under test that owns the run (#971)");
        File.Exists(Path.Combine(root, Owner)).Should().BeTrue("the guard names the owner it protects");
    }

    /// <summary>
    /// A test runs git through <c>ChildProcess.Git</c>, which reads what git writes as UTF-8 (#2172).
    /// Fourteen calls in twelve files ran it through <c>ChildProcess.Run</c>, which on Windows read it in the console's
    /// code page, and five of them failed on a Windows host over an em dash in a file they diffed. A new
    /// one fails here, and the failure names every file that has one.
    /// </summary>
    [Fact]
    public void NoTestRunsGitButAsGitWritesIt()
    {
        var root = SdkProbe.RepoRoot();

        var runs = TestSources(root).Where(file => GitRuns(File.ReadAllText(Path.Combine(root, file))) > 0).ToList();

        string.Join(Environment.NewLine, runs).Should().BeEmpty(
            "a test runs git through ChildProcess.Git, which reads its output as the UTF-8 git writes; "
            + "ChildProcess.Run reads it on Windows in the console's code page (#2172)");
    }

    /// <summary>
    /// The places <paramref name="source"/> runs git around <c>ChildProcess.Git</c>, by the syntax tree:
    /// a <c>ChildProcess.Run</c> or <c>ChildProcess.Started</c> whose program is <c>"git"</c> or
    /// <c>"git.exe"</c>, written as the literal or as a name the same file declares with it. A mention in
    /// a comment or a string runs nothing.
    /// </summary>
    internal static int GitRuns(string source)
    {
        var root = CSharpSyntaxTree.ParseText(source).GetRoot();
        var names = root.DescendantNodes().OfType<VariableDeclaratorSyntax>()
            .Where(declared => declared.Initializer?.Value is LiteralExpressionSyntax value && IsGit(value.Token.ValueText))
            .Select(declared => declared.Identifier.ValueText)
            .ToHashSet();
        return root.DescendantNodes().OfType<InvocationExpressionSyntax>().Count(invocation =>
            invocation.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Run" or "Started" } call
            && call.Expression.ToString() is "ChildProcess" or "eQuantic.UI.Tests.ChildProcess"
            && invocation.ArgumentList.Arguments is [{ Expression: var program }, ..]
            && program switch
            {
                LiteralExpressionSyntax literal => IsGit(literal.Token.ValueText),
                IdentifierNameSyntax name => names.Contains(name.Identifier.ValueText),
                _ => false,
            });

        static bool IsGit(string program) => program.Equals("git", StringComparison.OrdinalIgnoreCase)
            || program.Equals("git.exe", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The git guard's own reading, both ways.</summary>
    [Theory]
    [InlineData("var r = ChildProcess.Run(\"git\", [\"status\"], TimeSpan.FromMinutes(1));", 1)]
    [InlineData("var r = eQuantic.UI.Tests.ChildProcess.Run(\"git\", a, d, root);", 1)]
    [InlineData("using var p = ChildProcess.Started(\"git\", [\"status\"]);", 1)]
    [InlineData("var r = ChildProcess.Run(\"git.exe\", [\"status\"], d);", 1)]
    [InlineData("const string Program = \"git\"; var r = ChildProcess.Run(Program, a, d);", 1)]
    [InlineData("const string Program = \"bun\"; var r = ChildProcess.Run(Program, a, d);", 0)]
    [InlineData("var r = ChildProcess.Git([\"status\"], TimeSpan.FromMinutes(1));", 0)]
    [InlineData("var r = ChildProcess.Run(\"bun\", [\"x\"], TimeSpan.FromMinutes(1));", 0)]
    [InlineData("// ChildProcess.Run(\"git\", a, d) read it in the code page", 0)]
    [InlineData("var text = \"ChildProcess.Run(\\\"git\\\", a, d)\";", 0)]
    public void TheGitGuard_FindsARunOfGitAndNothingElse(string statement, int runs)
    {
        GitRuns($"class C {{ void M() {{ {statement} }} }}").Should().Be(runs);
    }

    /// <summary>Every C# file of the suites, relative to <paramref name="root"/> with forward slashes,
    /// but what a build writes and <see cref="Owner"/>, which is where a program is started.</summary>
    private static IEnumerable<string> TestSources(string root)
    {
        var separator = Path.DirectorySeparatorChar;
        return Directory.EnumerateFiles(Path.Combine(root, "tests"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{separator}bin{separator}") && !file.Contains($"{separator}obj{separator}"))
            .Select(file => Path.GetRelativePath(root, file).Replace(separator, '/'))
            .Where(file => file != Owner);
    }

    /// <summary>The guard's own reading, both ways: every shape a start was written in is found, and
    /// a mention that starts nothing is not.</summary>
    [Theory]
    [InlineData("var s = new ProcessStartInfo(\"dotnet\") { RedirectStandardOutput = true };", 1)]
    [InlineData("var s = new System.Diagnostics.ProcessStartInfo(\"git\", [\"status\"]);", 1)]
    [InlineData("ProcessStartInfo s = new(\"bun\");", 1)]
    [InlineData("using var p = Process.Start(\"git\", \"status\");", 1)]
    [InlineData("using var p = System.Diagnostics.Process.Start(s);", 1)]
    [InlineData("using var p = new Process { StartInfo = s };", 1)]
    [InlineData("Process p = new();", 1)]
    [InlineData("using var p = Process.GetProcessById(1);", 0)]
    [InlineData("var r = ChildProcess.Run(\"bun\", [\"x\"], TimeSpan.FromMinutes(1));", 0)]
    [InlineData("var task = new RunProgram { Program = \"dotnet\" };", 0)]
    [InlineData("var thread = new Thread(() => { }); thread.Start();", 0)]
    [InlineData("// Process.Start(\"dotnet\") started the SDK", 0)]
    [InlineData("var text = \"new ProcessStartInfo(\\\"dotnet\\\")\";", 0)]
    public void TheGuard_FindsAStartAndNothingElse(string statement, int starts)
    {
        ProcessStarts($"class C {{ void M(ProcessStartInfo s) {{ {statement} }} }}").Should().Be(starts);
    }

    /// <summary>
    /// A program this suite has just written, held open for writing as a process another test forked in
    /// that moment holds it until it execs, starts once it is let go of (#1206): Linux refused the start
    /// with "Text file busy", and a test that writes a program and runs it failed on a race it does not
    /// own (<c>ProgramArchiveTests</c> on PR #1194's CI). The descriptor is held here, so the refusal comes
    /// on every run rather than on the race.
    /// </summary>
    [LinuxFact]
    [System.Runtime.Versioning.SupportedOSPlatform("linux")]
    public void AProgramHeldOpenForWriting_StartsOnceItIsLetGo()
    {
        var folder = Directory.CreateTempSubdirectory("eq-busy-").FullName;
        try
        {
            var program = Path.Combine(folder, "says");
            File.WriteAllText(program, "#!/bin/sh\necho started\n");
            File.SetUnixFileMode(program, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            var held = new FileStream(program, FileMode.Open, FileAccess.Write, FileShare.ReadWrite);
            var letGo = Task.Delay(TimeSpan.FromMilliseconds(300)).ContinueWith(_ => held.Dispose());

            var (exitCode, output, _) = ChildProcess.Run(program, [], TimeSpan.FromMinutes(1));

            letGo.Wait(TimeSpan.FromSeconds(10));
            exitCode.Should().Be(0);
            output.Trim().Should().Be("started", "the program ran once nothing held it open for writing");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
