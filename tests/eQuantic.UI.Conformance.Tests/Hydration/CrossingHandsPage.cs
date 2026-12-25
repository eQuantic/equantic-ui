using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Code;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>
/// A page that keeps what is no data beside what it loads: the navigator its context hands out, an editor's controller,
/// a form's, and a node of its tree. Each crossed as the public properties the serializer writes: the page did not start
/// for the navigator, and drew with an editor that had no document (#2771).
/// </summary>
[Page("/crossing-hands")]
public sealed class CrossingHandsPage : StatefulComponent, IServerPrefetch
{
    private readonly CodeEditorController _editor = new("one\ntwo");
    private readonly FormController _form = new();
    private readonly VisualNode _mark = new Text("mark", TypeRole.BodyM);
    private Navigator? _navigator;
    private string _loaded = "";

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _loaded = "loaded";
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context)
    {
        _navigator ??= Navigator.Of(context);
        _editor.SelectAll();
        var page = new Column();
        page.Add(new Text($"data {_loaded}", TypeRole.BodyM));
        page.Add(new Text($"editor {_editor.Document.LineCount} {_editor.CopyText().Length}", TypeRole.BodyM));
        page.Add(new Text($"form {_form.Valid} {_form.Fields.Count}", TypeRole.BodyM));
        page.Add(new Text($"navigator {(_navigator.Location.Length > 0 ? "held" : "lost")}", TypeRole.BodyM));
        page.Add(_mark);
        return page;
    }
}
