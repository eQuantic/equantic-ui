using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// A page that keeps the editor it builds from the file its prefetch loads (#3117), which is how an app reaches the live
/// controller: the file is in the page the server writes, and in the browser's.
/// </summary>
[Page("/open-file")]
public sealed class OpenFilePage : StatefulComponent, IServerPrefetch
{
    private string _text = "";
    private CodeEditor? _editor;

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _text = "harbour\nlighthouse";
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context) => _editor ??= new CodeEditor(_text);
}
