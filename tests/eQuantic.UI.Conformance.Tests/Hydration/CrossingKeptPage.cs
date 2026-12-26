using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>
/// A page whose objects each keep more than the wire says (#2922): the browser's own is given what the server's shows,
/// through the setters .NET would call, and answers from there as the server's does.
/// </summary>
[Page("/crossing-kept")]
public sealed class CrossingKeptPage : StatefulComponent, IServerPrefetch
{
    private readonly CrossingOrder _order = new();
    private CrossingDiscount _off = new(10);
    private readonly CrossingFigure _figure = new CrossingDisc();
    private readonly CrossingRenamed _renamed = new("a");
    private readonly CrossingDraft _draft = new();
    private CrossingComment? _thread;

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _order.Price = 10m;
        _off = new CrossingDiscount(20);
        _figure.Name = "disc";
        _renamed.Name = "b";
        _draft.Owner = "ada";
        _thread = new CrossingComment { Text = "a", Replies = [new() { Text = "b" }, new() { Text = "c", Replies = [new() { Text = "d" }] }] };
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var page = new Column();
        var once = _order.Total;
        _order.Quantity = 2;
        page.Add(new Text($"order {once} {_order.Total}", TypeRole.BodyM));
        _order.Quantity = 1;
        page.Add(new Text($"off {_off.Said()}", TypeRole.BodyM));
        page.Add(new Text($"figure {_figure.Name} {_figure.Area()}", TypeRole.BodyM));
        page.Add(new Text($"renamed {_renamed.Name} {_renamed.Changed()}", TypeRole.BodyM));
        page.Add(new Text($"draft {_draft.Owner} {_draft.NeedsSave()}", TypeRole.BodyM));
        page.Add(new Text($"thread {_thread?.Count()}", TypeRole.BodyM));
        return page;
    }
}
