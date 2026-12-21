using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace eQuantic.UI.Server;

/// <summary>
/// ASP.NET Core's response compression, with the one decision it leaves to the app: whether a response that answers one
/// visitor may be compressed (#2333). ASP.NET decides by the response's media type alone, and leaves compression over
/// HTTPS off by default because of BREACH: a compressed answer that holds a secret beside text another site chose, sent
/// from the visitor's browser, gives the secret away through its length.
/// <para>
/// What every visitor receives alike (<see cref="SharedAssets"/>) is compressed as ASP.NET decides. An answer
/// (<see cref="Answers"/>, and any other type the options name) is compressed only when its request is anonymous
/// (<see cref="AmbientCredentials"/>): then the answer is what anyone would be sent, and its length reveals nothing they
/// could not read. The answers are admitted here, never through <see cref="ResponseCompressionOptions.MimeTypes"/>, which
/// lists the assets alone: a provider that is not this one, the app's own or ASP.NET's registered where <c>AddUI</c>
/// cannot replace it, decides by that list, and so never compresses an answer. An app that widens the list after
/// <c>AddUI</c> widens what an anonymous request is compressed in, and never what a visitor's is.
/// </para>
/// <para>
/// The decision reads the request, never its scheme: behind a proxy that ends TLS the request reads <c>http</c> while
/// the visitor's connection is HTTPS, which is the connection BREACH reads.
/// </para>
/// </summary>
internal sealed class AnonymousAnswerCompression(IServiceProvider services, IOptions<ResponseCompressionOptions> options)
    : ResponseCompressionProvider(services, options)
{
    /// <summary>What every visitor receives alike: the runtime, the modules, the styles, the pictures and wasm.</summary>
    internal static readonly string[] SharedAssets =
        ["application/javascript", "text/javascript", "text/css", "image/svg+xml", "application/wasm"];

    /// <summary>What answers one visitor, and is compressed only for an anonymous request: ASP.NET's own text types.</summary>
    internal static readonly string[] Answers =
        ["text/html", "application/json", "text/json", "application/xml", "text/xml", "text/plain"];

    private readonly AmbientCredentials _credentials = services.GetRequiredService<AmbientCredentials>();
    private readonly bool _enableForHttps = options.Value.EnableForHttps;
    private readonly HashSet<string> _excluded = new(options.Value.ExcludedMimeTypes ?? [], StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc />
    public override bool ShouldCompressResponse(HttpContext context)
    {
        var mediaType = MediaType(context.Response.ContentType);
        var isShared = mediaType is not null && SharedAssets.Contains(mediaType, StringComparer.OrdinalIgnoreCase);
        if (isShared) return base.ShouldCompressResponse(context);
        if (!_credentials.CompressesAnswers || _credentials.CarriedBy(context)) return false;
        // ASP.NET's decision for a type the options name; for an answer they leave out, the same checks but the type's.
        return base.ShouldCompressResponse(context)
            || (mediaType is not null && Answers.Contains(mediaType, StringComparer.OrdinalIgnoreCase)
                && NothingButTheTypeRefuses(context, mediaType));
    }

    /// <summary>What ASP.NET's own decision checks besides the media type, for an answer its list leaves out.</summary>
    private bool NothingButTheTypeRefuses(HttpContext context, string mediaType)
    {
        var httpsMode = context.Features.Get<IHttpsCompressionFeature>()?.Mode ?? HttpsCompressionMode.Default;
        if (context.Request.IsHttps
            && (httpsMode == HttpsCompressionMode.DoNotCompress
                || !(_enableForHttps || httpsMode == HttpsCompressionMode.Compress)))
            return false;
        var headers = context.Response.Headers;
        return !headers.ContainsKey(HeaderNames.ContentRange)
            && !headers.ContainsKey(HeaderNames.ContentEncoding)
            && !_excluded.Contains(mediaType);
    }

    private static string? MediaType(string? contentType)
    {
        if (string.IsNullOrEmpty(contentType)) return null;
        var separator = contentType.IndexOf(';');
        return (separator >= 0 ? contentType[..separator] : contentType).Trim();
    }
}
