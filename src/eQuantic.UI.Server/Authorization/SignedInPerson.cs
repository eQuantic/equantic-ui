using System.Security.Claims;

namespace eQuantic.UI.Server;

/// <summary>Who is signed in, as what the server keeps for a person is kept beside.</summary>
internal static class SignedInPerson
{
    /// <summary>The identifier the person's sign-in gives (<see cref="ClaimTypes.NameIdentifier"/>, else <c>sub</c>), or null when
    /// nobody is signed in.</summary>
    public static string? IdOf(ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true
        && (user.FindFirst(ClaimTypes.NameIdentifier) ?? user.FindFirst("sub"))?.Value is { Length: > 0 } id
            ? id
            : null;
}
