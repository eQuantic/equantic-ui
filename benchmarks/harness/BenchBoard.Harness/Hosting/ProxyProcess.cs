using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using BenchBoard.Harness.Frameworks;

namespace BenchBoard.Harness.Hosting;

/// <summary>The one reverse proxy in front of a run's apps (<c>infra/BenchBoard.Proxy</c>), over TLS and HTTP/2.</summary>
public sealed class ProxyProcess : ChildProcess
{
    private readonly int _port;

    private ProxyProcess(string publishFolder, int port, IReadOnlyList<ServedApp> apps, string logPath)
        : base("dotnet", Arguments(publishFolder, port, apps), publishFolder, new Dictionary<string, string>(), logPath)
    {
        _port = port;
    }

    /// <summary>The certificate this proxy made for itself when it started, as it shows it to whoever connects.</summary>
    public async Task<X509Certificate2> CertificateAsync()
    {
        using var client = new TcpClient();
        await client.ConnectAsync("127.0.0.1", _port);
        // Taken as it is: this is where a run learns which certificate is its own proxy's.
        await using var tls = new SslStream(client.GetStream(), leaveInnerStreamOpen: false, (_, _, _, _) => true);
        await tls.AuthenticateAsClientAsync("localhost");
        return new X509Certificate2(tls.RemoteCertificate!);
    }

    private static List<string> Arguments(string publishFolder, int port, IReadOnlyList<ServedApp> apps)
    {
        var arguments = new List<string> { Path.Combine(publishFolder, "BenchBoard.Proxy.dll"), "--port", port.ToString() };
        foreach (var app in apps)
        {
            arguments.Add("--route");
            arguments.Add($"{app.Host}=http://127.0.0.1:{app.Port}");
        }

        return arguments;
    }

    public static async Task<ProxyProcess> StartAsync(string publishFolder, int port, IReadOnlyList<ServedApp> apps, string logPath)
    {
        var proxy = new ProxyProcess(publishFolder, port, apps, logPath);
        try
        {
            for (var attempt = 0; attempt < 100; attempt++)
            {
                if (proxy.HasExited) throw new InvalidOperationException("The proxy exited before it listened.");
                try
                {
                    using var client = new TcpClient();
                    await client.ConnectAsync("127.0.0.1", port);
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
