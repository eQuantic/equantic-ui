using eQuantic.UI.Primitives;

namespace HydrationSite.Sections;

/// <summary>A count the server loads and a press adds to, in a component with state that its page hands nothing (#2726).
/// A page of a test holds it, and no page here.</summary>
public sealed class Counted : StatefulComponent, IServerPrefetch
{
    private int _count;

    /// <inheritdoc />
    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _count = 10;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public override VisualNode Build(ComponentContext context) =>
        Button($"Count {_count}", onPressed: () => SetState(() => _count++));
}
