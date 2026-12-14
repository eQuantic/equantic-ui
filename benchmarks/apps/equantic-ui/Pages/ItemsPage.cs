using BenchBoard.Components;
using BenchBoard.Data;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace BenchBoard.Pages;

/// <summary>
/// The list: 100 deterministic items, filtered by what is typed, sorted by name on demand, with an item
/// added at the end and a status that cycles. The data comes from the server once, and every gesture
/// after it runs in the browser.
/// </summary>
[Page("/", Title = "BenchBoard")]
public sealed class ItemsPage : StatefulComponent, IServerPrefetch
{
    private Item[] _items = [];
    private string _filter = "";
    private int _sort;
    private int _added;

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _items = new DataGenerator().Items(100);
        return Task.CompletedTask;
    }

    private Item[] Visible()
    {
        var needle = _filter.ToLowerInvariant();
        var shown = _items.Where(item => needle.Length == 0 || item.Name.ToLowerInvariant().Contains(needle));
        if (_sort == 1) return shown.OrderBy(item => item.Name, StringComparer.Ordinal).ToArray();
        if (_sort == 2) return shown.OrderByDescending(item => item.Name, StringComparer.Ordinal).ToArray();
        return shown.ToArray();
    }

    private void Toggle(int id) =>
        SetState(() => _items = _items.Select(item => item.Id == id ? item.Toggled() : item).ToArray());

    private void Add() =>
        SetState(() =>
        {
            _added++;
            _items = [.. _items, new Item(_items.Length + 1, $"Added item {_added}", ItemStatus.Todo)];
        });

    private void Sort() => SetState(() => _sort = _sort == 1 ? 2 : 1);

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var visible = Visible();

        return new AppFrame("/", Column(gap: Space.S3, children: [
            Row(gap: Space.S3, cross: CrossAlign.End, children: [
                Flexible(new TextInput(_filter, value => SetState(() => _filter = value), title: "Filter",
                    placeholder: "Filter by name") { Bookmark = "filter" }),
                new Button("Sort by name", Variant.Outline, onPressed: Sort) { Bookmark = "sort" },
                new Button("Add item", onPressed: Add) { Bookmark = "add" },
            ]),
            Row(gap: Space.S4, children: [
                new Text($"{visible.Length} of {_items.Length} items", TypeRole.BodyM, theme.TextSecondary) { Bookmark = "count" },
                new Text(_sort == 0 ? "unsorted" : _sort == 1 ? "ascending" : "descending", TypeRole.BodyM,
                    theme.TextSecondary) { Bookmark = "sort-state" },
            ]),
            Column(gap: Space.S1, children: [
                .. visible.Select(item => Entry(item, theme)),
            ]),
        ]));
    }

    private VisualNode Entry(Item item, IAppTheme theme)
    {
        var row = new Row(gap: Space.S4) { Key = $"item-{item.Id}", Bookmark = $"item-{item.Id}" };
        row.Add(new Text(item.Name, TypeRole.BodyM, theme.TextPrimary) { Bookmark = $"item-{item.Id}-name" });
        row.Add(new Text(item.Status.ToString(), TypeRole.BodyM, theme.TextSecondary) { Bookmark = $"item-{item.Id}-status" });
        row.Add(new Button("Toggle", Variant.Outline, SizeVariant.Small, onPressed: () => Toggle(item.Id))
            { Bookmark = $"item-{item.Id}-toggle" });
        return row;
    }
}
