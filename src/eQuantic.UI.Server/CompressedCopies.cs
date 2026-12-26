using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;

namespace eQuantic.UI.Server;

/// <summary>
/// A file every visitor receives alike, answered from a copy that was compressed once (#2338): which of the encodings it is
/// kept in the request takes, and the headers that say so. A response that already says its encoding is left alone by
/// ASP.NET's response compression, so nothing compresses it again.
/// </summary>
internal static class CompressedCopies
{
    /// <summary>Brotli, as <c>Accept-Encoding</c> names it.</summary>
    public const string Brotli = "br";

    /// <summary>Gzip, as <c>Accept-Encoding</c> names it.</summary>
    public const string Gzip = "gzip";

    /// <summary>
    /// The encoding of <paramref name="kept"/> the request prefers, the first of them where it prefers none, or null when it
    /// takes none of them or prefers the file as it is. The choice ASP.NET's own compression makes of its providers.
    /// </summary>
    public static string? Preferred(HttpRequest request, IReadOnlyList<string> kept)
    {
        if (kept.Count == 0) return null;
        var accepted = request.GetTypedHeaders().AcceptEncoding;
        string? preferred = null;
        var best = 0d;
        foreach (var encoding in kept)
        {
            var quality = Quality(accepted, encoding) ?? Quality(accepted, "*") ?? 0;
            if (quality <= best) continue;
            best = quality;
            preferred = encoding;
        }
        return Quality(accepted, "identity") > best ? null : preferred;
    }

    /// <summary>
    /// Says which encoding a file kept in several of them is answered in, <c>null</c> being the file as it is, and that the
    /// answer depends on what the request takes: a cache between the server and the browser keeps one per encoding.
    /// </summary>
    public static void Describe(HttpResponse response, string? encoding)
    {
        response.Headers.Append(HeaderNames.Vary, HeaderNames.AcceptEncoding);
        if (encoding is not null) response.Headers.ContentEncoding = encoding;
    }

    private static double? Quality(IList<StringWithQualityHeaderValue> accepted, string encoding)
    {
        foreach (var value in accepted)
            if (StringSegment.Equals(value.Value, encoding, StringComparison.OrdinalIgnoreCase)) return value.Quality ?? 1;
        return null;
    }
}
