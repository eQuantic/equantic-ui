using eQuantic.UI.Primitives;

namespace eQuantic.Console;

/// <summary>
/// What is left to pick, a list the server loads and the reader crosses off. Put away and taken out again, it is
/// what the server loaded once more, and not what the one before it left (#2943).
/// </summary>
public sealed class PickList : StatefulComponent, IServerPrefetch
{
    private List<string> _items = [];

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _items = ["Bolts", "Nuts", "Washers"];
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context) =>
        Row(gap: Space.S3, cross: CrossAlign.Center, children: [
            Text($"Left to pick: {string.Join(", ", _items)}", TypeRole.BodyM, context.Theme.TextPrimary),
            Button("Cross off the first", onPressed: () => SetState(() =>
            {
                if (_items.Count > 0) _items.RemoveAt(0);
            })),
        ]);
}
