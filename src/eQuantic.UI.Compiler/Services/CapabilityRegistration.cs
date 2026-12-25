using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.Services;

/// <summary>One registration the app wrote for a capability of the SDK's (<c>IAppStorage</c>, <c>IConsent</c>), as
/// <see cref="CapabilityRegistrations"/> decides by it (#2967).</summary>
/// <param name="Registration">The registration as any other is read: the browser can build its class, or not.</param>
/// <param name="HandsOut">The class the container hands out, where the registration says which: the one it names, or the one
/// its instance or its factory builds. Null where its code says no more than an interface.</param>
/// <param name="Turn">Whether it runs before the SDK registers its own answer.</param>
internal sealed record CapabilityRegistration(ServiceRegistration Registration, INamedTypeSymbol? HandsOut, RegistrationTurn Turn);
