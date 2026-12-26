using eQuantic.UI.Primitives;

namespace HydrationSite.Sections;

/// <summary>A title its page hands through a property that keeps it in a field of its own, beside what the server loaded
/// for it, in a component whose constructor takes nothing (#2726). A page of a test holds it, and no page here.</summary>
public sealed class Headline : StatelessComponent, IServerPrefetch
{
    private string _title = "";
    private int _views;

    /// <summary>The title.</summary>
    public string Title { get => _title; set => _title = value.Trim(); }

    /// <inheritdoc />
    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _views = 10 * _title.Length;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public override VisualNode Build(ComponentContext context) => Text($"{_title}={_views}");
}
