using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// What an app serves is compressed, and the developer writes nothing for it (#1002). <c>AddUI</c> registered
/// the providers and nothing applied them: measured on the blank template published in Release,
/// <c>/_equantic/runtime.js</c> came back at 939,966 bytes with <c>Accept-Encoding: br</c>.
/// </summary>
public class ResponseCompressionTests
{
    private static async Task<(WebApplication App, HttpClient Client, string Module)> StartAppAsync()
    {
        var webRoot = Directory.CreateTempSubdirectory("eq-compression-").FullName;
        var modules = Directory.CreateDirectory(Path.Combine(webRoot, "_equantic")).FullName;
        var module = string.Concat(Enumerable.Repeat("export const page = 'home';\n", 400));
        File.WriteAllText(Path.Combine(modules, "HomePage.js"), module);
        File.WriteAllText(Path.Combine(webRoot, "answer.json"), "[" + string.Join(",", Enumerable.Repeat("\"secret\"", 400)) + "]");
        File.WriteAllText(Path.Combine(webRoot, "page.html"), "<p>" + string.Concat(Enumerable.Repeat("secret ", 400)) + "</p>");

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { WebRootPath = webRoot });
        builder.WebHost.UseTestServer();
        builder.Services.AddUI();
        var app = builder.Build();
        app.UseStaticFiles();
        app.MapUI();
        await app.StartAsync();
        return (app, app.GetTestClient(), module);
    }

    private static async Task<HttpResponseMessage> Get(HttpClient client, string path, string? encoding)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (encoding is not null) request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue(encoding));
        return await client.SendAsync(request);
    }

    private static async Task<byte[]> Decoded(HttpResponseMessage response, string encoding)
    {
        using var encoded = await response.Content.ReadAsStreamAsync();
        using Stream reader = encoding == "br"
            ? new BrotliStream(encoded, CompressionMode.Decompress)
            : new GZipStream(encoded, CompressionMode.Decompress);
        using var decoded = new MemoryStream();
        await reader.CopyToAsync(decoded);
        return decoded.ToArray();
    }

    [Theory]
    [InlineData("br")]
    [InlineData("gzip")]
    public async Task TheRuntime_IsCompressed_AndDecompressesToTheSameBytes(string encoding)
    {
        var (app, client, _) = await StartAppAsync();
        await using var _1 = app;

        var plain = await (await Get(client, new ServedRuntime().Url(), null)).Content.ReadAsByteArrayAsync();
        var response = await Get(client, new ServedRuntime().Url(), encoding);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentEncoding.Should().Equal(encoding);
        var decoded = await Decoded(response, encoding);
        decoded.Should().Equal(plain);
        plain.Length.Should().BeGreaterThan(1000, "the served runtime is no stub");
    }

    [Theory]
    [InlineData("br")]
    [InlineData("gzip")]
    public async Task AModule_IsCompressed(string encoding)
    {
        var (app, client, module) = await StartAppAsync();
        await using var _1 = app;

        var response = await Get(client, "/_equantic/HomePage.js", encoding);

        response.Content.Headers.ContentEncoding.Should().Equal(encoding);
        System.Text.Encoding.UTF8.GetString(await Decoded(response, encoding)).Should().Be(module);
    }

    [Fact]
    public async Task ABrowserThatAsksForNoEncoding_GetsThePlainFile()
    {
        var (app, client, module) = await StartAppAsync();
        await using var _1 = app;

        var response = await Get(client, "/_equantic/HomePage.js", null);

        response.Content.Headers.ContentEncoding.Should().BeEmpty();
        (await response.Content.ReadAsStringAsync()).Should().Be(module);
    }

    /// <summary>
    /// What answers one user is compressed only for a request that carries no credential (#2333). A page's HTML and a
    /// JSON answer may hold a secret beside text the request put there, which compressed over HTTPS is the shape BREACH
    /// reads through the response's length (found by the review of #1002), and the secret is there only when the request
    /// carries what makes the answer the visitor's. <see cref="AnonymousCompressionTests"/> holds the rule on pages and
    /// actions.
    /// </summary>
    [Theory]
    [InlineData("/page.html")]
    [InlineData("/answer.json")]
    public async Task WhatAnswersOneUser_IsCompressedOnlyForARequestWithoutACredential(string path)
    {
        var (app, client, _) = await StartAppAsync();
        await using var _1 = app;

        var anonymous = await Get(client, path, "br");
        var visitors = new HttpRequestMessage(HttpMethod.Get, path);
        visitors.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue("br"));
        visitors.Headers.TryAddWithoutValidation("Cookie", "session=abc");
        var visitor = await client.SendAsync(visitors);

        anonymous.StatusCode.Should().Be(HttpStatusCode.OK);
        anonymous.Content.Headers.ContentEncoding.Should().Equal("br");
        visitor.StatusCode.Should().Be(HttpStatusCode.OK);
        visitor.Content.Headers.ContentEncoding.Should().BeEmpty();
    }
}
