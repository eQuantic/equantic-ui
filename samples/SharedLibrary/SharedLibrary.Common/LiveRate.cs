using eQuantic.UI.Primitives;

namespace SharedLibrary.Common;

/// <summary>
/// A base for what shows today's rate: it loads the rate on the server and keeps it in a field of its own, private to this
/// library. A row or a page of an app derives from it and writes nothing about the loading, and the rate is in the browser
/// as it was on the server.
/// </summary>
public abstract class LiveRate : StatelessComponent, IServerPrefetch
{
    private decimal _rate;

    /// <summary>The rate in words.</summary>
    protected string Rate => $"1 EUR = {_rate} USD";

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _rate = 1.0875m;
        return Task.CompletedTask;
    }
}
