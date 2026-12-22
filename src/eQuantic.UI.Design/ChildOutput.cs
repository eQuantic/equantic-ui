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
        var output = Drained(child.StandardOutput);
        var error = Drained(child.StandardError);
        var ended = Task.WhenAll(output, error, child.WaitForExitAsync()).Wait(deadline);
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
