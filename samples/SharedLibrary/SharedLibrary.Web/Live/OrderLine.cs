using eQuantic.UI.Primitives;
using SharedLibrary.Common;
using SharedLibrary.Domain;

namespace SharedLibrary.Web.Live;

/// <summary>The last order, which a base of the library loads into a property only it sets.</summary>
public sealed class OrderLine : LiveOrder
{
    public override VisualNode Build(ComponentContext context) =>
        Text($"Last order: {Last?.Plus(new Money(0.25m, "EUR")).Display ?? "none"}", TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
}
