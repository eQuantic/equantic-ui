using eQuantic.UI.Code;
using eQuantic.UI.Server.Tests.Uploads;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace eQuantic.UI.Server.Tests.CodeServer;

/// <summary>An app whose server answers its pages' code editors, on a Kestrel of its own: the real endpoint and the real
/// authorization, reached over HTTP. Who asks is the name in the request's <c>X-User</c> header.</summary>
internal sealed class CodeServerApp : IAsyncDisposable
{
    private readonly WebApplication _app;
    private readonly DirectoryInfo _webRoot;

    private CodeServerApp(WebApplication app, FakeTimeProvider? time, DirectoryInfo webRoot)
    {
        _app = app;
        _webRoot = webRoot;
        Time = time;
        Client = new HttpClient
        {
            BaseAddress = new Uri(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First()),
        };
    }

    public HttpClient Client { get; }

    /// <summary>The app's clock, when the test moves it.</summary>
    public FakeTimeProvider? Time { get; }

    /// <summary>The editors the server keeps.</summary>
    public CodeServerEditors Editors => _app.Services.GetRequiredService<CodeServerEditors>();

    /// <summary>The patterns of the app's endpoints.</summary>
    public IEnumerable<string?> Routes =>
        _app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().Select(endpoint => endpoint.RoutePattern.RawText);

    /// <summary>What a page's constructor takes while the server draws it.</summary>
    public ICodeServer Absent => _app.Services.GetRequiredService<ICodeServer>();

    public CodeServerEndpoint Endpoint => _app.Services.GetRequiredService<CodeServerEndpoint>();

    public static async Task<CodeServerApp> StartAsync(Action<CodeServerBuilder>? code, FakeTimeProvider? time = null,
        params (string Key, string Value)[] settings)
    {
        var webRoot = Directory.CreateTempSubdirectory("eq-code-server-");
        try
        {
            return new CodeServerApp(await StartedAsync(webRoot, code, time, settings), time, webRoot);
        }
        catch
        {
            webRoot.Delete(recursive: true);
            throw;
        }
    }

    private static async Task<WebApplication> StartedAsync(DirectoryInfo webRoot, Action<CodeServerBuilder>? code, FakeTimeProvider? time,
        (string Key, string Value)[] settings)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { WebRootPath = webRoot.FullName });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Configuration.AddInMemoryCollection(settings.Select(each => KeyValuePair.Create($"Eq:CodeServer:{each.Key}", (string?)each.Value)));
        if (time is not null) builder.Services.AddSingleton<TimeProvider>(time);
        builder.Services.AddAuthentication(HeaderUser.Name).AddScheme<AuthenticationSchemeOptions, HeaderUser>(HeaderUser.Name, null);
        builder.Services.AddAuthorization();
        builder.Services.AddUI(ui =>
        {
            if (code is not null) ui.UseCodeServer(code);
        });
        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapUI();
        await app.StartAsync();
        return app;
    }

    /// <summary>An app that serves <paramref name="provider"/> to anyone as <c>pad</c>.</summary>
    public static Task<CodeServerApp> ServingAsync(Func<CodeServerEditor, object> provider, FakeTimeProvider? time = null,
        params (string Key, string Value)[] settings) =>
        StartAsync(code => code.Serve("pad", provider, rule => rule.AllowAnonymous()), time, settings);

    /// <summary>A page's editor opened on <c>pad</c>, once it knows what is served, and the line it asks over.</summary>
    public async Task<(ServedCode Code, HttpCodeLine Line)> OpenAsync(string name = "pad", string path = "", string? user = null)
    {
        var line = new HttpCodeLine(Client) { User = user };
        var code = new ServedCode(name, path, line);
        await line.AnsweredAsync(1);
        return (code, line);
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _app.StopAsync();
        await _app.DisposeAsync();
        _webRoot.Delete(recursive: true);
    }
}
