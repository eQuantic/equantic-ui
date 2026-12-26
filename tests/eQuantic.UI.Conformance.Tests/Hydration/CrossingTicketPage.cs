using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A page whose prefetch leaves alone an object that shows a key of its own (#2922).</summary>
[Page("/crossing-ticket")]
public sealed class CrossingTicketPage : StatefulComponent, IServerPrefetch
{
    private readonly CrossingTicket _ticket = new();
    private string _team = "";

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _team = "core";
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var page = new Column();
        page.Add(new Text($"team {_team}", TypeRole.BodyM));
        page.Add(new Text($"ticket {_ticket.Said()}", TypeRole.BodyM));
        return page;
    }
}
