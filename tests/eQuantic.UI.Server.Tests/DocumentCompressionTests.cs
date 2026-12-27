using System.IO.Compression;
using System.Net.Http.Headers;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// A document that leaves compressed leaves in Brotli smaller than in gzip, on every route of the dashboard sample (#2333).
/// ASP.NET writes a response to its compression in pieces of about 4 KB, and Brotli at its fastest quality compresses each
/// piece nearly afresh: measured on the benchmark's documents, <c>/</c> left in 21,147 bytes of Brotli against 15,759 of
/// gzip, and <c>/grid</c> in 209,987 against 99,606, so every browser, which takes Brotli first, was sent the larger.
/// A generated page does not show it; a real document, whose class names and state repeat far apart, does.
/// </summary>
public class DocumentCompressionTests(DashboardSite site) : IClassFixture<DashboardSite>
{
    private async Task<(byte[] Body, string? Encoding)> Get(string route, string? encoding)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, route);
        if (encoding is not null) request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue(encoding));
        var response = await site.CreateClient().SendAsync(request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadAsByteArrayAsync(), response.Content.Headers.ContentEncoding.SingleOrDefault());
    }

    private static byte[] Decoded(byte[] body, string encoding)
    {
        using Stream reader = encoding == "br"
            ? new BrotliStream(new MemoryStream(body), CompressionMode.Decompress)
            : new GZipStream(new MemoryStream(body), CompressionMode.Decompress);
        using var decoded = new MemoryStream();
        reader.CopyTo(decoded);
        return decoded.ToArray();
    }

    [Fact]
    public async Task EveryDocument_LeavesSmallerInBrotliThanInGzip()
    {
        DashboardSite.Routes.Should().NotBeEmpty();
        var larger = new List<string>();
        foreach (var route in DashboardSite.Routes)
        {
            var plain = await Get(route, null);
            var brotli = await Get(route, "br");
            var gzip = await Get(route, "gzip");

            plain.Encoding.Should().BeNull();
            brotli.Encoding.Should().Be("br", $"{route} answers an anonymous request");
            gzip.Encoding.Should().Be("gzip");
            Decoded(brotli.Body, "br").Length.Should().Be(plain.Body.Length, $"{route} decodes to its document");
            Decoded(gzip.Body, "gzip").Length.Should().Be(plain.Body.Length, $"{route} decodes to its document");
            if (brotli.Body.Length >= gzip.Body.Length)
                larger.Add($"{route}: {plain.Body.Length:N0} bytes, {brotli.Body.Length:N0} in Brotli, {gzip.Body.Length:N0} in gzip");
        }

        string.Join("\n", larger).Should().BeEmpty("a browser that accepts Brotli is sent Brotli");
    }
}
