using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>Objects made over others of the page, whose classes have no code the browser runs (#2922).</summary>
[Page("/crossing-owned")]
public sealed class CrossingOwnedPage : StatefulComponent, IServerPrefetch
{
    private readonly CrossingOwned _owned = new();
    private readonly CrossingAsset _asset = new CrossingVan();
    private readonly CrossingOwnerLabel _owner;
    private readonly CrossingAssetLabel _place;

    public CrossingOwnedPage()
    {
        _owner = new CrossingOwnerLabel(_owned);
        _place = new CrossingAssetLabel(_asset);
    }

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _owned.Owner = "ada";
        _asset.Place = "dock";
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var page = new Column();
        page.Add(new Text($"owned {_owner.Said()}", TypeRole.BodyM));
        page.Add(new Text($"placed {_place.Said()}", TypeRole.BodyM));
        return page;
    }
}
