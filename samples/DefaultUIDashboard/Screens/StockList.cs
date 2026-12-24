using eQuantic.UI.Primitives;

namespace eQuantic.Console;

/// <summary>
/// A list the browser changes after the server has loaded each of its rows, once with a key on every row and
/// once with none (#2677). Each row shows the count loaded for its own item in both. A row the server never
/// saw has no count of its own: with a key it shows none, and without one it shows its place's.
/// </summary>
public sealed class StockList : StatefulComponent
{
    private List<string> _items = ["Bolts", "Nuts", "Washers"];
    private string _picked = "Bolts";

    public override VisualNode Build(ComponentContext context) =>
        Column(gap: Space.S3, children: [
            Row(gap: Space.S2, children: [
                Button("Reverse", onPressed: () => SetState(() => _items = [.. _items.AsEnumerable().Reverse()])),
                Button("Remove the first", onPressed: () => SetState(() => _items = [.. _items.Skip(1)])),
                Button("Add screws first", onPressed: () => SetState(() => _items = ["Screws", .. _items])),
                Button("Pick the last", onPressed: () => SetState(() => _picked = _items.LastOrDefault() ?? _picked)),
            ]),
            Row(gap: Space.S6, children: [
                Column(gap: Space.S1, children: [
                    Text("With a key", TypeRole.Label, context.Theme.TextSecondary),
                    .. _items.Select(item => StockRow(item, item == _picked, key: item)),
                ]),
                Column(gap: Space.S1, children: [
                    Text("Without one", TypeRole.Label, context.Theme.TextSecondary),
                    .. _items.Select(item => StockRow(item, item == _picked)),
                ]),
            ]),
        ]);
}
