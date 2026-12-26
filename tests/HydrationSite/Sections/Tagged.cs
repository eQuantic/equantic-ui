using eQuantic.UI.Primitives;

namespace HydrationSite.Sections;

/// <summary>A tag of any type, which its page hands and the component captures, beside a number drawn anew (#2726). A
/// page of a test holds it, and no page here.</summary>
public sealed class Tagged<T>(T tag) : StatelessComponent, IServerPrefetch
{
    private readonly string _id = Guid.NewGuid().ToString("N");
    private string _loaded = "";

    /// <inheritdoc />
    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _loaded = $"{tag}!";
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public override VisualNode Build(ComponentContext context) => Text($"{tag}={_loaded}:{_id.Length}");
}
