using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// The wiki's own example of a page whose controller stays with each side (Server Integration, "An object each side makes
/// stays with it"): the name its prefetch loads crosses, and each side gives it to its own form (#2771). The server builds
/// the page once before the prefetch, so the form takes its field only when there is a name.
/// </summary>
[Page("/profile")]
public sealed class ProfilePage : StatefulComponent, IServerPrefetch
{
    private readonly FormController _form = new();
    private Navigator? _navigator;
    private string? _name;

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _name = "Ada";
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context)
    {
        _navigator = Navigator.Of(context);
        if (_name is not null && _form.Fields.Count == 0) _form.Add("name", _name);
        return Column(children: [
            new FormInput(_form, "name", "Name"),
            Button("Home", onPressed: () => _navigator.Go("/")),
        ]);
    }
}
