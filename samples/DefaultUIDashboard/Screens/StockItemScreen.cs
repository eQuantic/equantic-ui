using eQuantic.UI.Primitives;

namespace eQuantic.Console;

/// <summary>One item of the stock, with nothing of its own: what the reader sees of it is the layout's <see cref="StockBar"/>.</summary>
[Page("/stock/{item}", Title = "Stock — eQuantic Console")]
public sealed class StockItemScreen : StatelessComponent
{
    public override VisualNode Build(ComponentContext context) =>
        Row(gap: Space.S4, children: [
            Link("/stock/bolts", Text("Bolts", TypeRole.Label, context.Theme.TextPrimary)),
            Link("/stock/nuts", Text("Nuts", TypeRole.Label, context.Theme.TextPrimary)),
        ]);
}
