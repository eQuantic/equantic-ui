using System.IO.Compression;
using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// What a build wrote once is compressed once, at the best level, and never again for a request (#2338). The runtime's
/// core left in about 194 KB of Brotli, compressed as each request was answered, where the best quality takes 165 KB: a
/// sixth of what every first visit downloads, with no line of the runtime changed. An app's modules had better copies
/// beside them in every publish, and nothing sent them.
/// </summary>
public sealed class CompressedOnceTests : IAsyncLifetime
{
    private static readonly string Module = string.Concat(Enumerable.Range(0, 300).Select(at => $"export const page{at} = 'home {at}';\n"));

    private readonly string _webRoot = Directory.CreateTempSubdirectory("eq-compressed-once-").FullName;
    private WebApplication _app = null!;
    private HttpClient _client = null!;

    private string ModuleFile => Path.Combine(_webRoot, "_equantic", "HomePage.js");

    public async Task InitializeAsync()
    {
        Directory.CreateDirectory(Path.Combine(_webRoot, "_equantic"));
        File.WriteAllText(ModuleFile, Module);
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { WebRootPath = _webRoot });
        builder.WebHost.UseTestServer();
        builder.Services.AddUI();
        _app = builder.Build();
        _app.UseStaticFiles();
        _app.MapUI();
        await _app.StartAsync();
        _client = _app.GetTestClient();
    }

    public async Task DisposeAsync()
    {
        await _app.DisposeAsync();
        Directory.Delete(_webRoot, recursive: true);
    }

    [Theory]
    [InlineData("br")]
    [InlineData("gzip")]
    public async Task EveryFileOfTheCore_LeavesInTheBytesOfTheBestLevel(string encoding)
    {
        var set = ServedRuntimeSet.Current;
        foreach (var file in set.CoreClosure(devLoop: false))
        {
            var plain = Bytes(set.Open(file)!);

            var response = await Get(set.Folder + file, encoding);
            var sent = await response.Content.ReadAsByteArrayAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            response.Content.Headers.ContentEncoding.Should().Equal(encoding);
            response.Content.Headers.ContentLength.Should().Be(sent.Length);
            response.Headers.Vary.Should().Equal("Accept-Encoding");
            Decompressed(sent, encoding).Should().Equal(plain, $"{file} is the module the set holds");
            // Gzip's bytes depend on the machine's zlib, so the bound leaves it a hundredth; Brotli's do not.
            sent.Length.Should().BeLessThanOrEqualTo((int)(Compressed(plain, encoding).Length * (encoding == "gzip" ? 1.01 : 1)),
                $"{file} is compressed once, at the best level (a copy left by an older eqc goes with src/eQuantic.UI.Server/obj/runtime-compressed)");
        }
    }

    [Fact]
    public void EveryModuleOfTheSet_HasACopyInEachEncoding_ThatIsTheModule()
    {
        var set = ServedRuntimeSet.Current;
        var modules = set.Files.Where(file => file.EndsWith(".js", StringComparison.Ordinal)).ToList();
        modules.Count.Should().BeGreaterThan(100, "the set holds the library's modules");
        foreach (var module in modules)
        {
            var plain = Bytes(set.Open(module)!);
            set.EncodingsOf(module).Should().Equal("br", "gzip");
            foreach (var encoding in set.EncodingsOf(module))
                Decompressed(Bytes(set.Open(module, encoding)!), encoding).Should().Equal(plain, $"{module} in {encoding}");
        }
    }

    /// <summary>A copy is what a module's own address answers with, and has no address of its own.</summary>
    [Theory]
    [InlineData("runtime.js.br")]
    [InlineData("runtime.js.gz")]
    [InlineData("br/runtime.js")]
    public async Task ACopy_HasNoAddress(string file) =>
        (await Get(ServedRuntimeSet.Current.Folder + file, "br")).StatusCode.Should().Be(HttpStatusCode.NotFound);

    [Theory]
    [InlineData("gzip, deflate, br, zstd", "br")]
    [InlineData("gzip;q=1, br;q=0.5", "gzip")]
    [InlineData("br;q=0, gzip", "gzip")]
    [InlineData("*", "br")]
    [InlineData("br;q=0, *", "gzip")]
    [InlineData("identity, br;q=0.5", null)]
    [InlineData("deflate", null)]
    [InlineData(null, null)]
    public async Task TheRequest_ChoosesTheEncoding(string? accepted, string? expected)
    {
        await PublishCopies(Module);
        foreach (var address in new[] { ServedRuntimeSet.Current.Folder + "runtime.js", "/_equantic/HomePage.js" })
        {
            var response = await Get(address, accepted);
            response.Content.Headers.ContentEncoding.Should().Equal(expected is null ? [] : [expected], $"{address} for {accepted}");
            response.Headers.Vary.Should().Equal(["Accept-Encoding"], "a cache keeps one answer per encoding, the plain one included");
        }
    }

    [Theory]
    [InlineData("br", ".br")]
    [InlineData("gzip", ".gz")]
    public async Task APublishedModule_IsAnsweredWithTheCopyBesideIt(string encoding, string extension)
    {
        await PublishCopies(Module);

        var sent = await (await Get("/_equantic/HomePage.js", encoding)).Content.ReadAsByteArrayAsync();

        sent.Should().Equal(await File.ReadAllBytesAsync(ModuleFile + extension));
    }

    /// <summary>A module replaced in a published folder keeps the old copy beside it, and is never answered with it (#361),
    /// before the copy was first read and after.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ACopyOfAnotherModule_IsNeverSent(bool readBefore)
    {
        await PublishCopies(Module);
        if (readBefore) await Get("/_equantic/HomePage.js", "br");
        var replaced = Module.Replace("home", "yard");
        await File.WriteAllTextAsync(ModuleFile, replaced);

        foreach (var encoding in new[] { "br", "gzip" })
        {
            var response = await Get("/_equantic/HomePage.js", encoding);
            var sent = await response.Content.ReadAsByteArrayAsync();

            response.Content.Headers.ContentEncoding.Should().Equal([encoding], "it is compressed as it is answered");
            System.Text.Encoding.UTF8.GetString(Decompressed(sent, encoding)).Should().Be(replaced);
        }
    }

    private async Task PublishCopies(string module)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(module);
        await File.WriteAllBytesAsync(ModuleFile + ".br", Compressed(bytes, "br"));
        await File.WriteAllBytesAsync(ModuleFile + ".gz", Compressed(bytes, "gzip"));
    }

    private Task<HttpResponseMessage> Get(string address, string? accepted)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, address);
        if (accepted is not null) request.Headers.TryAddWithoutValidation("Accept-Encoding", accepted);
        return _client.SendAsync(request);
    }

    private static byte[] Compressed(byte[] bytes, string encoding)
    {
        using var body = new MemoryStream();
        using (Stream encoder = encoding == "br"
            ? new BrotliStream(body, CompressionLevel.SmallestSize, leaveOpen: true)
            : new GZipStream(body, CompressionLevel.SmallestSize, leaveOpen: true)) encoder.Write(bytes);
        return body.ToArray();
    }

    private static byte[] Decompressed(byte[] bytes, string encoding)
    {
        using Stream decoder = encoding == "br"
            ? new BrotliStream(new MemoryStream(bytes), CompressionMode.Decompress)
            : new GZipStream(new MemoryStream(bytes), CompressionMode.Decompress);
        return Bytes(decoder);
    }

    private static byte[] Bytes(Stream stream)
    {
        using var _ = stream;
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        return bytes.ToArray();
    }
}
