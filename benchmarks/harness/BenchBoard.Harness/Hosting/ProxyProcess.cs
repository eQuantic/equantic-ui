using System.Net.Sockets;
using BenchBoard.Harness.Frameworks;

namespace BenchBoard.Harness.Hosting;

/// <summary>The one reverse proxy in front of the three apps (<c>infra/BenchBoard.Proxy</c>), over TLS and HTTP/2.</summary>
public sealed class ProxyProcess : ChildProcess
{
    private ProxyProcess(string publishFolder, int port, IReadOnlyList<Framework> frameworks, string logPath)
        : base("dotnet", Arguments(publishFolder, port, frameworks), publishFolder, new Dictionary<string, string>(), logPath)
    {
    }

    private static List<string> Arguments(string publishFolder, int port, IReadOnlyList<Framework> frameworks)
    {
        var arguments = new List<string> { Path.Combine(publishFolder, "BenchBoard.Proxy.dll"), "--port", port.ToString() };
        foreach (var framework in frameworks)
        {
            arguments.Add("--route");
            arguments.Add($"{framework.Host}=http://127.0.0.1:{framework.Port}");
        }

        return arguments;
    }

    /// <summary>The hash of the proxy's certificate key, which the browser is told to accept.</summary>
    public string PublicKeyHash { get; private set; } = "";

    public static async Task<ProxyProcess> StartAsync(string publishFolder, int port, IReadOnlyList<Framework> frameworks, string logPath)
    {
        var proxy = new ProxyProcess(publishFolder, port, frameworks, logPath);
        try
        {
            for (var attempt = 0; attempt < 100; attempt++)
            {
                if (proxy.HasExited) throw new InvalidOperationException("The proxy exited before it listened.");
                try
                {
                    using var client = new TcpClient();
                    await client.ConnectAsync("127.0.0.1", port);
                    proxy.PublicKeyHash = await proxy.WaitForLineAsync("spki-sha256-base64=", TimeSpan.FromSeconds(10));
                    return proxy;
                }
                catch (SocketException)
                {
                    await Task.Delay(100);
                }
            }

            throw new TimeoutException("The proxy did not listen within 10 seconds.");
        }
        catch
        {
            await proxy.DisposeAsync();
            throw;
        }
    }
}
