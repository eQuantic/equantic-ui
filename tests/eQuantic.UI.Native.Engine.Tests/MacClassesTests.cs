using System.Runtime.Versioning;
using eQuantic.UI.Native.Shell.MacOS;
using eQuantic.UI.Tests;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The Objective-C classes the Mac's shell makes stand under AppKit's, whoever asks first and whatever is loaded by then
/// (#2843). The view's took its parent from the runtime without loading AppKit: with nothing loaded the parent was nil, the
/// class was a root one that answers no message, and the first message sent to it spun the process for good. A test that
/// asked for the view alone held a run for hours, and the build lock of every session with it.
/// </summary>
[SupportedOSPlatform("macos")]
public class MacClassesTests
{
    [MacFact]
    public void AClassOfTheShell_IsWholeForWhoeverAsksFirst()
    {
        var (exitCode, output, error) = ChildProcess.Run("dotnet", [typeof(MacClassesHost).Assembly.Location, MacClassesHost.Flag],
            TimeSpan.FromSeconds(30));

        var said = $"exit code {exitCode}; stdout: {output}; stderr: {error}";
        exitCode.Should().Be(0, said);
        output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Should().HaveCount(MacClassesHost.Askers, said)
            .And.OnlyContain(line => line == "view: True True True, element: True True True", said);
    }

    /// <summary>A parent that is not there is an error that names it, and no class is made.</summary>
    [MacFact]
    public void AClassUnderAParentAppKitDoesNotHave_IsRefusedByName()
    {
        var making = () => AppKit.Subclass("NSNoSuchView", "EQTestUnderNothing");

        making.Should().Throw<InvalidOperationException>().WithMessage("*NSNoSuchView*EQTestUnderNothing*");
        AppKit.Class("EQTestUnderNothing").Should().Be(IntPtr.Zero);
    }
}
