using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>An object declared before the one whose property runs its code (#2922).</summary>
[Page("/crossing-spoken")]
public sealed class CrossingSpokenPage : StatefulComponent, IServerPrefetch
{
    private readonly CrossingSpoken _spoken = new();
    private readonly CrossingSpokenShelf _shelf;

    public CrossingSpokenPage() => _shelf = new CrossingSpokenShelf(_spoken);

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _spoken.Owner = "ada";
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var page = new Column();
        page.Add(new Text($"label {_shelf.Label}", TypeRole.BodyM));
        return page;
    }

    public string Turned() => _shelf.Turn();
}
