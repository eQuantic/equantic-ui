namespace BenchBoard.Proxy;

/// <summary>
/// What the proxy is asked: the port it listens on over TLS and, for each app, the host name a browser
/// reaches it by and the local address the app listens on. <c>--route equantic-ui.localhost=http://127.0.0.1:5101</c>.
/// </summary>
public sealed record ProxyOptions(int Port, IReadOnlyDictionary<string, string> Routes)
{
    public static ProxyOptions Parse(string[] args)
    {
        var port = 8443;
        var routes = new Dictionary<string, string>();
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] == "--port") port = int.Parse(args[++i]);
            else if (args[i] == "--route")
            {
                var pair = args[++i].Split('=', 2);
                routes[pair[0]] = pair[1];
            }
            else throw new ArgumentException($"Unknown argument '{args[i]}'.");
        }

        if (routes.Count == 0) throw new ArgumentException("At least one --route host=url is needed.");
        return new ProxyOptions(port, routes);
    }
}
