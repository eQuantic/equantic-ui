using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using BenchBoard.Data;
using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Measurement;
using BenchBoard.Harness.Parity;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Tests.Parity;

/// <summary>
/// The parity check over pages of its own: a form and the page it links to, written with a script that calls the server
/// and as Blazor Server components, reached by names that say how the server answers (<see cref="HeldAnswer"/>). The
/// browser, the server, the circuit and the check are the ones a run has.
/// </summary>
public sealed class TestPages : IAsyncLifetime
{
    public const string Refusal = "8 fields need attention";

    private WebApplication? _app;
    private BenchBrowser? _browser;
    private int _port;

    /// <summary>What the check knows the first item of the list by.</summary>
    public static string FirstItem { get; } = $"<p id=\"item-1-name\">{new DataGenerator().Items(100)[0].Name}</p>";

    /// <summary>The page of a server that never sends the script the page's own waits for, so no click of it ever works.</summary>
    private static string Unloaded { get; } = $"""
        <!DOCTYPE html>
        <html><body>{FirstItem}<button id="submit">Submit</button><p id="error-summary"></p><script src="/silent.js"></script></body></html>
        """;

    /// <summary>The same page, whose script its server answers with an error.</summary>
    private static string Broken { get; } = Unloaded.Replace("/silent.js", "/broken.js");

    private static string Document { get; } = $$"""
        <!DOCTYPE html>
        <html><body>
        <div id="app">{{FirstItem}}<button id="submit">Submit</button><p id="error-summary"></p><p id="confirmation"></p><a id="nav-next" href="/next">Next</a></div>
        <script>
        const show = (id, text) => document.getElementById(id).textContent = text;
        let tried = false;
        document.getElementById('submit').addEventListener('click', async () => {
          if (!tried) { tried = true; show('error-summary', '{{Refusal}}'); return; }
          const answer = await fetch('/answer', { method: 'POST' });
          if (answer.ok) show('confirmation', await answer.text());
          else console.error('the server refused the form');
        });
        if (/^(foreign|unjoined|unknown|unheard)/.test(location.host)) {
          const socket = new WebSocket(`wss://${location.host}/socket`);
          socket.onopen = () => socket.send('a word of another protocol');
        }
        document.getElementById('nav-next').addEventListener('click', async (event) => {
          event.preventDefault();
          const answer = await fetch('/answer', { method: 'POST' });
          document.getElementById('app').innerHTML = `<p id="confirmation">${await answer.text()}</p>`;
        });
        </script>
        </body></html>
        """;

    /// <summary>The same page with a link to a stylesheet its server does not have.</summary>
    private static string Lacking { get; } = Document.Replace("<html>", "<html><head><link rel=\"stylesheet\" href=\"/lacking.css\"></head>");

    /// <summary>The same page with a link to a stylesheet whose connection its server drops.</summary>
    private static string Dropping { get; } = Lacking.Replace("/lacking.css", "/dropped.css");

    private static string Page(string host) => host.Split('.')[0] switch
    {
        "unloaded" => Unloaded,
        "broken" => Broken,
        "lacking" => Lacking,
        "dropping" => Dropping,
        _ => Document,
    };

    public async Task InitializeAsync()
    {
        // Downloads the browser the harness drives when the machine does not have it, as run.sh does.
        if (Microsoft.Playwright.Program.Main(["install", "--only-shell", "chromium"]) is var code and not 0)
            throw new InvalidOperationException($"Playwright could not install the browser: it exited with {code}.");

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(TestPages).Assembly.GetName().Name,
            ContentRootPath = AppContext.BaseDirectory,
            EnvironmentName = Environments.Development,
        });
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, 0, listen => listen.UseHttps(Certificate())));
        builder.Services.Configure<HostOptions>(host => host.ShutdownTimeout = TimeSpan.FromSeconds(1));
        builder.Services.AddRazorComponents().AddInteractiveServerComponents();
        _app = builder.Build();
        _app.UseAntiforgery();
        _app.UseWebSockets();
        _app.MapStaticAssets();
        _app.MapRazorComponents<CircuitDocument>().AddInteractiveServerRenderMode().RequireHost("*.circuit.localhost");
        _app.MapGet("/form", (HttpContext http) => TypedResults.Content(Page(http.Request.Host.Host), "text/html")).RequireHost("*.http.localhost");
        _app.MapGet("/silent.js", (HttpContext http) => Task.Delay(Timeout.Infinite, http.RequestAborted));
        _app.MapGet("/broken.js", () => TypedResults.StatusCode(StatusCodes.Status500InternalServerError));
        _app.MapGet("/dropped.css", (HttpContext http) => http.Abort());
        _app.Map("/socket", async (HttpContext http) =>
        {
            var host = http.Request.Host.Host.Split('.')[0];
            // Later than the page's last step: a handshake with no answer yet is one the page waits for.
            if (host == "unjoined-late") await Task.Delay(TimeSpan.FromSeconds(2), http.RequestAborted);
            if (host == "unheard") await Task.Delay(Timeout.Infinite, http.RequestAborted);
            if (host is "unjoined" or "unjoined-late" or "unknown")
            {
                http.Response.StatusCode = host == "unknown" ? StatusCodes.Status401Unauthorized : StatusCodes.Status403Forbidden;
                return;
            }

            using var socket = await http.WebSockets.AcceptWebSocketAsync();
            await socket.ReceiveAsync(new byte[64], http.RequestAborted);
            await Task.Delay(Timeout.Infinite, http.RequestAborted);
        });
        _app.MapPost("/answer", async (HttpContext http) => http.Request.Host.Host.StartsWith("refused", StringComparison.Ordinal)
            ? (IResult)TypedResults.StatusCode(StatusCodes.Status413PayloadTooLarge)
            : TypedResults.Text(await HeldAnswer.For(http.Request.Host.Host, http.RequestAborted)));
        await _app.StartAsync();
        _port = new Uri(_app.Urls.Single()).Port;
        _browser = await BenchBrowser.LaunchAsync();
    }

    public async Task DisposeAsync()
    {
        if (_browser is not null) await _browser.DisposeAsync();
        if (_app is not null) await _app.DisposeAsync();
    }

    /// <summary>Runs the check over the pages with these names: the form, submitted after its first refusal, and its link.</summary>
    public async Task<ParityResult> CheckAsync(ParityLimits? limits, params string[] names)
    {
        var script = new ParityScript
        {
            Segments =
            [
                new("form", Route.Form,
                [
                    new("loaded", _ => Task.CompletedTask),
                    new("submit", page => page.ClickAsync("submit")),
                    new("next page", page => page.ClickAsync("nav-next")),
                ]),
            ],
        };
        var frameworks = names.Select(name => new Framework(name, name, $"{name}.localhost", 0, "", "", [])).ToArray();
        return (await new ParityCheck(_browser!, new PageScripts(), _port, script, limits).RunAsync(frameworks)).Result;
    }

    private static X509Certificate2 Certificate()
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var made = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        return X509CertificateLoader.LoadPkcs12(made.Export(X509ContentType.Pfx), null);
    }
}
