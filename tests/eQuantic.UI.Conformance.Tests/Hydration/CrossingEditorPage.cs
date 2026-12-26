using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;
using eQuantic.UI.Code;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A page that prefetches and holds a code editor (#2922).</summary>
[Page("/crossing-editor")]
public sealed class CrossingEditorPage : StatefulComponent, IServerPrefetch
{
    private readonly CodeEditorController _editor = new("one\ntwo");
    private string _team = "";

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
        page.Add(new Text($"lines {_editor.Document.LineCount} {_editor.Caret.Line}", TypeRole.BodyM));
        return page;
    }
}
