using System.ComponentModel;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// What is asked again, and for how long, of a program that will not start (#2805): the one answer Linux gives of a program
/// still open for writing, and no other.
/// </summary>
public class BusyProgramTests
{
    private const int NoSuchFile = 2;
    private const int TextFileBusy = 26;

    [Fact]
    public void AnyOtherRefusal_IsTheCallersAtOnce()
    {
        var asked = 0;
        var start = () => BusyProgram.StartedOnceLetGo<int>(() => throw Refused(++asked, NoSuchFile));

        start.Should().Throw<Win32Exception>().Which.NativeErrorCode.Should().Be(NoSuchFile);
        asked.Should().Be(1);
    }

    [Fact]
    public void AProgramOpenForWriting_IsAskedAgain_OnLinuxAlone()
    {
        var asked = 0;
        var start = () => BusyProgram.StartedOnceLetGo(() => ++asked < 3 ? throw Refused(asked, TextFileBusy) : asked);

        if (OperatingSystem.IsLinux()) start().Should().Be(3);
        else start.Should().Throw<Win32Exception>("26 is another answer everywhere else");
        asked.Should().Be(OperatingSystem.IsLinux() ? 3 : 1);
    }

    [Fact]
    public void AProgramNothingLetsGoOf_IsRefusedInTheEnd()
    {
        // It lets go in the end, seconds past the deadline, so a retry with no end answers here and is not a run that hangs.
        var asked = 0;
        var start = () => BusyProgram.StartedOnceLetGo(
            () => ++asked < 400 ? throw Refused(asked, TextFileBusy) : asked, TimeSpan.FromMilliseconds(500));

        start.Should().Throw<Win32Exception>().Which.NativeErrorCode.Should().Be(TextFileBusy);
        if (OperatingSystem.IsLinux()) asked.Should().BeGreaterThan(1);
    }

    private static Win32Exception Refused(int time, int error) => new(error, $"refused, time {time}");
}
