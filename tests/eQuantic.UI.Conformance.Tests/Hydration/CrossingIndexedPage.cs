using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>An object whose getter keeps what it works out, and is asked nothing before it has what arrived (#2922).</summary>
[Page("/crossing-indexed")]
public sealed class CrossingIndexedPage : StatefulComponent, IServerPrefetch
{
    private readonly CrossingIndexed _cart = new();

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _cart.Lines.Add("tea");
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var page = new Column();
        page.Add(new Text(_cart.Lines.Count > 0 && _cart.Has("tea") ? "index yes" : "index no", TypeRole.BodyM));
        return page;
    }
}
