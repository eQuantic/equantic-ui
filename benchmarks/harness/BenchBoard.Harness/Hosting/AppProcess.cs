using System.Diagnostics;
using BenchBoard.Harness.Frameworks;

namespace BenchBoard.Harness.Hosting;

/// <summary>
/// One published BenchBoard served by Kestrel on a local port, in the Production environment, as a deployment
/// runs it. The harness reads its resident memory, which is what a session costs the server.
/// </summary>
public sealed class AppProcess : ChildProcess
{
    private readonly int _port;

    private AppProcess(Framework framework, string publishFolder, int port, string logPath)
        : base("dotnet", [Path.Combine(publishFolder, framework.Assembly)], publishFolder,
            new Dictionary<string, string>
            {
                ["ASPNETCORE_URLS"] = $"http://127.0.0.1:{port}",
                ["ASPNETCORE_ENVIRONMENT"] = "Production",
                ["DOTNET_NOLOGO"] = "1",
            }, logPath)
    {
        _port = port;
    }

    public string Address => $"http://127.0.0.1:{_port}";

    /// <summary>Starts the app and waits until it answers its first request.</summary>
    public static async Task<AppProcess> StartAsync(Framework framework, string publishFolder, int port, string logPath)
    {
        var app = new AppProcess(framework, publishFolder, port, logPath);
        try
        {
            await app.WaitUntilServingAsync(TimeSpan.FromSeconds(90));
            return app;
        }
        catch
        {
            await app.DisposeAsync();
            throw;
        }
    }

    private async Task WaitUntilServingAsync(TimeSpan timeout)
    {
        using var client = new HttpClient();
        var deadline = Stopwatch.StartNew();
        while (deadline.Elapsed < timeout)
        {
            if (HasExited) throw new InvalidOperationException($"The app on port {_port} exited before it served.");
            try
            {
                using var response = await client.GetAsync(Address + "/");
                if (response.IsSuccessStatusCode) return;
            }
            catch (HttpRequestException)
            {
                // not listening yet
            }

            await Task.Delay(200);
        }

        throw new TimeoutException($"The app on port {_port} did not serve within {timeout.TotalSeconds:0} seconds.");
    }

    /// <summary>The resident memory of the app's process, in bytes, as the operating system reports it.</summary>
    public async Task<long> ResidentBytesAsync()
    {
        var read = Process.Start(new ProcessStartInfo("ps", ["-o", "rss=", "-p", Id.ToString()])
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
        })!;
        var output = await read.StandardOutput.ReadToEndAsync();
        await read.WaitForExitAsync();
        return long.Parse(output.Trim()) * 1024;
    }
}
