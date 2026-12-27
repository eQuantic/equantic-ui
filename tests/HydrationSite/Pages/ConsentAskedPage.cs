using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>A page that asks for the consent itself, which the site's <see cref="HouseConsent"/> answers (#2967).</summary>
[Page("/consent/asked")]
public sealed class ConsentAskedPage(IConsent consent) : StatelessComponent
{
    public override VisualNode Build(ComponentContext context) =>
        Column(gap: Space.S3, children:
        [
            Text($"Consent: {consent.State}"),
            Link("/consent/drawn", Text("The banner")),
        ]);
}
