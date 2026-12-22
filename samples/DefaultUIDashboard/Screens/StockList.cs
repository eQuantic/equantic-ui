using eQuantic.UI.Primitives;

namespace eQuantic.Console;

/// <summary>
/// A list the browser changes after the server has loaded each of its rows: every row keeps its own count
/// wherever its key moves it, and a row the server never saw has none (#2677).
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
                Button("Pick the last", onPressed: () => SetState(() => _picked = _items[^1])),
            ]),
            Column(gap: Space.S1, children: [
                .. _items.Select(item => StockRow(item, item == _picked, key: item)),
            ]),
        ]);
}
