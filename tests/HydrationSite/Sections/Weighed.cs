using eQuantic.UI.Primitives;

namespace HydrationSite.Sections;

/// <summary>A row that loads the weight of its symbol and keeps it to itself: a base a component of another project derives
/// from, writing nothing about the loading (#2958).</summary>
public abstract class Weighed : Listed, IServerPrefetch
{
    private int _weight;

    /// <summary>The weight.</summary>
    protected int Weight => _weight;

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _weight = Symbol.Length * 10;
        return Task.CompletedTask;
    }
}
