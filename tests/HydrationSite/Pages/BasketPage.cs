using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// A page that works on an object of the app's own class, which its prefetch loads the owner of (#2922): the browser's is the
/// one the page made, so what it keeps to itself is there from the first press.
/// </summary>
[Page("/basket")]
public sealed class BasketPage : StatefulComponent, IServerPrefetch
{
    private readonly Basket _basket = new();

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _basket.Owner = "Ada";
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context) => Column(children: [
        Text(_basket.Said()),
        Column(children: [.. _basket.Lines.Select(line => Text(line))]),
        Button("Add tea", onPressed: () => SetState(() => _basket.Add("tea"))),
    ]);
}
