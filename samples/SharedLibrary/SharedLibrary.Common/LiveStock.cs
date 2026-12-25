using eQuantic.UI.Primitives;

namespace SharedLibrary.Common;

/// <summary>A base for what shows a warehouse's stock, in a field the app's component reads.</summary>
public abstract class LiveStock : StatelessComponent, IServerPrefetch
{
    /// <summary>How many there are.</summary>
    protected long InStock;

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        InStock = 9_007_199_254_740_993;
        return Task.CompletedTask;
    }
}
