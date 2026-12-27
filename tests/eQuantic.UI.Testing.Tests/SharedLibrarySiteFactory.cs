extern alias SharedLibrarySite;

using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace eQuantic.UI.Testing.Tests;

/// <summary>The sample app over class libraries (<c>samples/SharedLibrary</c>), served by Kestrel from its first request, as
/// HydrationAssert needs.</summary>
public sealed class SharedLibrarySiteFactory : WebApplicationFactory<SharedLibrarySite::Program>
{
    public SharedLibrarySiteFactory() => UseKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, 0));
}
