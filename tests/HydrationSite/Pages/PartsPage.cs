using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// A page with links to its own parts, and what a reader leaves in it before pressing one: a count and what they typed
/// (#3145). Its prefetch says how many times the server was asked for it.
/// </summary>
[Page("/parts")]
public sealed class PartsPage : StatefulComponent, IServerPrefetch
{
    private static int _asked;

    private int _visit;
    private int _count;
    private string _name = "";

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _visit = Interlocked.Increment(ref _asked);
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context) => Column(gap: Space.S4, children: [
        Text($"Visit {_visit}"),
        Text($"Count {_count}"),
        TextInput(_name, name => SetState(() => _name = name), "Name"),
        Button("Add one", onPressed: () => SetState(() => _count++)),
        Gap(500),
        Link("#far", Text("To the far part")),
        Button("Take me there", onPressed: () => Navigator.Of(context).Go("#far")),
        Button("Take me there with nothing asked", onPressed: () => Navigator.Of(context).Go("/parts?#far")),
        Link("/parts?from=5#far", Text("Another visit, at the far part")),
        Link("/parts/opened", Text("A page that opens at a part")),
        Gap(1400),
        new Text("The far part", TypeRole.Heading) { Bookmark = "far" },
        Button("After the far part"),
        Link("#top", Text("Back to the top")),
        Gap(1400),
    ]);
}
