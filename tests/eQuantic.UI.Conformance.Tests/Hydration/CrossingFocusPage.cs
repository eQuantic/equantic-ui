using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A page that prefetches and holds focus nodes, one of them in an array and one of a scope, as the wiki's search and
/// keypad hold them (#2922).</summary>
[Page("/crossing-focus")]
public sealed class CrossingFocusPage : StatefulComponent, IServerPrefetch
{
    private readonly FocusNode _query = new();
    private readonly FocusScopeNode _results = new();
    private readonly FocusNode[] _keys = [new FocusNode(), new FocusNode { SkipTraversal = true }];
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
        page.Add(new Focus(new Text("query", TypeRole.BodyM), _query));
        page.Add(new Focus(new Text("first key", TypeRole.BodyM), _keys[0]));
        page.Add(new Text($"asked {Asked(_query)} {_results.NextFocus()} {_keys.Length} {_keys[1].SkipTraversal}", TypeRole.BodyM));
        return page;
    }

    private static bool Asked(FocusNode node)
    {
        node.RequestFocus();
        return node.HasFocus;
    }
}
