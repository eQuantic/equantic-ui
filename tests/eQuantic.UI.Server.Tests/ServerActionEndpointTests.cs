using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using eQuantic.UI.Primitives;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using eQuantic.UI.Server.Authorization;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using AspNetAllowAnonymous = Microsoft.AspNetCore.Authorization.AllowAnonymousAttribute;
using AspNetAuthorize = Microsoft.AspNetCore.Authorization.AuthorizeAttribute;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// <c>MapUI</c> maps the Server Actions (#2366), through a real <see cref="WebApplication"/> on a test server: the
/// endpoint runs after every middleware the app wrote, whatever its order, and is anonymous to ASP.NET Core's
/// authorization middleware, so the SDK's own rule decides each action, the app's fallback policy standing for one that
/// names no requirement. One test per scenario of the <c>server-actions</c> spec, and the matrix of the design's
/// measurement, row by row.
/// </summary>
public class ServerActionEndpointTests
{
    private const string Prefix = "eQuantic.UI.Server.Tests.ServerActionEndpointTests+EndpointActions/";

    public sealed class EndpointActions : StatelessComponent
    {
        [ServerAction]
        [AspNetAllowAnonymous]
        public Task<string> Open() => Task.FromResult("open");

        [ServerAction]
        public Task<string> Plain() => Task.FromResult("plain");

        [ServerAction]
        [AspNetAuthorize]
        public Task<string> Private() => Task.FromResult("private");

        public override VisualNode Build(ComponentContext context) => new Column(gap: 0);
    }

    /// <summary>A scheme that signs a request in from a header, and challenges as the framework's handler does: 401.</summary>
    private sealed class HeaderScheme(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
        UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        public const string Name = "Header";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
            Task.FromResult(Request.Headers.TryGetValue("X-Test-User", out var user)
                ? AuthenticateResult.Success(new AuthenticationTicket(
                    new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, user.ToString())], Name)), Name))
                : AuthenticateResult.NoResult());
    }

    /// <summary>Where the app puts what it writes around <c>MapUI</c>.</summary>
    public enum Pipeline
    {
        /// <summary>The wiki's order, with the line gone: the middleware, then <c>MapUI</c>, and the app's antiforgery.</summary>
        AuthenticationBeforeMapUI,

        /// <summary>The middleware written after <c>MapUI</c>, where the line used to be and the user was not read.</summary>
        AuthenticationAfterMapUI,

        /// <summary>The scheme registered and no middleware written: the host adds both itself.</summary>
        NoMiddlewareWritten,
    }

    private static async Task<WebApplication> StartAsync(Pipeline? pipeline, bool fallbackPolicy = false,
        bool antiforgery = false)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            WebRootPath = Directory.CreateTempSubdirectory("eq-action-endpoint-").FullName,
        });
        builder.WebHost.UseTestServer();
        builder.Services.AddUI(options => options.ScanAssembly(typeof(ServerActionEndpointTests).Assembly));
        if (pipeline is not null)
            builder.Services.AddAuthentication(HeaderScheme.Name)
                .AddScheme<AuthenticationSchemeOptions, HeaderScheme>(HeaderScheme.Name, null);
        if (fallbackPolicy)
            builder.Services.AddAuthorizationBuilder().SetFallbackPolicy(
                new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        if (antiforgery) builder.Services.AddAntiforgery();

        var app = builder.Build();
        switch (pipeline)
        {
            case Pipeline.AuthenticationBeforeMapUI:
                app.UseAuthentication();
                app.UseAuthorization();
                if (antiforgery) app.UseAntiforgery();
                app.MapUI();
                break;
            case Pipeline.AuthenticationAfterMapUI:
                app.MapUI();
                app.UseAuthentication();
                app.UseAuthorization();
                break;
            default:
                app.MapUI();
                break;
        }

        await app.StartAsync();
        return app;
    }

    private static async Task<HttpStatusCode> Post(WebApplication app, string action, bool signedIn = false)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/_equantic/actions")
        {
            Content = new StringContent($$"""{"actionId":"{{Prefix}}{{action}}","arguments":[]}""", Encoding.UTF8,
                "application/json"),
        };
        if (signedIn) request.Headers.Add("X-Test-User", "ada");
        using var response = await app.GetTestClient().SendAsync(request);
        return response.StatusCode;
    }

    [Fact]
    public async Task AddUIAndMapUI_Alone_RunAnAction()
    {
        await using var app = await StartAsync(pipeline: null);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/_equantic/actions")
        {
            Content = new StringContent($$"""{"actionId":"{{Prefix}}Plain","arguments":[]}""", Encoding.UTF8,
                "application/json"),
        };
        using var response = await app.GetTestClient().SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.OK, "a pipeline with no call but MapUI answered 404 with the app's shell: " + body);
        JsonDocument.Parse(body).RootElement.GetProperty("result").GetString().Should().Be("plain");
    }

    [Fact]
    public async Task AnAppWithNoAuthorizationMiddleware_RunsAnAction_AndNothingThrows()
    {
        await using var app = await StartAsync(pipeline: null);

        (await Post(app, "Open")).Should().Be(HttpStatusCode.OK);
        (await Post(app, "Plain")).Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task AuthenticationWrittenAfterMapUI_StillReadsTheUser()
    {
        await using var app = await StartAsync(Pipeline.AuthenticationAfterMapUI);

        (await Post(app, "Private", signedIn: true)).Should().Be(HttpStatusCode.OK,
            "the endpoint runs after the app's whole pipeline, so the user is read wherever the middleware was written");
    }

    [Fact]
    public async Task TheFallbackPolicy_ThroughTheAppsOwnPipeline_RunsAnAllowAnonymousAction_AndRefusesOneThatNamesNothing()
    {
        await using var app = await StartAsync(Pipeline.AuthenticationBeforeMapUI, fallbackPolicy: true);

        (await Post(app, "Open")).Should().Be(HttpStatusCode.OK,
            "an [AllowAnonymous] action runs under the fallback policy: an endpoint open to the middleware is decided by the SDK's rule alone");
        (await Post(app, "Plain")).Should().Be(HttpStatusCode.Unauthorized, "an action naming nothing is under the fallback policy");
    }

    [Fact]
    public async Task TheAppsAntiforgeryMiddleware_PassesAnAction()
    {
        await using var app = await StartAsync(Pipeline.AuthenticationBeforeMapUI, antiforgery: true);

        (await Post(app, "Plain")).Should().Be(HttpStatusCode.OK);
    }

    /// <summary>The design's matrix: each of the five calls of its measurement, by pipeline.</summary>
    [Theory]
    [InlineData(Pipeline.AuthenticationBeforeMapUI, true, 200, 401, 200, 401, 401)]
    [InlineData(Pipeline.AuthenticationAfterMapUI, true, 200, 401, 200, 401, 401)]
    [InlineData(Pipeline.NoMiddlewareWritten, false, 200, 200, 200, 401, 404)]
    public async Task TheMeasuredMatrix_HoldsForEveryPipeline(Pipeline pipeline, bool fallbackPolicy,
        int anonymousOpen, int anonymousPlain, int userPrivate, int anonymousPrivate, int get)
    {
        await using var app = await StartAsync(pipeline, fallbackPolicy);

        var answers = new[]
        {
            (int)await Post(app, "Open"),
            (int)await Post(app, "Plain"),
            (int)await Post(app, "Private", signedIn: true),
            (int)await Post(app, "Private"),
            (int)(await app.GetTestClient().GetAsync("/api/_equantic/actions")).StatusCode,
        };

        answers.Should().Equal(anonymousOpen, anonymousPlain, userPrivate, anonymousPrivate, get);
    }

    /// <summary>An app's authorization service may have a scoped dependency, or be scoped itself (#2366): the endpoint
    /// resolves it from the request's services, where one resolved once from the root throws in Development, whose host
    /// validates scopes, and is a captive singleton elsewhere.</summary>
    [Fact]
    public async Task AScopedAuthorizationService_IsBuiltPerRequest_AndTheActionRuns()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            WebRootPath = Directory.CreateTempSubdirectory("eq-action-endpoint-").FullName,
            EnvironmentName = Environments.Development,
        });
        builder.WebHost.UseTestServer();
        builder.Services.AddScoped<RequestTally>();
        builder.Services.AddScoped<IServerActionAuthorizationService, TallyingAuthorization>();
        builder.Services.AddUI(options => options.ScanAssembly(typeof(ServerActionEndpointTests).Assembly));
        await using var app = builder.Build();
        app.MapUI();
        await app.StartAsync();

        (await Post(app, "Plain")).Should().Be(HttpStatusCode.OK);
        (await Post(app, "Plain")).Should().Be(HttpStatusCode.OK);
    }

    private sealed class RequestTally;

    private sealed class TallyingAuthorization(RequestTally tally) : IServerActionAuthorizationService
    {
        public Task<ServerActionAuthorizationResult> AuthorizeAsync(HttpContext context, ServerActionDescriptor descriptor) =>
            Task.FromResult(tally is null ? ServerActionAuthorizationResult.Forbidden("no tally") : ServerActionAuthorizationResult.Success());
    }

    /// <summary>
    /// The authorization service is built per request, so an authorization service that throws, or cannot be built, is
    /// answered as any failure of an action is: a JSON error the client reads, logged.
    /// </summary>
    [Fact]
    public async Task AnAuthorizationServiceThatThrows_IsAnsweredAJson500_NotABareOne()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            WebRootPath = Directory.CreateTempSubdirectory("eq-action-endpoint-").FullName,
        });
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton<IServerActionAuthorizationService, ThrowingAuthorization>();
        builder.Services.AddUI(options => options.ScanAssembly(typeof(ServerActionEndpointTests).Assembly));
        await using var app = builder.Build();
        app.MapUI();
        await app.StartAsync();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/_equantic/actions")
        {
            Content = new StringContent($$"""{"actionId":"{{Prefix}}Plain","arguments":[]}""", Encoding.UTF8, "application/json"),
        };
        using var response = await app.GetTestClient().SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        (response.Content.Headers.ContentType?.MediaType).Should().Be("application/json");
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("success").GetBoolean().Should().BeFalse();
    }

    private sealed class ThrowingAuthorization : IServerActionAuthorizationService
    {
        public Task<ServerActionAuthorizationResult> AuthorizeAsync(HttpContext context, ServerActionDescriptor descriptor) =>
            throw new InvalidOperationException("the app's authorization is broken");
    }

    [Fact]
    public async Task AnAuthorizationServiceThatCannotBeBuilt_IsAnsweredAJson500_AndTheAppStarts()
    {
        // Production: in Development .NET validates the container on Build(), and refuses this one there.
        await using var app = await StartWithAsync(services =>
            services.AddSingleton<IServerActionAuthorizationService, NeedsWhatIsNotRegistered>());

        using var response = await PostPlainAsync(app);

        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        (response.Content.Headers.ContentType?.MediaType).Should().Be("application/json");
    }

    /// <summary>
    /// The authorization service is built inside a request and nowhere else: a scoped service that reads the request
    /// in its constructor, as a "current user" does, has no request to read while the app starts.
    /// </summary>
    [Fact]
    public async Task AnAuthorizationServiceThatReadsTheRequestInItsConstructor_DoesNotStopTheApp()
    {
        await using var app = await StartWithAsync(services =>
        {
            services.AddHttpContextAccessor();
            services.AddScoped<CurrentRequest>();
            services.AddScoped<IServerActionAuthorizationService, RequestReadingAuthorization>();
        });

        using var response = await PostPlainAsync(app);

        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
    }

    /// <summary>A request's scope is disposed asynchronously, so what the service holds may be disposable that way alone.</summary>
    [Fact]
    public async Task AnAuthorizationServiceWhoseDependencyIsOnlyAsyncDisposable_DoesNotStopTheApp()
    {
        await using var app = await StartWithAsync(services =>
        {
            services.AddScoped<AsyncOnlyResource>();
            services.AddScoped<IServerActionAuthorizationService, ResourceHoldingAuthorization>();
        });

        using var response = await PostPlainAsync(app);

        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
    }

    private static async Task<WebApplication> StartWithAsync(Action<IServiceCollection> register)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Production",
            WebRootPath = Directory.CreateTempSubdirectory("eq-action-endpoint-").FullName,
        });
        builder.WebHost.UseTestServer();
        register(builder.Services);
        builder.Services.AddUI(options => options.ScanAssembly(typeof(ServerActionEndpointTests).Assembly));
        var app = builder.Build();
        app.MapUI();
        await app.StartAsync();
        return app;
    }

    private static async Task<HttpResponseMessage> PostPlainAsync(WebApplication app)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/_equantic/actions")
        {
            Content = new StringContent($$"""{"actionId":"{{Prefix}}Plain","arguments":[]}""", Encoding.UTF8, "application/json"),
        };
        return await app.GetTestClient().SendAsync(request);
    }

    private sealed class CurrentRequest(IHttpContextAccessor accessor)
    {
        public string Path { get; } = accessor.HttpContext!.Request.Path;
    }

    private sealed class RequestReadingAuthorization(CurrentRequest current) : IServerActionAuthorizationService
    {
        public Task<ServerActionAuthorizationResult> AuthorizeAsync(HttpContext context, ServerActionDescriptor descriptor) =>
            Task.FromResult(current.Path == context.Request.Path
                ? ServerActionAuthorizationResult.Success() : ServerActionAuthorizationResult.Forbidden("another request"));
    }

    private sealed class AsyncOnlyResource : IAsyncDisposable
    {
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class ResourceHoldingAuthorization(AsyncOnlyResource resource) : IServerActionAuthorizationService
    {
        public Task<ServerActionAuthorizationResult> AuthorizeAsync(HttpContext context, ServerActionDescriptor descriptor) =>
            Task.FromResult(resource is null
                ? ServerActionAuthorizationResult.Forbidden("no resource") : ServerActionAuthorizationResult.Success());
    }

    private interface IMissingDependency;

    private sealed class NeedsWhatIsNotRegistered(IMissingDependency missing) : IServerActionAuthorizationService
    {
        public Task<ServerActionAuthorizationResult> AuthorizeAsync(HttpContext context, ServerActionDescriptor descriptor) =>
            Task.FromResult(missing is null ? ServerActionAuthorizationResult.Unauthenticated() : ServerActionAuthorizationResult.Success());
    }

    [Fact]
    public async Task AGet_IsTheAppsNotFoundPage()
    {
        await using var app = await StartAsync(pipeline: null);

        var response = await app.GetTestClient().GetAsync("/api/_equantic/actions");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound, "the endpoint takes POST alone, and any other method is an unknown route");
        (await response.Content.ReadAsStringAsync()).Should().Contain("<html", "the app's shell answers, not an action's JSON");
    }
}
