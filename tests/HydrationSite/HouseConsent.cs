using eQuantic.UI.Primitives;

namespace HydrationSite;

/// <summary>
/// The site's own answer to the consent question: it sets no cookie that asks for one, so the answer is no until somebody
/// says otherwise (#2967). The browser's own class says "unknown" to the same visitor, and draws the banner the server did
/// not, so a page that hydrates as it was drawn is one this class answered on both sides.
/// </summary>
public sealed class HouseConsent : IConsent
{
    public ConsentState State { get; private set; } = ConsentState.Denied;

    public void Grant() => State = ConsentState.Granted;

    public void Deny() => State = ConsentState.Denied;
}
