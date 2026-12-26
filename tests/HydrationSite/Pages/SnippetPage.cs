using eQuantic.UI.Code;
using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// A page that keeps a code editor's controller beside what its prefetch loads (#2922): once mounted it types into it,
/// which needs its document, its selection and its history.
/// </summary>
[Page("/snippet")]
public sealed class SnippetPage : StatefulComponent, IServerPrefetch
{
    private readonly CodeEditorController _code = new("one\ntwo");
    private string _team = "";

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _team = "Core";
        return Task.CompletedTask;
    }

    protected override void OnMount()
    {
        _code.HandleText("zero ");
        if (_code.Document.Line(0) != "zero one" || _code.Caret.Column != 5)
            throw new InvalidOperationException($"The page's editor holds '{_code.Document.Line(0)}' with its caret at {_code.Caret.Column}.");
    }

    public override VisualNode Build(ComponentContext context) => Column(children: [
        Text(_team, TypeRole.Heading),
        CodeSurface(Text($"{_code.Document.LineCount} lines"), _code, onChanged: () => SetState(() => { }), label: "Snippet"),
    ]);
}
