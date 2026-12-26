using eQuantic.UI.Primitives;
using SharedLibrary.Common;

namespace SharedLibrary.Web.Live;

/// <summary>The stock, which a base of the library loads into a field this reads.</summary>
public sealed class StockLine : LiveStock
{
    public override VisualNode Build(ComponentContext context) =>
        Text($"{InStock + 1} after the next delivery", TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
}
