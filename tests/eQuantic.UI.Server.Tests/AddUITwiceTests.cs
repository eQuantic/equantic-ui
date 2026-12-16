using System.Net;
using System.Text;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server.Tests.ServerEvents;
using eQuantic.UI.Server.Tests.Uploads;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// <c>AddUI</c> is safe to call twice, as ASP.NET Core's own <c>Add…</c> are (#2366): a second call finds the
/// <see cref="UIOptions"/> the first one registered and runs its lambda on that one object, so a library's call brings
/// its pages and its topics to the app's one configuration, the same call twice adds nothing, and a setting any call
/// makes is honoured. The handler's own hang is #2383's, held by <c>AddUITwiceResultHandlerTests</c>.
/// </summary>
public class AddUITwiceTests
{
    private static readonly UploadPolicy Small = new("add-ui-twice", [], maxSize: 10);

    /// <summary>A page of this assembly, mapped once however many times the assembly was scanned.</summary>
    [Page("/add-ui-twice")]
    public sealed class TwicePage : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => new Column(gap: 0);
    }

    public sealed class TwiceActions : StatelessComponent
    {
        [ServerAction]
        public Task<string> Ping() => Task.FromResult("pong");

        public override VisualNode Build(ComponentContext context) => new Column(gap: 0);
    }

    private const string PingBody = """{"actionId":"eQuantic.UI.Server.Tests.AddUITwiceTests+TwiceActions/Ping","arguments":[]}""";

    /// <summary>
    /// What an app's <c>AddUI</c> says. Everything an app or a library may say in it, so that what the second call
    /// would register twice is registered by a first one.
    /// </summary>
    private static void EverythingAnAppSays(UIOptions options) => options
        .ScanAssembly(typeof(AddUITwiceTests).Assembly)
        .AllowServerActionOrigins("https://admin.example")
        .UseCultureRoutes("en", "pt-BR")
        .UseContentSecurityPolicy()
        .UseUploads(uploads => uploads.Accept(Small))
        .UseServerEvents(events => events
            .Topic("prices", rule => rule.AllowAnonymous())
            .AddHandler<ConnectionLogHandler>()
            .Configure(limits => limits.HeartbeatInterval = TimeSpan.FromSeconds(20)));

    private static ServiceCollection Services()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        return services;
    }

    /// <summary>
    /// A descriptor as the issue compares it: its service type, lifetime and key, and what implements it, by the
    /// implementation's type, the type of its instance or the method of its factory.
    /// </summary>
    private static string Describe(ServiceDescriptor descriptor)
    {
        object? implementation = descriptor.IsKeyedService
            ? descriptor.KeyedImplementationType ?? descriptor.KeyedImplementationInstance?.GetType()
                ?? (object?)descriptor.KeyedImplementationFactory?.Method
            : descriptor.ImplementationType ?? descriptor.ImplementationInstance?.GetType()
                ?? (object?)descriptor.ImplementationFactory?.Method;
        var factory = descriptor.IsKeyedService ? descriptor.KeyedImplementationFactory?.Target : descriptor.ImplementationFactory?.Target;
        return $"{descriptor.ServiceType.FullName} {descriptor.Lifetime} key={descriptor.ServiceKey?.GetType().Name ?? "-"} "
            + $"by {(implementation as System.Reflection.MethodInfo is { } method ? $"{method.DeclaringType?.FullName}.{method.Name}" : implementation)} "
            + $"from {factory?.GetType().Name ?? "-"}";
    }

    private static IEnumerable<string> Descriptors(IServiceCollection services) => services.Select(Describe);

    [Fact]
    public void TheSameCallTwice_LeavesTheDescriptorsOfOne()
    {
        var once = Services();
        once.AddUI(EverythingAnAppSays);
        var twice = Services();
        twice.AddUI(EverythingAnAppSays);
        twice.AddUI(EverythingAnAppSays);

        Descriptors(twice).Should().Equal(Descriptors(once), "a second call adds nothing the first did not");
    }

    [Fact]
    public void TheSameCallTwice_LeavesOneOfEachTheReviewNamed()
    {
        var services = Services();
        services.AddUI(EverythingAnAppSays);
        services.AddUI(EverythingAnAppSays);

        Count<UIOptions>(services).Should().Be(1);
        Count<IServerActionRegistry>(services).Should().Be(1);
        Count<ContentSecurityPolicy>(services).Should().Be(1);
        Count<ServerTopicAuthorizer>(services).Should().Be(1);
        services.Count(d => d.ServiceType == typeof(IStartupFilter) && d.ImplementationType == typeof(PoweredByHeader))
            .Should().Be(1, "the powered-by header's filter is registered once");
        services.Count(d => d.ServiceType == typeof(IStartupFilter) && d.ImplementationType == typeof(SecurityHeaders))
            .Should().Be(1, "the security headers' filter is registered once");
        services.Count(d => d.ServiceType == typeof(IAuthorizationMiddlewareResultHandler) && !d.IsKeyedService)
            .Should().Be(1, "the decorator is registered by the call that made the options");
    }

    private static int Count<T>(IServiceCollection services) => services.Count(d => d.ServiceType == typeof(T));

    [Fact]
    public void TheSameAssemblyScannedTwice_IsScannedOnce()
    {
        var services = Services();
        services.AddUI(options => options.ScanAssembly(typeof(AddUITwiceTests).Assembly));
        services.AddUI(options => options.ScanAssembly(typeof(AddUITwiceTests).Assembly));

        services.BuildServiceProvider().GetRequiredService<UIOptions>().AssembliesToScan
            .Should().ContainSingle(assembly => assembly == typeof(AddUITwiceTests).Assembly);
    }

    [Fact]
    public async Task TheSameAssemblyScannedByTwoCalls_MapsEachPageOnce_SoItIsServed()
    {
        await using var app = await StartAsync(services =>
        {
            services.AddUI(options => options.ScanAssembly(typeof(AddUITwiceTests).Assembly));
            services.AddUI(options => options.ScanAssembly(typeof(AddUITwiceTests).Assembly));
        });

        Patterns(app).Count(pattern => pattern == "/add-ui-twice").Should().Be(1);
        (await app.GetTestClient().GetAsync("/add-ui-twice")).StatusCode.Should().Be(HttpStatusCode.OK,
            "two endpoints of one route make every request to it ambiguous");
    }

    private static IEnumerable<string?> Patterns(WebApplication app) => ((IEndpointRouteBuilder)app).DataSources
        .SelectMany(source => source.Endpoints).OfType<RouteEndpoint>().Select(endpoint => endpoint.RoutePattern.RawText);

    private static async Task<WebApplication> StartAsync(Action<IServiceCollection> services,
        Action<WebApplication>? pipeline = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            WebRootPath = Directory.CreateTempSubdirectory("eq-add-ui-twice-").FullName,
        });
        builder.WebHost.UseTestServer();
        services(builder.Services);
        var app = builder.Build();
        pipeline?.Invoke(app);
        app.MapUI();
        await app.StartAsync();
        return app;
    }

    [Fact]
    public async Task ALibrarysSecondCall_BringsItsPagesAndItsActions()
    {
        var library = typeof(eQuantic.Console.FormScreen).Assembly;
        await using var app = await StartAsync(services =>
        {
            services.AddUI(options => options.ScanAssembly(typeof(AddUITwiceTests).Assembly));
            services.AddUI(options => options.ScanAssembly(library));
        });

        app.Services.GetRequiredService<UIOptions>().AssembliesToScan.Should().Contain(
            [typeof(AddUITwiceTests).Assembly, library]);
        Patterns(app).Should().Contain(["/add-ui-twice", "/form"], "MapUI maps the pages of both assemblies");
        var registry = app.Services.GetRequiredService<IServerActionRegistry>();
        registry.GetAction("eQuantic.UI.Server.Tests.AddUITwiceTests+TwiceActions/Ping").Should().NotBeNull();
        registry.GetAction("eQuantic.Console.FormScreen/Register").Should().NotBeNull(
            "the registry holds the actions of every assembly any call scanned");
        (await Post(app, PingBody)).Status.Should().Be(HttpStatusCode.OK);
    }

    private static async Task<(HttpStatusCode Status, string Body)> Post(WebApplication app, string body,
        params (string Name, string Value)[] headers)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/_equantic/actions")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        foreach (var (name, value) in headers) request.Headers.TryAddWithoutValidation(name, value);
        using var response = await app.GetTestClient().SendAsync(request);
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task TheAppsOwnRegistry_RegisteredFirst_IsTheOneThatResolves()
    {
        var own = new OwnRegistry();
        var services = Services();
        services.AddSingleton<IServerActionRegistry>(own);
        services.AddUI();
        services.AddUI();

        await using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IServerActionRegistry>().Should().BeSameAs(own);
    }

    private sealed class OwnRegistry : IServerActionRegistry
    {
        public void RegisterAction(string actionId, ServerActionDescriptor descriptor) { }

        public ServerActionDescriptor? GetAction(string actionId) => null;

        public IEnumerable<ServerActionDescriptor> GetAllActions() => [];

        public void ScanAssembly(System.Reflection.Assembly assembly) { }
    }

    [Fact]
    public async Task TheAppsOwnHandler_BetweenTwoCalls_ResolvesWithinABound_ToTheAppsOwn_Unwrapped()
    {
        var services = Services();
        services.AddUI();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, TeapotHandler>();
        services.AddUI();
        var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });

        var resolution = Task.Factory.StartNew(provider.GetRequiredService<IAuthorizationMiddlewareResultHandler>,
            CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        (await Task.WhenAny(resolution, Task.Delay(TimeSpan.FromSeconds(10)))).Should().BeSameAs(resolution);

        (await resolution).Should().BeOfType<TeapotHandler>(
            "a library's AddUI must not change the app's answer to a refusal, nor wrap the handler it put there");
        await provider.DisposeAsync();
    }

    private sealed class TeapotHandler : IAuthorizationMiddlewareResultHandler
    {
        public Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy,
            PolicyAuthorizationResult authorizeResult) => Task.CompletedTask;
    }

    [Fact]
    public async Task ThePoweredByHeaderASecondCallTurnsOff_IsOnNoResponse()
    {
        await using var app = await StartAsync(services =>
        {
            services.AddUI(options => options.ScanAssembly(typeof(AddUITwiceTests).Assembly));
            services.AddUI(options => options.WithoutPoweredByHeader());
        });

        (await app.GetTestClient().GetAsync("/add-ui-twice")).Headers.Contains("x-powered-by").Should().BeFalse();
    }

    [Fact]
    public async Task AnOriginASecondCallAllows_RunsAnAction()
    {
        await using var app = await StartAsync(services =>
        {
            services.AddUI(options => options.ScanAssembly(typeof(AddUITwiceTests).Assembly));
            services.AddUI(options => options.AllowServerActionOrigins("https://admin.example"));
        });

        (await Post(app, PingBody, ("Origin", "https://admin.example"))).Status.Should().Be(HttpStatusCode.OK);
        (await Post(app, PingBody, ("Origin", "https://evil.example"))).Status.Should().Be(HttpStatusCode.Forbidden,
            "an origin neither call named is still another site");
    }

    [Fact]
    public async Task TheTopicsOfBothCalls_AreSubscribable_AndTheEventsServicesAreRegisteredOnce()
    {
        var log = new ConnectionLog();
        await using var app = await ServerEventsApp.StartAsync(
            events => events.Topic("second", rule => rule.AllowAnonymous())
                .AddHandler<ConnectionLogHandler>()
                .Configure(options => options.HeartbeatInterval = TimeSpan.FromSeconds(7)),
            services =>
            {
                services.AddSingleton(log);
                services.AddUI(options => options.UseServerEvents(events =>
                    events.Topic("first", rule => rule.AllowAnonymous())));
            });
        await using var stream = await app.OpenStreamAsync();

        (await app.SubscribeAsync(stream.ConnectionId, "first")).Should().BeNull("the first call declared it");
        (await app.SubscribeAsync(stream.ConnectionId, "second")).Should().BeNull("the second call declared it");
        (await app.SubscribeAsync(stream.ConnectionId, "third")).Should().NotBeNull("no call declared it");

        app.Services.GetServices<IServerEventPublisher>().Should().ContainSingle();
        app.Services.GetServices<ServerTopicAuthorizer>().Should().ContainSingle();
        app.Services.GetServices<IHostedService>().OfType<ServerEventsBackplaneListener>().Should().ContainSingle();
        app.Services.GetRequiredService<IOptions<ServerEventsOptions>>().Value.HeartbeatInterval
            .Should().Be(TimeSpan.FromSeconds(7), "a limit the second call set is the limit");
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (Volatile.Read(ref log.Connected) == 0 && DateTime.UtcNow < deadline) await Task.Delay(20);
        log.Connected.Should().Be(1, "a handler the second call added hears the connection, once");
    }

    [Fact]
    public async Task ABackplaneAndAStorageASecondCallChooses_AreTheOnesThatResolve()
    {
        await using var app = await StartAsync(services =>
        {
            services.AddSingleton<SharedUploads>();
            services.AddUI(options => options
                .ScanAssembly(typeof(AddUITwiceTests).Assembly)
                .UseServerEvents(events => events.Topic("prices", rule => rule.AllowAnonymous()))
                .UseUploads(uploads => uploads.Accept(Small)));
            services.AddUI(options => options
                .UseServerEvents(events => events.UseBackplane<OwnBackplane>())
                .UseUploads(uploads => uploads.UseStorage<SharedUploadStorage>()));
        });

        app.Services.GetRequiredService<IServerEventBackplane>().Should().BeOfType<OwnBackplane>();
        app.Services.GetRequiredService<IUploadStorage>().Should().BeOfType<SharedUploadStorage>();
    }

    private sealed class OwnBackplane : IServerEventBackplane
    {
        public ValueTask PublishAsync(ServerEventEnvelope envelope, CancellationToken cancellationToken = default) =>
            ValueTask.CompletedTask;

        public ValueTask<IAsyncDisposable> SubscribeAsync(Func<ServerEventEnvelope, ValueTask> receive,
            CancellationToken cancellationToken = default) => ValueTask.FromResult<IAsyncDisposable>(new Unsubscribe());

        private sealed class Unsubscribe : IAsyncDisposable
        {
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }

    public sealed class ConnectionLog
    {
        public int Connected;
    }

    public sealed class ConnectionLogHandler(ConnectionLog log) : IServerEventHandler
    {
        public ValueTask OnConnectedAsync(ServerEventConnectionContext connection)
        {
            Interlocked.Increment(ref log.Connected);
            return ValueTask.CompletedTask;
        }
    }

    [Fact]
    public void TheLanguagesOfTwoCalls_AreRegisteredOnce_AndTheLastMapWinsEverywhere()
    {
        var services = Services();
        services.AddUI(options => options.UseCultureRoutes("en", "pt-BR"));
        services.AddUI(options => options.UseCultureRoutes("en", "es"));

        services.Count(d => d.ServiceType == typeof(IConfigureOptions<RequestLocalizationOptions>)).Should().Be(1);
        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<UIOptions>().CultureRoutes!.Prefixed.Should().Equal("es");
        provider.GetRequiredService<IOptions<RequestLocalizationOptions>>().Value.SupportedCultures!
            .Select(culture => culture.Name).Should().Contain("es").And.NotContain("pt-BR");
    }
}
