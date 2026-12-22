using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace eQuantic.UI.Testing.Tests;

/// <summary>The same site under a theme the runtime does not carry (<c>HydrationSite.TintedTheme</c>), whose data a page
/// links as a script (#2283).</summary>
public sealed class TintedHydrationSiteFactory : WebApplicationFactory<Program>
{
    public TintedHydrationSiteFactory() => UseKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, 0));

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseSetting("HydrationSite:Theme", "tinted");
}
