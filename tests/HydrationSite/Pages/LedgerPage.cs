using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;

namespace HydrationSite.Pages;

/// <summary>
/// A page that keeps a sheet's controller beside what its prefetch loads (#2922): the sheet drawn is the one the page
/// made, and once mounted it takes an entry, undoes it and moves, which needs the history and the document inside it.
/// </summary>
[Page("/ledger")]
public sealed class LedgerPage : StatefulComponent, IServerPrefetch
{
    private readonly SheetController _sheet = Seeded();
    private string _team = "";

    private static SheetController Seeded()
    {
        var sheet = new SheetController(rows: 6, cols: 3);
        sheet.Document.SetCell(new CellRef(0, 0), "Ledger");
        return sheet;
    }

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _team = "Core";
        return Task.CompletedTask;
    }

    protected override void OnMount()
    {
        var at = new CellRef(1, 0);
        var entered = _sheet.SetCell(at, "Rent") ? _sheet.Document.GetCell(at) : "nothing";
        _sheet.Move(1, 0);
        if (entered != "Rent" || _sheet.Document.GetCell(new CellRef(0, 0)) != "Ledger" || _sheet.ActiveCell.Row != 1)
            throw new InvalidOperationException($"The page's sheet took '{entered}' and stands at row {_sheet.ActiveCell.Row}.");
    }

    public override VisualNode Build(ComponentContext context) => Column(children: [
        Text(_team, TypeRole.Heading),
        Spreadsheet(_sheet, width: 480, height: 240),
    ]);
}
