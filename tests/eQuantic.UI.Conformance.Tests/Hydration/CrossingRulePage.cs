using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>Two objects whose code only an implementation, and an override, calls (#2922).</summary>
[Page("/crossing-rule")]
public sealed class CrossingRulePage : StatefulComponent, IServerPrefetch
{
    private readonly ICrossingRule _rule = new CrossingVipRule();
    private readonly CrossingPurchase _purchase = new();
    private readonly CrossingParcel _parcel = new();

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _purchase.Total = 5;
        _parcel.Weight = 5;
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var page = new Column();
        page.Add(new Text($"rule {_rule.Price(_purchase)}", TypeRole.BodyM));
        page.Add(new CrossingParcelCard(_parcel));
        return page;
    }
}
