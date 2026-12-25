using eQuantic.UI.Primitives;

namespace eQuantic.Console;

/// <summary>
/// One item of <see cref="StockList"/>, which counts its stock on the server. The browser cannot count it
/// again, so a row that showed another row's count, or none, lost what the server loaded for it (#2677).
/// </summary>
public sealed class StockRow(string item, bool picked = false) : StatelessComponent, IServerPrefetch
{
    private int _inStock;

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _inStock = item switch { "Bolts" => 120, "Nuts" => 80, "Washers" => 45, _ => -1 };
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context) =>
        Text($"{item}: {_inStock} in stock{(picked ? ", picked" : "")}", TypeRole.BodyM, context.Theme.TextPrimary);
}
