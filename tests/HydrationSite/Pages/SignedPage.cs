using eQuantic.UI.Primitives;
using HydrationSite.Library;

namespace HydrationSite.Pages;

/// <summary>
/// What a project that leaves nullable types off answers (#3321): a null text of it shows nothing on the server, and showed
/// <c>null</c> in the browser, in a line the library writes and in one the page does.
/// </summary>
[Page("/signed")]
public sealed class SignedPage : StatelessComponent
{
    public override VisualNode Build(ComponentContext context) => Column(gap: Space.S2, children: [
        Text("Signed " + Signature.Line("tea"), TypeRole.BodyM),
        Text("Signed " + Signature.Line("bill"), TypeRole.BodyM),
        Text("Left by " + Signature.Of("bill") + $"[{Signature.Of("bill")}].", TypeRole.BodyM),
    ]);
}
