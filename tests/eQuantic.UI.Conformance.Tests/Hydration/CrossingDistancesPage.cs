using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>
/// A page whose state holds distances and insets (#2468), a literal and a step in each: a literal crosses as the bare
/// number it was when its member was a float, and the browser holds a <see cref="Space"/> again, equal to one it builds.
/// </summary>
[Page("/crossing-distances")]
public sealed class CrossingDistancesPage : StatefulComponent, IServerPrefetch
{
    private Space _gap;
    private Space _step;
    private Space? _none = 4;
    private EdgeInsets _plain;
    private EdgeInsets _stepped;

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _gap = 12.5f;
        _step = 2 * new Space(SpaceStep.S2, 1);
        _none = null;
        _plain = new EdgeInsets(16, 8, 4, 2);
        _stepped = new EdgeInsets(new Space(SpaceStep.S4, 1), 8, 0, -new Space(SpaceStep.S1, 1));
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var six = SpaceScale.OnGrid(6);
        var plain = _plain.Resolve(six);
        var stepped = _stepped.Resolve(six);
        var page = new Column(gap: _gap, padding: _stepped);
        page.Add(new Text($"gap {six.Resolve(_gap)} {_gap == 12.5f} {_gap.IsLiteral}", TypeRole.BodyM));
        page.Add(new Text($"step {six.Resolve(_step)} {_step == new Space(SpaceStep.S2, 2)} {_step.IsLiteral}", TypeRole.BodyM));
        page.Add(new Text($"none {_none is null}", TypeRole.BodyM));
        page.Add(new Text($"plain {plain.Horizontal} {plain.Vertical} {_plain == new EdgeInsets(16, 8, 4, 2)}", TypeRole.BodyM));
        page.Add(new Text($"stepped {stepped.Start} {stepped.Vertical} {(_stepped with { Bottom = 0 }) == new EdgeInsets(new Space(SpaceStep.S4, 1), 8, 0, 0)}", TypeRole.BodyM));
        page.Add(new Text($"node {page.Gap == _gap} {six.Resolve(page.Padding.Start)}", TypeRole.BodyM));
        return page;
    }
}
