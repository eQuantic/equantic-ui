using eQuantic.UI.Primitives;

namespace eQuantic.Console;

/// <summary>
/// The crate of a <see cref="PackingBench"/>, which loads where it goes on the server and packs into the list its
/// page handed it: the page's own list, before the page hydrates and after it (#2942).
/// </summary>
public sealed class Crate(List<string> packed, Action onPacked) : StatefulComponent, IServerPrefetch
{
    private string _destination = "nowhere";

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _destination = "Lisbon";
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context) =>
        Row(gap: Space.S3, cross: CrossAlign.Center, children: [
            Text($"A crate to {_destination}: {string.Join(", ", packed)}", TypeRole.BodyM, context.Theme.TextPrimary),
            Button("Pack nuts", onPressed: () =>
            {
                packed.Add("Nuts");
                onPacked();
            }),
        ]);
}
