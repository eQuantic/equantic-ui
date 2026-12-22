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

    private void Write(string? line)
    {
        if (line is null) return;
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
