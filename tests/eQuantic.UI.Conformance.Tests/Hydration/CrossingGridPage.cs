using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>
/// A page whose prefetch fills rectangular arrays, whose first build reads their elements, their lengths and
/// their walk. The document carried none of them, since System.Text.Json refuses the type (#2651).
/// </summary>
[Page("/crossing-grid")]
public sealed class CrossingGridPage : StatefulComponent, IServerPrefetch
{
    private int[,] _cells = { { 0 } };
    private long[,,] _wide = new long[1, 1, 1];
    private CrossingPoint[,]? _points;
    private int[,]? _none = new int[1, 1];

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _cells = new[,] { { 1, 2, 3 }, { 4, 5, 6 } };
        _wide = new long[1, 2, 1];
        _wide[0, 1, 0] = 9007199254740993;
        _points = new[,] { { new CrossingPoint(1, 2), new CrossingPoint(3, 4) } };
        _none = null;
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var walked = "";
        foreach (var cell in _cells) walked += "," + cell;

        var page = new Column();
        page.Add(new Text($"cells {walked} {_cells[1, 0]} {_cells.Length} {_cells.GetLength(1)}", TypeRole.BodyM));
        page.Add(new Text($"wide {_wide[0, 1, 0] + 1} {_wide.Rank}", TypeRole.BodyM));
        page.Add(new Text($"point {_points![0, 1] == new CrossingPoint(3, 4)}", TypeRole.BodyM));
        page.Add(new Text($"none {_none == null}", TypeRole.BodyM));
        return page;
    }
}
