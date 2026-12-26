using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A page that prefetches and holds a sheet (#2922).</summary>
[Page("/crossing-sheet")]
public sealed class CrossingSheetPage : StatefulComponent, IServerPrefetch
{
    private readonly SheetController _sheet = new(rows: 4, cols: 3);
    private string _team = "";

    public CrossingSheetPage() => _sheet.Document.SetCell(new CellRef(0, 0), "kept");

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
        page.Add(new Text($"sheet {_sheet.Document.GetCell(new CellRef(0, 0))} {_sheet.ActiveCell.Row} {_sheet.Ranges.Count}", TypeRole.BodyM));
        return page;
    }
}
