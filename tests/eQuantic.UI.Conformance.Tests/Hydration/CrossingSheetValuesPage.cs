using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>
/// A page that loads values of a sheet and asks for them again: one in a field, one never set, one of each kind in a
/// list, one inside a step of a sheet, and the list an action answers. Each has to equal the one the browser makes (#3001).
/// </summary>
[Page("/crossing-sheet-values")]
public sealed class CrossingSheetValuesPage : StatefulComponent, IServerPrefetch
{
    private SheetValue _kept;
    private SheetValue _none = default;
    private SheetEdit? _step;
    private List<SheetValue> _loaded = [];
    private List<SheetValue> _answered = [];

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _kept = SheetValue.FromText("kept");
        _step = new SheetEdit { After = [new SheetCellSnapshot(new CellRef(0, 0), "kept", SheetValue.FromText("kept"))] };
        _loaded = OfEachKind();
        return Task.CompletedTask;
    }

    [ServerAction]
    public Task<List<SheetValue>> AskAsync() => Task.FromResult(OfEachKind());

    public async Task LoadAsync() => _answered = await AskAsync();

    public override VisualNode Build(ComponentContext context)
    {
        var page = new Column();
        page.Add(new Text($"field {Told(_kept, SheetValue.FromText("kept"))}", TypeRole.BodyM));
        page.Add(new Text($"unset {Told(_none, SheetValue.Empty)} {_none == default}", TypeRole.BodyM));
        page.Add(new Text($"step {(_step is null ? "none" : Told(_step.After[0].Value, SheetValue.FromText("kept")))}", TypeRole.BodyM));
        page.Add(new Text($"loaded {AllTold(_loaded)}", TypeRole.BodyM));
        page.Add(new Text($"answered {AllTold(_answered)}.", TypeRole.BodyM));
        return page;
    }

    private static List<SheetValue> OfEachKind() =>
    [
        default, SheetValue.Empty, SheetValue.FromNumber(5), SheetValue.FromText("kept"), SheetValue.FromText(""),
        SheetValue.FromBoolean(true), SheetValue.FromSerial(2), SheetValue.FromError(SheetError.Name),
    ];

    private static string AllTold(List<SheetValue> values)
    {
        var own = OfEachKind();
        var told = "";
        for (var i = 0; i < values.Count; i++) told += $"[{Told(values[i], own[i])}]";
        return told;
    }

    private static string Told(SheetValue value, SheetValue own) => $"{value.Text}/{value == own}";
}
