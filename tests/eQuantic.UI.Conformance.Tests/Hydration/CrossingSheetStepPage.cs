using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>
/// A page that loads two steps of a sheet of Excel's width and undoes each on a sheet of its own: a delete, whose undo gives
/// back a column's width, and an insert that added no column, whose undo takes none. A step is its own inverse, so one
/// that crosses without the sizes it keeps undoes to another sheet (#2268).
/// </summary>
[Page("/crossing-sheet-step")]
public sealed class CrossingSheetStepPage : StatefulComponent, IServerPrefetch
{
    private SheetEdit? _deleted;
    private SheetEdit? _inserted;

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var sheet = new SheetController(10, 16_384);
        sheet.Document.SetCell(new CellRef(0, 1), "kept");
        sheet.Document.SetColWidth(1, 150f);
        sheet.Delete(SheetAxis.Cols, 1);
        _deleted = sheet.History.PopUndo();

        sheet = new SheetController(10, 16_384);
        sheet.Insert(SheetAxis.Cols, 0);
        _inserted = sheet.History.PopUndo();
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var page = new Column();
        page.Add(new Text($"delete {Undone(_deleted, 16_383)}", TypeRole.BodyM));
        page.Add(new Text($"insert {Undone(_inserted, 16_384)}", TypeRole.BodyM));
        return page;
    }

    private static string Undone(SheetEdit? step, int cols)
    {
        if (step is null) return "nothing";
        var sheet = new SheetController(10, cols);
        sheet.History.Push(step);
        sheet.Undo();
        return $"{sheet.Document.Rows} {sheet.Document.Cols} {sheet.Document.ColWidth(1)} {sheet.Document.GetCell(new CellRef(0, 1))}.";
    }
}
