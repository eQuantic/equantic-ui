using eQuantic.UI.Native.Hosting;

/// <summary>
/// What <c>check-ios-launch.sh</c> has the Wallet declare beside its own <c>Program.cs</c>, for the lists its
/// <c>Info.plist</c> fills too (#2658). The SDK reads the calls as it reads the sample's, off the code, so nothing calls
/// this.
/// </summary>
public partial class Program
{
    private static void DeclareTheListsTheCheckReads(PhotonApplicationBuilder builder)
    {
        builder.Bundle.UrlScheme("eq-wallet");
        builder.Workspace.OpensMail().OpensPhone();
        builder.Capabilities.UseNetworkStatus();
    }
}
