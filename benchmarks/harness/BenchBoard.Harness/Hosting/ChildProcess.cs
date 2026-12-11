using System.Diagnostics;

namespace BenchBoard.Harness.Hosting;

/// <summary>
/// A program the harness started and must stop: it keeps the process, writes its output to a log file of the
/// run, and kills its whole tree when disposed, so a run leaves nothing running whatever happened to it.
/// </summary>
public class ChildProcess : IAsyncDisposable
{
    private readonly Process _process;
    private readonly StreamWriter _log;
    private readonly System.Collections.Concurrent.ConcurrentQueue<string> _lines = new();

    protected ChildProcess(string fileName, IReadOnlyList<string> arguments, string workingDirectory,
        IReadOnlyDictionary<string, string> environment, string logPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
        _log = new StreamWriter(logPath) { AutoFlush = true };
        var start = new ProcessStartInfo(fileName)
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        foreach (var (name, value) in environment) start.Environment[name] = value;

        _process = Process.Start(start) ?? throw new InvalidOperationException($"{fileName} did not start.");
        _process.OutputDataReceived += (_, line) => Write(line.Data);
        _process.ErrorDataReceived += (_, line) => Write(line.Data);
        _process.BeginOutputReadLine();
        _process.BeginErrorReadLine();
    }

    /// <summary>The operating system's id of the process.</summary>
    public int Id => _process.Id;

    public bool HasExited => _process.HasExited;

    /// <summary>Waits for the program to print a line that starts with a prefix, and returns the rest of it.</summary>
    public async Task<string> WaitForLineAsync(string prefix, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            var line = _lines.FirstOrDefault(candidate => candidate.StartsWith(prefix, StringComparison.Ordinal));
            if (line is not null) return line[prefix.Length..];
            if (_process.HasExited) break;
            await Task.Delay(50);
        }

        throw new TimeoutException($"The program did not print '{prefix}'.");
    }

    private void Write(string? line)
    {
        if (line is null) return;
        _lines.Enqueue(line);
        try { _log.WriteLine(line); }
        catch (ObjectDisposedException) { /* the run ended while the program was still talking */ }
    }

    public async ValueTask DisposeAsync()
    {
        if (!_process.HasExited)
        {
            _process.Kill(entireProcessTree: true);
            await _process.WaitForExitAsync();
        }

        await _log.DisposeAsync();
        _process.Dispose();
    }
}
