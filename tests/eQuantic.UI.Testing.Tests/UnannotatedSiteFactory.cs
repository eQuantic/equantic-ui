extern alias UnannotatedSite;

using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace eQuantic.UI.Testing.Tests;

/// <summary>The site over a class library whose project leaves nullable types off (<c>tests/UnannotatedSite</c>), served by Kestrel
/// from its first request, as HydrationAssert needs.</summary>
public sealed class UnannotatedSiteFactory : WebApplicationFactory<UnannotatedSite::Program>
{
    public UnannotatedSiteFactory() => UseKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, 0));
}
