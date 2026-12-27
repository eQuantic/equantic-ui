using System.Diagnostics;
using System.Text;

namespace eQuantic.UI.Design;

/// <summary>
/// Reads a child to its end under one deadline, both streams from the start. The design host waited for the
/// renderer to exit before it read either stream, so a renderer that wrote more than a pipe holds, 64 KB on
/// macOS and Linux, blocked on the full pipe, never exited, and was reported as a page whose Build() does not
/// return (#997). A stream ends when the last process holding it closes it, so the deadline holds the end of
/// both streams as well as the exit.
/// <para>
/// Nothing here waits for a thread of the process's pool. A server keeps those busy, and so does the compiler this engine
/// runs: on a Windows runner a frame its process drew in 244 ms was heard 7.6 seconds later, once a read had its turn, and
/// with ten seconds to be drawn others were refused as pages that hang (#3173).
/// </para>
/// </summary>
internal static class ChildOutput
{
    /// <summary>Waits for <paramref name="child"/>, which started with both streams redirected, and what it
    /// wrote. <c>Ended</c> is false when the deadline came first, with what it wrote until then. What it wrote is kept up
    /// to <see cref="Kept"/> characters a stream and read to the end all the same: the page is somebody's code, and what
    /// it prints is not the engine's memory to give.</summary>
    internal static (bool Ended, string Output, string Error) Read(Process child, TimeSpan deadline)
    {
        var clock = Stopwatch.StartNew();
        var output = Drained(child.StandardOutput);
        var error = Drained(child.StandardError);
        var ended = child.WaitForExit(Left()) && Task.WaitAll([output, error], Left());
        // A throwaway measure: how long the wait took, against how long the child itself lived.
        var waited = clock.ElapsedMilliseconds;
        var lived = child.HasExited ? (child.ExitTime - child.StartTime).TotalMilliseconds.ToString("F0") : "still alive";
        if (Environment.GetEnvironmentVariable("EQ_FRAME_LOG") is { } log)
            lock (typeof(ChildOutput))
                File.AppendAllText(log, $"pooled={Thread.CurrentThread.IsThreadPoolThread} ended={ended} waited={waited} child={lived} poolThreads={ThreadPool.ThreadCount} poolPending={ThreadPool.PendingWorkItemCount}\n");
        return (ended, Finished(output), Finished(error));

        TimeSpan Left() => clock.Elapsed < deadline ? deadline - clock.Elapsed : TimeSpan.Zero;
    }

    /// <summary>The characters kept of each stream: more than any reason or status the renderer writes.</summary>
    internal const int Kept = 1024 * 1024;

    /// <summary>Reads on a thread of its own, which ends with the stream: on Windows an asynchronous read of a child's
    /// pipe is a blocking one on a thread of the pool, held for as long as the child lives.</summary>
    private static Task<string> Drained(StreamReader stream) => Task.Factory.StartNew(() =>
    {
        var kept = new StringBuilder();
        var buffer = new char[8192];
        int read;
        while ((read = stream.Read(buffer)) > 0)
            kept.Append(buffer, 0, Math.Min(read, Kept - kept.Length));
        return kept.ToString();
    }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

    private static string Finished(Task<string> stream) => stream.IsCompletedSuccessfully ? stream.Result : "";
}
