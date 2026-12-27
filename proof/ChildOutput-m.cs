using System.Diagnostics;
using System.Text;

namespace eQuantic.UI.Design;

/// <summary>
/// Reads a child to its end under one deadline, both streams from the start. The design host waited for the
/// renderer to exit before it read either stream, so a renderer that wrote more than a pipe holds, 64 KB on
/// macOS and Linux, blocked on the full pipe, never exited, and was reported as a page whose Build() does not
/// return (#997). A stream ends when the last process holding it closes it, so the deadline holds the end of
/// both streams as well as the exit.
/// </summary>
internal static class ChildOutput
{
    /// <summary>Waits for <paramref name="child"/>, which started with both streams redirected, and what it
    /// wrote. <c>Ended</c> is false when the deadline came first, with what it wrote until then. What it wrote is kept up
    /// to <see cref="Kept"/> characters a stream and read to the end all the same: the page is somebody's code, and what
    /// it prints is not the engine's memory to give.</summary>
    internal static (bool Ended, string Output, string Error) Read(Process child, TimeSpan deadline)
    {
        // A throwaway measure: when each of the three is heard, against how long the child itself lived.
        var clock = Stopwatch.StartNew();
        var started = DateTime.Now;
        long outAt = -1, errAt = -1, exitAt = -1;
        var output = Drained(child.StandardOutput);
        var error = Drained(child.StandardError);
        var exit = child.WaitForExitAsync();
        output.GetAwaiter().OnCompleted(() => outAt = clock.ElapsedMilliseconds);
        error.GetAwaiter().OnCompleted(() => errAt = clock.ElapsedMilliseconds);
        exit.GetAwaiter().OnCompleted(() => exitAt = clock.ElapsedMilliseconds);
        var most = 0; var pending = 0L;
        var ended = false;
        {
            var all = Task.WhenAll(output, error, exit);
            while (!ended && clock.Elapsed < deadline)
            {
                ended = all.Wait(TimeSpan.FromMilliseconds(50));
                most = Math.Max(most, ThreadPool.ThreadCount);
                pending = Math.Max(pending, ThreadPool.PendingWorkItemCount);
            }
        }
        ThreadPool.GetMinThreads(out var least, out _);
        var lived = child.HasExited ? (child.ExitTime - child.StartTime).TotalMilliseconds.ToString("F0") : "still alive";
        var log = Environment.GetEnvironmentVariable("EQ_FRAME_LOG");
        if (log is not null)
            lock (typeof(ChildOutput))
                File.AppendAllText(log, $"{started:HH:mm:ss.fff} pooled={Thread.CurrentThread.IsThreadPoolThread} ended={ended} waited={clock.ElapsedMilliseconds} child={lived} out={outAt} err={errAt} exit={exitAt} " +
                    $"poolThreads={most} poolPending={pending} min={least} cpus={Environment.ProcessorCount} pid={child.Id}\n");
        return (ended, Finished(output), Finished(error));
    }

    /// <summary>The characters kept of each stream: more than any reason or status the renderer writes.</summary>
    internal const int Kept = 1024 * 1024;

    private static async Task<string> Drained(StreamReader stream)
    {
        var kept = new StringBuilder();
        var buffer = new char[8192];
        int read;
        while ((read = await stream.ReadAsync(buffer).ConfigureAwait(false)) > 0)
            kept.Append(buffer, 0, Math.Min(read, Kept - kept.Length));
        return kept.ToString();
    }

    private static string Finished(Task<string> stream) => stream.IsCompletedSuccessfully ? stream.Result : "";
}
