namespace eQuantic.UI.Server;

/// <summary>
/// What the app's responses leave compressed (#2333). The app writes nothing for the default, and states here only what
/// the SDK cannot know.
/// <para>
/// What every visitor receives alike (scripts, styles, SVG, wasm) is always compressed. What answers one visitor (a
/// page's HTML, a JSON answer, XML, plain text) is compressed when its request carries no credential the browser attaches
/// on its own: no <c>Authorization</c> header, no client certificate, no signed-in user, and no cookie but the ones known
/// to hold no secret. Such a request is one an attacker could send from their own machine and read the answer of, so the
/// answer's length reveals nothing they could not read directly, which is what BREACH needs: a compressed answer that
/// holds a visitor's secret beside text the attacker chose, sent from the visitor's browser with the visitor's
/// credentials. An answer to a request that carries a credential is never compressed.
/// </para>
/// <para>
/// The cookies known to hold no secret are the SDK's own (the theme, the density, the consent, the shell's stylesheet,
/// the culture <c>CultureSwitcher</c> writes, and ASP.NET's own consent cookie) and the ones its integrations declare
/// (<c>UseGtm</c> declares Google Analytics'). Any other cookie is read as a credential, so a visitor who carries an
/// unknown one gets every answer uncompressed, as before.
/// </para>
/// </summary>
public sealed class CompressionBuilder
{
    /// <summary>
    /// The cookies ASP.NET Core and the SDK keep a credential in, which no declaration may reach: every
    /// <c>.AspNetCore.</c> cookie but the culture's (authentication, its chunks, session, antiforgery, Identity, the
    /// external sign-in's correlation and nonce, TempData), and the visitor's uploads.
    /// </summary>
    private static readonly CookiePattern[] CredentialCookies =
    [
        new(".AspNetCore.*"),
        new(UploadOwner.Cookie),
    ];

    /// <summary>The fewest characters a family names before its <c>*</c>: <c>"_hj*"</c> is a vendor's, <c>"_*"</c> is everyone's.</summary>
    private const int MinimumStem = 3;

    /// <summary>The prefixes browsers give a cookie's name a meaning by, which say nothing of whose the cookie is.</summary>
    private static readonly string[] BroadPrefixes = ["__Host-", "__Secure-"];

    /// <summary>The one <c>.AspNetCore.</c> cookie that holds no secret: the culture <c>CultureSwitcher</c> writes.</summary>
    internal const string CultureCookie = ".AspNetCore.Culture";

    /// <summary>Made by <see cref="UIOptions"/> alone: an app reaches it through <see cref="UIOptions.ConfigureCompression"/>.</summary>
    internal CompressionBuilder()
    {
    }

    private readonly List<CookiePattern> _allowedCookies = new();

    internal IReadOnlyList<CookiePattern> AllowedCookies => _allowedCookies;

    /// <summary>Whether an answer to an anonymous request is compressed; <see cref="AssetsOnly"/> turns it off.</summary>
    internal bool CompressesAnswers { get; private set; } = true;

    /// <summary>
    /// Declares cookies that hold no secret of the visitor's: an analytics id, an A/B test's variant, a preference.
    /// A request that carries only these, and the ones the SDK already knows, is still anonymous, so its answer leaves
    /// compressed. A name that ends in <c>*</c> covers every cookie that starts with what comes before it
    /// (<c>"_hj*"</c>).
    /// <para>
    /// Declare only a cookie that no answer depends on in a way the visitor would keep from someone else: a cookie
    /// declared here that does is the secret BREACH reads. A name that covers a cookie ASP.NET Core keeps a credential
    /// in (authentication, session, antiforgery) is refused, and so is a family as broad as <c>*</c>: one with fewer
    /// than three characters before its <c>*</c>, or no more than a <c>__Host-</c> or <c>__Secure-</c> prefix.
    /// </para>
    /// </summary>
    public CompressionBuilder AllowCookies(params string[] names)
    {
        ArgumentNullException.ThrowIfNull(names);
        foreach (var name in names)
        {
            var cookie = Validate(name);
            if (!_allowedCookies.Contains(cookie)) _allowedCookies.Add(cookie);
        }
        return this;
    }

    /// <summary>
    /// Compresses only what every visitor receives alike, and no answer, whatever its request carries: the behaviour
    /// before 0.3.0-preview.2. For an app whose answers vary by where the request comes from rather than by a
    /// credential, such as an intranet that admits by the visitor's network address, which no request header shows.
    /// </summary>
    public CompressionBuilder AssetsOnly()
    {
        CompressesAnswers = false;
        return this;
    }

    private static CookiePattern Validate(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("A cookie's name cannot be empty.", nameof(name));
        if (name.Any(c => char.IsWhiteSpace(c) || char.IsControl(c) || c is ';' or ',' or '=' or '"'))
            throw new ArgumentException($"'{name}' is not a cookie's name.", nameof(name));
        var star = name.IndexOf('*');
        if (star >= 0 && star != name.Length - 1)
            throw new ArgumentException(
                $"'{name}' has a '*' before its end: a name covers the cookies that start with what comes before a "
                + "final '*', and nothing else.", nameof(name));
        if (name == "*")
            throw new ArgumentException(
                "'*' would cover every cookie, a signed-in visitor's included, and compress the answers that hold "
                + "their secrets: name the cookies that hold none.", nameof(name));
        // A family as broad as "_*", "__Host-*" or "s*" covers the session cookies of every other stack on the site
        // ("_app_session", "__Host-session", "__Secure-next-auth.session-token") as surely as "*" does.
        var stem = star >= 0 ? name[..^1] : null;
        // The prefix says nothing of whose the cookie is, so what follows it is the stem that counts.
        var owned = stem is null ? null
            : BroadPrefixes.FirstOrDefault(prefix => stem.StartsWith(prefix, StringComparison.Ordinal)) is { } prefix
                ? stem[prefix.Length..]
                : stem;
        if (stem is not null
            && (owned!.Length < MinimumStem
                || BroadPrefixes.Any(prefix => prefix.StartsWith(stem, StringComparison.Ordinal))))
            throw new ArgumentException(
                $"'{name}' is a family as broad as '*': it covers other stacks' session cookies (\"__Host-session\", "
                + $"\"_app_session\"). Give a family at least {MinimumStem} characters before its '*', past any "
                + "__Host- or __Secure- prefix.", nameof(name));
        var cookie = new CookiePattern(name);
        if (name != CultureCookie && CredentialCookies.FirstOrDefault(cookie.Overlaps) is { Text: not null } credential)
            throw new ArgumentException(
                $"'{name}' covers {credential}, where ASP.NET Core or the SDK keeps a credential: an answer to a request "
                + "that carries one may hold the visitor's secrets, so it is never compressed.", nameof(name));
        return cookie;
    }
}
