using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>An untouched object whose key is the server's, and whose collection stays the browser's own (#2922).</summary>
[Page("/crossing-tagged")]
public sealed class CrossingTaggedPage : StatefulComponent, IServerPrefetch
{
    private readonly CrossingTagged _tagged = new();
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
        page.Add(new Text($"tagged {_tagged.Id} {_tagged.Tags.Said()}", TypeRole.BodyM));
        return page;
    }
}
