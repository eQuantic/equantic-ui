using BenchBoard.Components;
using BenchBoard.Data;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace BenchBoard.Pages;

/// <summary>
/// The grid: 1,000 rows by 6 columns, all of them in the document. It sorts by three columns, selects a
/// row with its checkbox, and edits a quantity in place, which recalculates the row's total and the
/// grand total.
/// </summary>
[Page("/grid", Title = "BenchBoard grid")]
public sealed class GridPage : StatefulComponent, IServerPrefetch
{
    private static readonly string[] Columns = ["Select", "Name", "Region", "Qty", "Price", "Total"];

    private GridRow[] _rows = [];
    private int[] _selected = [];
    private string _sortColumn = "";
    private bool _descending;
    private int _editing;
    private string _draft = "";

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _rows = new DataGenerator().Rows(1000);
        return Task.CompletedTask;
    }

    private GridRow[] Sorted()
    {
        if (_sortColumn == "name") return (_descending ? _rows.OrderByDescending(row => row.Name) : _rows.OrderBy(row => row.Name)).ToArray();
        if (_sortColumn == "qty") return (_descending ? _rows.OrderByDescending(row => row.Qty) : _rows.OrderBy(row => row.Qty)).ToArray();
        if (_sortColumn == "total") return (_descending ? _rows.OrderByDescending(row => row.Total) : _rows.OrderBy(row => row.Total)).ToArray();
        return _rows;
    }

    private void SortBy(string column) =>
        SetState(() =>
        {
            _descending = _sortColumn == column && !_descending;
            _sortColumn = column;
        });

    private void Select(int id) =>
        SetState(() => _selected = _selected.Contains(id) ? _selected.Where(selected => selected != id).ToArray() : [.. _selected, id]);

    private void Edit(GridRow row) =>
        SetState(() =>
        {
            _editing = row.Id;
            _draft = $"{row.Qty}";
        });

    private void Save()
    {
        if (!int.TryParse(_draft, out var qty))
        {
            return;
        }

        SetState(() =>
        {
            _rows = _rows.Select(row => row.Id == _editing ? row.WithQty(qty) : row).ToArray();
            _editing = 0;
        });
    }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var sorted = Sorted();
        var total = _rows.Sum(row => row.Total);

        VisualNode Heading(int column)
        {
            var key = column == 1 ? "name" : column == 3 ? "qty" : column == 5 ? "total" : "";
            if (key.Length == 0) return Text(Columns[column], TypeRole.Label);
            var mark = _sortColumn == key ? (_descending ? " v" : " ^") : "";
            return new Pressable(Text(Columns[column] + mark, TypeRole.Label), () => SortBy(key)) { Bookmark = $"sort-{key}" };
        }

        VisualNode Cell(int index, int column)
        {
            var row = sorted[index];
            if (column == 0)
            {
                return new Checkbox(_selected.Contains(row.Id), () => Select(row.Id)) { Bookmark = $"select-{row.Id}" };
            }

            if (column == 1) return new Text(row.Name, TypeRole.BodyM) { Bookmark = $"cell-{row.Id}-name" };
            if (column == 3)
            {
                if (_editing == row.Id)
                {
                    var editor = new Row(gap: Space.S2);
                    editor.Add(new TextInput(_draft, value => SetState(() => _draft = value), size: SizeVariant.Medium)
                        { Bookmark = "edit-input" });
                    editor.Add(new Button("Save", size: SizeVariant.Small, onPressed: Save) { Bookmark = "edit-save" });
                    return editor;
                }

                return new Pressable(Text($"{row.Qty}", TypeRole.BodyM), () => Edit(row)) { Bookmark = $"cell-{row.Id}-qty" };
            }

            if (column == 5) return new Text($"{row.Total}", TypeRole.BodyM) { Bookmark = $"cell-{row.Id}-total" };
            return new Text(column == 2 ? row.Region : $"{row.Price}", TypeRole.BodyM);
        }

        return new AppFrame("/grid", Column(gap: Space.S3, children: [
            Row(gap: Space.S5, children: [
                new Text($"Total: {total}", TypeRole.BodyL, theme.TextPrimary) { Bookmark = "grand-total" },
                new Text($"{_selected.Length} selected", TypeRole.BodyL, theme.TextSecondary) { Bookmark = "selected-count" },
            ]),
            new Table(Columns, sorted.Select(row => (IReadOnlyList<string>)[]).ToArray(),
                headerBuilder: Heading, cellBuilder: Cell, rowKey: index => $"{sorted[index].Id}",
                rowValue: index => (sorted[index], _selected.Contains(sorted[index].Id),
                    _editing == sorted[index].Id ? _draft : null)),
        ]));
    }
}
