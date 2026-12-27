using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>
/// A component that captures a parameter of the name of one its base takes and does not keep, so the server sends the one
/// value under that name. The twin read it under a name of its own, and drew the one it was built with (#2772).
/// </summary>
public sealed class CrossingGuest(string name) : CrossingGreeting(name.Trim()), IServerPrefetch
{
    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        name += "?";
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context) => new Text($"{name} {Greeted}", TypeRole.BodyM);
}
