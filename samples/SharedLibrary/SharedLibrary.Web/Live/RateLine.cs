using eQuantic.UI.Primitives;
using SharedLibrary.Common;

namespace SharedLibrary.Web.Live;

/// <summary>The rate, which a base of the library loads and keeps to itself.</summary>
public sealed class RateLine : LiveRate
{
    public override VisualNode Build(ComponentContext context) =>
        Text(Rate, TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
}
