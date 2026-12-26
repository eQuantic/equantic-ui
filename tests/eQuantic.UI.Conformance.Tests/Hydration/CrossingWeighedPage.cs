using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>Two objects <c>object.Equals</c> compares (#2922).</summary>
[Page("/crossing-weighed")]
public sealed class CrossingWeighedPage : StatefulComponent, IServerPrefetch
{
    private CrossingWeighed _one = new();
    private CrossingWeighed _other = new();

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _one = new CrossingWeighed { Weight = 3 };
        _other = new CrossingWeighed { Weight = 3 };
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var page = new Column();
        page.Add(new Text($"same {object.Equals(_one, _other)}", TypeRole.BodyM));
        return page;
    }
}
