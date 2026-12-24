using eQuantic.UI.Primitives;

namespace HydrationSite.Sections;

/// <summary>A line the server loads, in a component its page hands nothing (#2726). A page of a test holds it, and no
/// page here.</summary>
public sealed class Motto : StatelessComponent, IServerPrefetch
{
    private string _line = "none";

    /// <inheritdoc />
    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _line = "onward";
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public override VisualNode Build(ComponentContext context) => Text(_line);
}
