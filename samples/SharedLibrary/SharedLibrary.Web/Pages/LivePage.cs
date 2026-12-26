using eQuantic.UI.Primitives;
using SharedLibrary.Common;

namespace SharedLibrary.Web.Pages;

/// <summary>
/// What a base class loads on the server is in the browser too, wherever the base is declared: a base of this app beside
/// three of the library, each keeping what it loads another way, and this page, which stands on one of them itself.
/// </summary>
[Page("/live", Title = "Live")]
public sealed class LivePage : LiveRate
{
    public override VisualNode Build(ComponentContext context) =>
        Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Background = context.Theme.Background,
            Padding = EdgeInsets.All(Space.S6),
        },
        Column(gap: Space.S3, children: [
            Text(Rate, TypeRole.Heading, context.Theme.TextPrimary, maxLines: 1),
            GreetingLine(),
            RateLine(),
            StockLine(),
            OrderLine(),
        ]));
}
