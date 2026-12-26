using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A page that holds a class of its own with a private list, one its constructor began and one the prefetch made (#2922).</summary>
[Page("/crossing-basket")]
public sealed class CrossingBasketPage : StatefulComponent, IServerPrefetch
{
    private readonly CrossingBasket _basket = new();
    private CrossingBasket? _loaded;

    public CrossingBasketPage() => _basket.Add("cake");

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _basket.Owner = "ada";
        _basket.Add("tea");
        _loaded = new CrossingBasket { Owner = "grace" };
        _loaded.Add("milk");
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var page = new Column();
        page.Add(new Text($"basket {_basket.Count} {_basket.Said()}", TypeRole.BodyM));
        page.Add(new Text($"loaded {_loaded?.Count} {_loaded?.Said()}", TypeRole.BodyM));
        return page;
    }
}
