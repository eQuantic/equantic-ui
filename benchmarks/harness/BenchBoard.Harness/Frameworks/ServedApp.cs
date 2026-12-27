namespace BenchBoard.Harness.Frameworks;

/// <summary>A published ASP.NET Core app a run serves behind the proxy, and how a browser reaches it.</summary>
/// <param name="Id">The short name every file and table uses.</param>
/// <param name="Name">The name a reader sees.</param>
/// <param name="Host">The host name the proxy routes to it, <c>*.localhost</c>, which a browser resolves to the loopback.</param>
/// <param name="Port">The local port the app itself listens on behind the proxy.</param>
/// <param name="Assembly">The published entry assembly.</param>
public record ServedApp(string Id, string Name, string Host, int Port, string Assembly)
{
    /// <summary>The folder it is published into, under the run's artifacts.</summary>
    public string Artifact { get; init; } = Id;

    /// <summary>What it is started with, for an artifact that serves more than one app.</summary>
    public IReadOnlyList<string> Arguments { get; init; } = [];

    /// <summary>The address of a path of this app as a browser reaches it, through the proxy.</summary>
    public string Url(int proxyPort, string path) => $"https://{Host}:{proxyPort}{path}";
}
