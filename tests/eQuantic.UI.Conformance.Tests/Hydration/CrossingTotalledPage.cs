using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>Two fields of one object over one list, which stays one (#2922).</summary>
[Page("/crossing-totalled")]
public sealed class CrossingTotalledPage : StatefulComponent, IServerPrefetch
{
    private readonly CrossingTotalled _order = new();

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _order.Add(12);
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var page = new Column();
        page.Add(new Text($"sum {_order.Sum()}", TypeRole.BodyM));
        return page;
    }
}
