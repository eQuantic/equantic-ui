using System.Text.Json;
using eQuantic.UI.Sdk.Tasks;
using FluentAssertions;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The task the two SDKs start every program with (#841), against a real program: this assembly,
/// started as <see cref="ArgumentEcho"/>, writes back what it received. MSBuild's <c>Exec</c> handed its
/// command to <c>/bin/sh</c> or <c>cmd.exe</c>, which read each <c>$</c>, backtick and <c>%</c> in it
/// first, and a value that ended with a backslash closed its own quotes.
/// </summary>
public class RunProgramTests
{
    /// <summary>Every character a shell reads, and the ones the command line's own convention does: a
    /// quote, a backslash before one or at the end, an empty value, a space alone.</summary>
    private static readonly string[] Odd =
    [
        "a $b", "`c`", "|d; 'e' \"f\"", "%g%", "%PATH%", "%41%3B", "*h?", "@i", "&& j", "^k", "!l",
        "\\m\\", "n\\", "\\\"o", "p\"", "", " ", "two words", "tab\there", "line\nbreak", "ção ☃",
        "--looks-like-an-option",
    ];

    private static string Echo => typeof(ArgumentEcho).Assembly.Location;

    /// <summary>An argument as a project hands it: its text in the item's metadata, as written.</summary>
    private static ITaskItem Argument(string value, string? option = null)
    {
        var item = new TaskItem("argument");
        ((ITaskItem2)item).SetMetadataValueLiteral("Value", value);
        if (option is not null) ((ITaskItem2)item).SetMetadataValueLiteral("Option", option);
        return item;
    }

    /// <summary>The echo started with <paramref name="arguments"/> after its own path.</summary>
    private static (RunProgram Task, RecordingBuildEngine Engine) Echoing(params ITaskItem[] arguments)
    {
        var engine = new RecordingBuildEngine();
        var task = new RunProgram
        {
            BuildEngine = engine,
            Program = "dotnet",
            Arguments = [Argument(Echo), .. arguments],
            ConsoleToMSBuild = true,
        };
        return (task, engine);
    }

    /// <summary>What the echo received, read back from the lines it wrote.</summary>
    private static List<string> Received(RunProgram task) =>
        task.ConsoleOutput.Select(line => JsonSerializer.Deserialize<string>(line.ItemSpec)!).ToList();

    [Fact]
    public void EveryCharacterAShellReads_ReachesTheProgramAsOneArgument()
    {
        var (task, engine) = Echoing([.. Odd.Select(value => Argument(value))]);

        task.Execute().Should().BeTrue(string.Join("\n", engine.Errors));

        Received(task).Should().Equal(Odd, "each value is one argument, as it was written");
    }

    [Fact]
    public void AnOptionIsTwoArguments_AndAValueIsPassedEvenWhenEmpty()
    {
        var (task, engine) = Echoing(
            Argument("--force"),
            Argument("Developer ID Application: A $b (T)", option: "--sign"),
            Argument("", option: "--hardened"));

        task.Execute().Should().BeTrue(string.Join("\n", engine.Errors));

        Received(task).Should().Equal(["--force", "--sign", "Developer ID Application: A $b (T)", "--hardened", ""],
            "an empty value is an argument, as a quoted \"$(X)\" was");
    }

    [Fact]
    public void ABlankLineAProgramWrites_IsNoLineOfItsOutput()
    {
        // An item has a name, and a blank line is none: MSBuild refused the whole output over one
        // (MSB4028). Exec trimmed each line and kept the ones with text.
        var (task, engine) = Echoing(Argument("after the blank line"));
        task.EnvironmentVariables = ["EQ_ECHO_BLANK=1"];

        task.Execute().Should().BeTrue(string.Join("\n", engine.Errors));

        Received(task).Should().Equal("after the blank line");
    }

    [Fact]
    public void AProgramThatFailsInSilence_IsEQ4004_WithTheCommandItWasStartedWith()
    {
        var (task, engine) = Echoing(Argument("a $b"));
        task.ConsoleToMSBuild = false;
        task.EnvironmentVariables = ["EQ_ECHO_EXIT=2"];

        task.Execute().Should().BeFalse("a program that fails fails the build");

        engine.Errors.Should().ContainSingle().Which.Should().Match<(string? Code, string Message)>(error =>
            error.Code == "EQ4004" && error.Message.StartsWith("dotnet ") && error.Message.Contains(Echo)
            && error.Message.Contains("\"a $b\"") && error.Message.EndsWith("ended with exit code 2."));
    }

    [UnixFact]
    public void AProgramUnderAFolderWithASpace_IsOneWordOfTheEchoAndOfEQ4004()
    {
        // bun lives in the package folder, and a folder's name may hold a space: written as it is
        // before the arguments, the program's path ran into them, and the command EQ4004 names
        // could not be run again (found in review of #855).
        var folder = Directory.CreateTempSubdirectory("eq run program ").FullName;
        try
        {
            var program = Path.Combine(folder, "fails");
            File.WriteAllText(program, "#!/bin/sh\nexit 3\n");
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(program, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            var engine = new RecordingBuildEngine();
            var task = new RunProgram { BuildEngine = engine, Program = program, Arguments = [Argument("one"), Argument("two words")] };

            task.Execute().Should().BeFalse();

            var command = $"\"{program}\" one \"two words\"";
            engine.Messages.Should().Contain(command, "the echoed line is the command, the program one word of it");
            engine.Errors.Should().ContainSingle().Which.Should().Be(("EQ4004", $"{command} ended with exit code 3."));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>
    /// A program the build has just written, held open for writing as a process forked at that moment holds it until it
    /// execs, starts once it is let go of: Linux refused the start with "Text file busy", and the step failed with
    /// MSB6003. The file is held here, so the refusal comes on every run and not on the race.
    /// </summary>
    [LinuxFact]
    [System.Runtime.Versioning.SupportedOSPlatform("linux")]
    public void AProgramHeldOpenForWriting_StartsOnceItIsLetGo()
    {
        var folder = Directory.CreateTempSubdirectory("eq-run-busy-").FullName;
        try
        {
            var program = Path.Combine(folder, "says");
            File.WriteAllText(program, "#!/bin/sh\necho started\n");
            File.SetUnixFileMode(program, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            var held = new FileStream(program, FileMode.Open, FileAccess.Write, FileShare.ReadWrite);
            var letGo = System.Threading.Tasks.Task.Delay(TimeSpan.FromMilliseconds(300)).ContinueWith(_ => held.Dispose());
            var engine = new RecordingBuildEngine();

            var ran = new RunProgram { BuildEngine = engine, Program = program }.Execute();

            letGo.Wait(TimeSpan.FromSeconds(10));
            engine.Errors.Should().BeEmpty();
            ran.Should().BeTrue();
            engine.Messages.Should().Contain("started", "the program ran once nothing held it open for writing");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void EchoOff_KeepsTheArgumentsOutOfTheLog_EvenWhenTheProgramFails()
    {
        // The notary's password is an argument of notarytool's: ToolTask logs a command line whatever
        // EchoOff says, and EQ4004 would name the arguments of a call that failed.
        var (task, engine) = Echoing(Argument("pa$$ \"word\"", option: "--password"));
        task.ConsoleToMSBuild = false;
        task.EchoOff = true;
        task.EnvironmentVariables = ["EQ_ECHO_EXIT=2"];

        task.Execute().Should().BeFalse();

        engine.Messages.Concat(engine.Errors.Select(error => error.Message))
            .Where(line => !line.StartsWith('"'))
            .Should().NotContain(line => line.Contains("pa$$"), "only the program's own output may carry it");
        engine.Errors.Should().ContainSingle().Which.Message.Should().Be("dotnet ended with exit code 2.");
    }

    [Fact]
    public void IgnoreExitCode_ToleratesAFailure_AndAProgramThatIsNotOnThisMachine()
    {
        var (failing, engine) = Echoing();
        failing.IgnoreExitCode = true;
        failing.EnvironmentVariables = ["EQ_ECHO_EXIT=3"];
        failing.Execute().Should().BeTrue("the exit code is ignored, as Exec ignored it");

        var missing = new RunProgram
        {
            BuildEngine = engine,
            Program = "eq-no-such-program-on-any-path",
            IgnoreExitCode = true,
        };
        missing.Execute().Should().BeTrue("a shell answered 127 for a program it could not find, and that was ignored too");

        engine.Errors.Should().BeEmpty();
        engine.Warnings.Should().BeEmpty();
    }

    [Fact]
    public void AProgramThatIsNotOnThisMachine_FailsTheStep()
    {
        var engine = new RecordingBuildEngine();
        var task = new RunProgram { BuildEngine = engine, Program = "eq-no-such-program-on-any-path" };

        task.Execute().Should().BeFalse();

        engine.Errors.Should().NotBeEmpty("a program that cannot start is MSBuild's own error");
    }
}
