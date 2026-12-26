using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// A page that keeps the navigator in a field beside what its prefetch loads (#2771): the server's crossed with the
/// data, and the browser, whose navigator is one object and no class, did not start. Once mounted it asks its own where
/// the page stands, and says an error when that is not here.
/// </summary>
[Page("/hands")]
public sealed class HandsPage : StatefulComponent, IServerPrefetch
{
    private Navigator? _navigator;
    private string _loaded = "";

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _loaded = "Loaded";
        return Task.CompletedTask;
    }

    protected override void OnMount()
    {
        if (_navigator?.Location != "/hands")
            throw new InvalidOperationException($"The page's navigator stands at '{_navigator?.Location}'.");
    }

    public override VisualNode Build(ComponentContext context)
    {
        _navigator = Navigator.Of(context);
        return Column(children: [
            Text(_loaded, TypeRole.Heading),
            Button("Home", onPressed: () => _navigator!.Go("/")),
        ]);
    }
}
