using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A class and a record whose override leaves the base keeping a value of its own (#2902).</summary>
[Page("/crossing-overrides")]
public sealed class CrossingOverridesPage : StatefulComponent, IServerPrefetch
{
    private CrossingLoud? _loud;
    private CrossingRing? _circle;

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _loud = new CrossingLoud { Name = "ada" };
        _circle = new CrossingRing("c");
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var page = new Column();
        page.Add(new Text($"loud {_loud?.Name}", TypeRole.BodyM));
        page.Add(new Text($"circle {_circle == new CrossingRing("c")} {_circle?.Kind}", TypeRole.BodyM));
        return page;
    }
}
