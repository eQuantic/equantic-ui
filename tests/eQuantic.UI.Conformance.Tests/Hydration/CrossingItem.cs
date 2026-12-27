using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>
/// A component whose parent hands it a value of each kind the instance holds in a slot of its own: a parameter it
/// captures beside its base's property of that name, a property a derived type can override, and the one it overrides.
/// Its price is the server's.
/// </summary>
public sealed class CrossingItem(string title) : CrossingShelf("shelf"), IServerPrefetch
{
    private int _price;

    public override int Level { get; set; }

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _price = 10;
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context) =>
        new Text($"{Title} {title} {Rank} {Level} {_price}", TypeRole.BodyM);
}
