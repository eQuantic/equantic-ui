using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>A page that draws the SDK's banner, which asks for the consent by itself, and names no service of its own
/// (#2967): with the site's <see cref="HouseConsent"/> it draws nothing.</summary>
[Page("/consent/drawn")]
public sealed class ConsentDrawnPage : StatelessComponent
{
    public override VisualNode Build(ComponentContext context) =>
        Column(gap: Space.S3, children:
        [
            Text("The banner's page"),
            CookieConsent(),
            Link("/consent/asked", Text("The answer")),
        ]);
}
