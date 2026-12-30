using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>
/// Value tuples and pairs: in a page's state, in a list, a dictionary and a record of it, in what a Server Action is
/// handed and in what it answers (#3110).
/// </summary>
[Page("/crossing-places")]
public sealed class CrossingPlacesPage : StatefulComponent, IServerPrefetch
{
    private (long ID, CrossingArticle? Article) _named;
    private (int, int, int, int, int, int, int, decimal, DateOnly) _nine;
    private List<(string Word, decimal Price)> _listed = [];
    private KeyValuePair<string, long> _pair;
    private List<KeyValuePair<CrossingArticle, (long Row, bool Held)>> _pairs = [];
    private Dictionary<(int, long), string> _keyed = [];
    private (string Word, decimal Price)? _maybe;
    private CrossingPlaced? _placed;
    private (long Total, KeyValuePair<string, decimal> Best) _traded;

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _named = (9007199254740993, Article());
        _nine = (1, 2, 3, 4, 5, 6, 7, 2.50m, new DateOnly(2026, 12, 31));
        _listed = [("tea", 0.1m), ("cup", 1.5m)];
        _pair = new("a", 9007199254740993);
        _pairs = [new(Article(), (9007199254740993, true))];
        _keyed = new() { [(3, 9007199254740993)] = "far" };
        _maybe = ("one", 0.2m);
        _placed = new((9007199254740993, "b2"), new("eur", 2.50m));
        _traded = (1, new("none", 0.5m));
        return Task.CompletedTask;
    }

    [ServerAction]
    public Task<(long Total, KeyValuePair<string, decimal> Best)> Traded((string Word, long ID) asked, List<KeyValuePair<string, decimal>> offers) =>
        Task.FromResult((asked.ID + asked.Word.Length, offers[^1]));

    public async Task Trade() => _traded = await Traded(("tea", 9007199254740993), [new("a", 1.5m), new("b", 2.50m)]);

    [ServerOnly]
    private static CrossingArticle Article() => new(9007199254740993, "tea", 2.5m, "t-1");

    public override VisualNode Build(ComponentContext context)
    {
        var page = new Column();
        page.Add(new Text($"named {_named.ID + 1} {_named.Article?.SKU} {_named.Article?.URLPrice * 2} {_named.Article == new CrossingArticle(9007199254740993, "tea", 2.5m, "t-1")}", TypeRole.BodyM));
        page.Add(new Text($"nine {_nine.Item1 + _nine.Item7} {_nine.Item8 * 2} {_nine.Item9.AddDays(1).Year}", TypeRole.BodyM));
        page.Add(new Text($"listed {string.Join(", ", _listed.Select(one => $"{one.Word} {one.Price * 2}"))}", TypeRole.BodyM));
        page.Add(new Text($"pair {_pair.Key} {_pair.Value + 1} {_pair}", TypeRole.BodyM));
        foreach (var (article, spot) in _pairs) page.Add(new Text($"pairs {article.ID + 1} {spot.Row + 1} {spot.Held}", TypeRole.BodyM));
        page.Add(new Text($"keyed {(_keyed.TryGetValue((3, 9007199254740993), out var far) ? far : "none")}", TypeRole.BodyM));
        page.Add(new Text($"maybe {_maybe?.Word} {_maybe?.Price * 2}", TypeRole.BodyM));
        page.Add(new Text($"placed {_placed?.Told()}", TypeRole.BodyM));
        page.Add(new Text($"traded {_traded.Total + 1} {_traded.Best.Key} {_traded.Best.Value * 2}", TypeRole.BodyM));
        return page;
    }
}
