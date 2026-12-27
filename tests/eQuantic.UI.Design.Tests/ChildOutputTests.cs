using eQuantic.UI.Tests;
using FluentAssertions;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// The design host reads its renderer to the end under one deadline (#997). It waited for the exit before
/// reading either stream, so a renderer that wrote more than a pipe holds blocked on the full pipe, never
/// exited, and was reported as a page whose Build() does not return.
/// </summary>
[Collection(ProcessPoolCollection.Name)]
public sealed class ChildOutputTests
{
    [Fact]
    public void AChildThatWritesMoreThanAPipeHolds_Finishes()
    {
        if (OperatingSystem.IsWindows()) return;
        using var child = ChildProcess.Started("sh", ["-c", "head -c 400000 /dev/zero | tr '\\0' 'x'"]);

        var (ended, output, _) = ChildOutput.Read(child, TimeSpan.FromSeconds(20));

        ended.Should().BeTrue("both streams drain from the start, so the pipe never fills");
        output.Length.Should().Be(400000);
    }

    [Fact]
    public void AChildThatNeverStopsWriting_IsKeptUpToTheLimit_AndReadToItsEnd()
    {
        if (OperatingSystem.IsWindows()) return;
        using var child = ChildProcess.Started("sh", ["-c", $"head -c {ChildOutput.Kept * 4} /dev/zero | tr '\\0' 'x'"]);

        var (ended, output, _) = ChildOutput.Read(child, TimeSpan.FromSeconds(20));

        ended.Should().BeTrue("what is not kept is still read, so the child does not block on a full pipe");
        output.Length.Should().Be(ChildOutput.Kept);
    }

    [Fact]
    public void AChildThatDoesNotEnd_IsToldByTheDeadline()
    {
        if (OperatingSystem.IsWindows()) return;
        using var child = ChildProcess.Started("sleep", ["30"]);

        var (ended, _, _) = ChildOutput.Read(child, TimeSpan.FromMilliseconds(300));
        child.Kill(entireProcessTree: true);

        ended.Should().BeFalse();
    }

    [Fact]
    public void AStreamSomethingElseHolds_IsHeldToTheDeadlineToo()
    {
        if (OperatingSystem.IsWindows()) return;
        using var child = ChildProcess.Started("sh", ["-c", "sleep 8 & exit 0"]);

        var (ended, _, _) = ChildOutput.Read(child, TimeSpan.FromMilliseconds(500));

        ended.Should().BeFalse("a stream ends when the last process holding it closes it, not at the exit");
    }

    /// <summary>What the child wrote was read, and its end told, on a thread of the pool, so a frame drawn at once was refused
    /// as a page that hangs when none came free (#3173). Both callers are here because .NET 10 runs first, on Windows, what a
    /// thread of the pool queued before it blocks, and so spares it what a caller with a thread of its own waited for.</summary>
    [Theory]
    [InlineData(TaskCreationOptions.None)]
    [InlineData(TaskCreationOptions.LongRunning)]
    public async Task AProcessWithEveryPoolThreadTaken_HearsItsChildEnd(TaskCreationOptions caller)
    {
        // Never disposed: most of what is queued here waits on it after the child was heard, and passes at once.
        var over = new ManualResetEvent(false);

        var (pooled, ended, output) = await Task.Factory.StartNew(() =>
        {
            try
            {
                // More than the pool can start in the time given: it adds one or two a second when none comes free.
                for (var taken = 0; taken < 1000; taken++) ThreadPool.QueueUserWorkItem(_ => over.WaitOne());
                using var child = OperatingSystem.IsWindows()
                    ? ChildProcess.Started("cmd", ["/c", "echo heard"])
                    : ChildProcess.Started("sh", ["-c", "echo heard"]);
                var read = ChildOutput.Read(child, TimeSpan.FromSeconds(30));
                return (Thread.CurrentThread.IsThreadPoolThread, read.Ended, read.Output);
            }
            finally
            {
                over.Set();
            }
        }, CancellationToken.None, caller, TaskScheduler.Default);

        pooled.Should().Be(caller == TaskCreationOptions.None);
        ended.Should().BeTrue("the child ended at once, and nothing of the wait needs a thread of the pool");
        output.Trim().Should().Be("heard");
    }
}
