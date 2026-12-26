using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>An object its page makes in <c>Build</c> from what the prefetch loaded, as EQ2021 says to (#2922).</summary>
[Page("/crossing-tally")]
public sealed class CrossingTallyPage : StatefulComponent, IServerPrefetch
{
    private List<string> _lines = [];
    private CrossingTally? _tally;

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _lines = ["tea", "milk"];
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context)
    {
        // The server builds the page once before its data is there.
        if (_lines.Count > 0) _tally ??= TallyOf(_lines);
        var page = new Column();
        page.Add(new Text($"tally {_tally?.Said() ?? "none"}", TypeRole.BodyM));
        return page;
    }

    private static CrossingTally TallyOf(List<string> lines)
    {
        var tally = new CrossingTally();
        foreach (var line in lines) tally.Add(line);
        return tally;
    }
}
