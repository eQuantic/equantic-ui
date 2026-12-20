using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;

namespace eQuantic.UI.Server;

/// <summary>
/// What a browser attaches to a request on its own, whoever made the page that sent it: the cookies of the app's site,
/// the credentials of HTTP authentication (<c>Authorization</c>: Basic, Digest, Negotiate) and a client certificate
/// (#2333). Another site's page can make a visitor's browser send the app a request of its choosing, and these are all
/// that request carries that the other site could not send from its own machine. A request that carries none of them
/// is anonymous: anyone could send it, and read what it answers.
/// <para>
/// A cookie that holds no secret does not make a request the visitor's: the SDK's own preferences, the ones its
/// integrations declare, and the ones the app declares (<see cref="CompressionBuilder.AllowCookies"/>). Every other
/// cookie is read as a credential, since nothing in the request says what it holds.
/// </para>
/// </summary>
internal sealed class AmbientCredentials
{
    private readonly CookiePattern[] _cookiesWithoutSecrets;

    public AmbientCredentials(UIOptions options, CookiePolicyOptions? cookiePolicy)
    {
        var own = new List<CookiePattern>
        {
            new(DensityCookie.Name),
            new(ConsentCookie.Name),
            new(ConsentCookie.SecureName),
            new(ShellResources.CookieName),
            new(CompressionBuilder.CultureCookie),
        };
        if (options.ThemeCookie is { } theme) own.Add(new CookiePattern(theme.Name));
        // ASP.NET Core's own consent cookie (UseCookiePolicy) holds "yes", by the name the app configured.
        if (cookiePolicy?.ConsentCookie.Name is { Length: > 0 } consent) own.Add(new CookiePattern(consent));
        _cookiesWithoutSecrets = [.. own, .. options.Compression.AllowedCookies];
        CompressesAnswers = options.Compression.CompressesAnswers;
    }

    /// <summary>Whether an answer to an anonymous request is compressed, which <see cref="CompressionBuilder.AssetsOnly"/> turns off.</summary>
    public bool CompressesAnswers { get; }

    /// <summary>Whether <paramref name="context"/>'s request carries anything that makes its answer the visitor's.</summary>
    public bool CarriedBy(HttpContext context)
    {
        if (context.Request.Headers.ContainsKey(HeaderNames.Authorization)) return true;
        if (context.Connection.ClientCertificate is not null) return true;
        // An identity the app's authentication read from anything else the request carries.
        if (context.User.Identities.Any(identity => identity.IsAuthenticated)) return true;
        foreach (var name in context.Request.Cookies.Keys)
            if (!_cookiesWithoutSecrets.Any(cookie => cookie.Covers(name))) return true;
        return false;
    }
}
