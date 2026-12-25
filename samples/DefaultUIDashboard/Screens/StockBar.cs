using eQuantic.UI.Primitives;

namespace eQuantic.Console;

/// <summary>
/// The item the reader is on, which the layout draws over each page of <see cref="StockItemScreen"/> and the server
/// reads the shelf of. A navigation moves the address before it brings the next page's data, so a layout that builds
/// in between makes the next item's bar while the browser still holds the last one's (#2770).
/// </summary>
public sealed class StockBar(string item) : StatefulComponent, IServerPrefetch
{
    private string _shelf = "not read yet";

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _shelf = item switch { "bolts" => "4", "nuts" => "7", _ => "unknown" };
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context) =>
        Text($"{item}, shelf {_shelf}", TypeRole.Title, context.Theme.TextPrimary);
}
