using Yarp.ReverseProxy.Configuration;

namespace BenchBoard.Proxy;

/// <summary>The reverse proxy's routes and clusters: one of each per app, selected by the host name.</summary>
public static class ProxyRoutes
{
    public static (IReadOnlyList<RouteConfig> Routes, IReadOnlyList<ClusterConfig> Clusters) For(ProxyOptions options)
    {
        var routes = new List<RouteConfig>();
        var clusters = new List<ClusterConfig>();
        foreach (var (host, address) in options.Routes)
        {
            routes.Add(new RouteConfig
            {
                RouteId = host,
                ClusterId = host,
                Match = new RouteMatch { Hosts = [host], Path = "{**catch-all}" },
                // The Host a browser asked for reaches the app unchanged, as a production proxy sends it:
                // eQuantic.UI refuses a Server Action whose Origin is not its own Host, and the Blazor
                // circuit checks the same, so a proxy that rewrote it would break the apps and not test them.
                Transforms = [new Dictionary<string, string> { ["RequestHeaderOriginalHost"] = "true" }],
            });
            clusters.Add(new ClusterConfig
            {
                ClusterId = host,
                Destinations = new Dictionary<string, DestinationConfig> { ["app"] = new() { Address = address } },
            });
        }

        return (routes, clusters);
    }
}
