using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>An object held as its base, whose own member the server's code sets (#2922).</summary>
[Page("/crossing-crate")]
public sealed class CrossingCratePage : StatefulComponent, IServerPrefetch
{
    private readonly CrossingCrate _crate = new CrossingSealedCrate();

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _crate.Owner = "ada";
        if (_crate is CrossingSealedCrate crate) crate.Seal = 9007199254740993;
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context) => new Text($"crate {_crate.Told()}", TypeRole.BodyM);
}
