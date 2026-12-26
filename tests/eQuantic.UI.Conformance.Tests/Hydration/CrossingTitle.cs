using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>
/// A component whose prefetch writes each value it keeps beside one of its base's of the same name: the parameters it
/// captures, over the base's <c>Title</c> and <c>Symbol()</c>, and the store of its override, over the base's. On one
/// name, the browser drew one of the two twice (#2772).
/// </summary>
public sealed class CrossingTitle(string title, string symbol) : CrossingHeading(title + "1"), IServerPrefetch
{
    public override int Level { get; protected set; } = 2;

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        title += "?";
        symbol += "!";
        Title = "LOADED";
        Level = 5;
        base.Level = 3;
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context) =>
        new Text($"{Marked} {title} {symbol} {Level} {base.Level}", TypeRole.BodyM);
}
