using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using BenchBoard.Data;
using BenchBoard.Harness.Editors;
using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Measurement;

namespace BenchBoard.Harness.Tests.Editors;

/// <summary>
/// Editors of the tests' own: one small page that does what CONTRACT.md says, reached by names that each put one thing wrong
/// in it (<c>editor-page.html</c>). The browser and the driving are the ones a run has.
/// </summary>
public sealed class TestEditors : IAsyncLifetime
{
    private WebApplication? _app;
    private BenchBrowser? _browser;
    private int _port;

    /// <summary>The limits a test waits: a key that is never shown is known in two seconds.</summary>
    private static EditorLimits Limits { get; } = new() { Opening = TimeSpan.FromSeconds(20), Key = TimeSpan.FromSeconds(2), Gesture = TimeSpan.FromSeconds(5) };

    public EditorBrowser Browser => new(_browser!, _port, limits: Limits);

    /// <summary>The editor a name gives: <c>right</c>, or the one thing wrong in it.</summary>
    public static ServedApp Named(string name) => new(name, name, $"editor-{name}.localhost", 0, "");

    public async Task InitializeAsync()
    {
        // Downloads the browser the harness drives when the machine does not have it, as run.sh does.
        if (Microsoft.Playwright.Program.Main(["install", "--only-shell", "chromium"]) is var code and not 0)
            throw new InvalidOperationException($"Playwright could not install the browser: it exited with {code}.");

        var page = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Editors", "editor-page.html"));
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = AppContext.BaseDirectory });
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, 0, listen => listen.UseHttps(Certificate())));
        builder.Services.Configure<HostOptions>(host => host.ShutdownTimeout = TimeSpan.FromSeconds(1));
        _app = builder.Build();
        _app.MapGet("/", (string doc) => TypedResults.Content(page.Replace("DOCUMENT", JsonSerializer.Serialize(new EditorDocuments().Of(doc))), "text/html"));
        await _app.StartAsync();
        _port = new Uri(_app.Urls.Single()).Port;
        _browser = await BenchBrowser.LaunchAsync();
    }

    public async Task DisposeAsync()
    {
        if (_browser is not null) await _browser.DisposeAsync();
        if (_app is not null) await _app.DisposeAsync();
    }

    private static X509Certificate2 Certificate()
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var made = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        return X509CertificateLoader.LoadPkcs12(made.Export(X509ContentType.Pfx), null);
    }
}
