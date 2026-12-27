using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>
/// Members the browser reads under one name, whatever they are called: in a page's state, and in what a Server Action
/// answers (#2988, #2990).
/// </summary>
[Page("/crossing-names")]
public sealed class CrossingNamesPage : StatefulComponent, IServerPrefetch
{
    private CrossingArticle? _article;
    private CrossingBin _bin;
    private CrossingBill? _bill;
    private CrossingOpenEntries? _open;
    private CrossingOpenEntries? _bare;
    private CrossingOpenEntries? _empty;
    private CrossingOpenValues? _values;
    private CrossingOpenNodes? _nodes;

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _article = Article();
        _bin = new CrossingBin { ID = 9007199254740993, Shelf = "b2" };
        _bill = new CrossingBill { ID = 9007199254740993, Id = 7, Total = 0.1m, URL = Article(), Note = "paid" };
        var one = JsonDocument.Parse("1").RootElement;
        _open = new CrossingOpenEntries(2) { More = new() { ["qty"] = one, ["x"] = one } };
        _bare = new CrossingOpenEntries(3);
        _empty = new CrossingOpenEntries(6) { More = [] };
        _nodes = new CrossingOpenNodes(8) { More = new() { ["qty"] = 1 } };
        _values = new CrossingOpenValues(4) { More = new Dictionary<string, object> { ["x"] = 5 } };
        return Task.CompletedTask;
    }

    [ServerAction]
    public Task<CrossingBill> Billed() => Task.FromResult(new CrossingBill { ID = 9007199254740995, Id = 8, Total = 0.2m, URL = Article(), Note = "due" });

    public async Task Bill() => _bill = await Billed();

    [ServerOnly]
    private static CrossingArticle Article() => new(9007199254740993, "tea", 2.5m, "t-1");

    private static string Kind(CrossingPaper? paper) => paper?.Kind ?? "none";

    public override VisualNode Build(ComponentContext context)
    {
        var page = new Column();
        page.Add(new Text($"article {_article?.ID + 1} {_article?.SKU} {_article?.URLPrice * 2} {_article?.Code}", TypeRole.BodyM));
        page.Add(new Text($"bin {_bin.Told()}", TypeRole.BodyM));
        page.Add(new Text($"bill {_bill?.Told()} {Kind(_bill)}", TypeRole.BodyM));
        page.Add(new Text($"open {_open?.Told()} | bare {_bare?.Told()} | empty {_empty?.Told()} | values {_values?.Told()} | nodes {_nodes?.Qty}", TypeRole.BodyM));
        return page;
    }
}
