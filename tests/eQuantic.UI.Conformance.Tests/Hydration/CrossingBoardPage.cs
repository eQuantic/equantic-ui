using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A plain class inside a record, whose members are made again all the same (#2891).</summary>
[Page("/crossing-board")]
public sealed class CrossingBoardPage : StatefulComponent, IServerPrefetch
{
    private CrossingBoard? _board;

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _board = new CrossingBoard(new CrossingPanel
        {
            Area = new Rect(10, 0, 5, 5),
            Serial = 9007199254740993,
            Beside = new CrossingPanel { Area = new Rect(20, 0, 5, 5) },
        });
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var page = new Column();
        page.Add(new Text($"right {_board?.Panel.Area.Right} {_board?.Panel.Beside?.Area.Right}", TypeRole.BodyM));
        page.Add(new Text($"serial {_board?.Panel.Serial + 1}", TypeRole.BodyM));
        return page;
    }
}
