namespace BenchBoard.Harness.Frameworks;

/// <summary>One of the three implementations: how a browser reaches it behind the proxy, and where its published artifact is.</summary>
/// <param name="Id">The short name every file and table uses.</param>
/// <param name="Name">The name a reader sees.</param>
/// <param name="Host">The host name the proxy routes to it, <c>*.localhost</c>, which a browser resolves to the loopback.</param>
/// <param name="Port">The local port the app itself listens on behind the proxy.</param>
/// <param name="Project">The app's project, relative to <c>benchmarks/apps</c>.</param>
/// <param name="Assembly">The published entry assembly.</param>
public sealed record Framework(string Id, string Name, string Host, int Port, string Project, string Assembly)
{
    /// <summary>The address of a path of this app as a browser reaches it, through the proxy.</summary>
    public string Url(int proxyPort, string path) => $"https://{Host}:{proxyPort}{path}";
}
