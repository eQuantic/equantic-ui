using System.Net;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server.Tests.ServerEvents;
using eQuantic.UI.Server.Assets;
using eQuantic.UI.Web;
using eQuantic.UI.Server.Tests.Uploads;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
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
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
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
            .Should().Be(1, "every call decorates, and a call leaves the SDK's handler alone while it is the last registered");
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
    public async Task TheAppsOwnHandler_BetweenALibrarysCallAndItsOwn_IsWrapped_AndARefusedNavigationIsAnswered401()
    {
        var services = Services();
        services.AddUI();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, TeapotHandler>();
        services.AddUI();
        var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });

        var resolution = Task.Factory.StartNew(provider.GetRequiredService<IAuthorizationMiddlewareResultHandler>,
            CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        (await Task.WhenAny(resolution, Task.Delay(TimeSpan.FromSeconds(10)))).Should().BeSameAs(resolution);
        var handler = await resolution;

        async Task<(int Status, bool Marked)> Refuse(bool navigation)
        {
            var context = new DefaultHttpContext();
            if (navigation) context.Request.Headers["X-EQ-Navigate"] = "1";
            await handler.HandleAsync(_ => Task.CompletedTask, context,
                new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build(), PolicyAuthorizationResult.Challenge());
            return (context.Response.StatusCode, context.Response.Headers.ContainsKey("X-EQ-Navigate"));
        }

        (await Refuse(navigation: true)).Should().Be((StatusCodes.Status401Unauthorized, true),
            "the app's handler, registered after the library's call and before its own, is wrapped by the SDK's, which the app's call put in front of it");
        (await Refuse(navigation: false)).Status.Should().Be(StatusCodes.Status418ImATeapot,
            "every refusal that is not a navigation is still the app's own handler's");
        await provider.DisposeAsync();
    }

    private sealed class TeapotHandler : IAuthorizationMiddlewareResultHandler
    {
        public Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy,
            PolicyAuthorizationResult authorizeResult)
        {
            context.Response.StatusCode = StatusCodes.Status418ImATeapot;
            return Task.CompletedTask;
        }
    }

    [Fact]
    public void AnUploadPolicyDeclaredAgainWithTheSameSettings_IsAcceptedOnce_AndADifferentOneUnderTheNameIsRefused()
    {
        var services = Services();
        services.AddUI(options => options.UseUploads(uploads => uploads.Accept(new UploadPolicy("again", [new FileFilter("Models", "stl")], 10))));

        var again = () => services.AddUI(options => options.UseUploads(uploads =>
            uploads.Accept(new UploadPolicy("again", [new FileFilter("Models", "stl")], 10))));
        var different = () => services.AddUI(options => options.UseUploads(uploads =>
            uploads.Accept(new UploadPolicy("again", [new FileFilter("Models", "stl")], 11))));

        again.Should().NotThrow("the same declaration, written by the app's call and a library's, is one policy");
        different.Should().Throw<ArgumentException>().WithMessage("*again*");
    }

    [Fact]
    public void AnIdenticalHeadTag_AddedByTwoCalls_IsWrittenOnce()
    {
        var services = Services();
        services.AddUI(options => options.ConfigureHtmlShell(shell => shell
            .AddHeadTag(HtmlTag.Meta("x-twice", "same")).AddHeadTag(HtmlTag.Meta("x-other", "a"))));
        services.AddUI(options => options.ConfigureHtmlShell(shell => shell
            .AddHeadTag(HtmlTag.Meta("x-twice", "same")).AddHeadTag(HtmlTag.Meta("x-other", "b"))));

        var tags = services.BuildServiceProvider().GetRequiredService<UIOptions>().HtmlShell.HeadTags;

        tags.Count(tag => tag.Attributes["name"] == "x-twice").Should().Be(1);
        tags.Count(tag => tag.Attributes["name"] == "x-other").Should().Be(2, "a tag that differs is another tag");
    }

    /// <summary>
    /// An assembly with one asset provider for <see cref="DynamicElement"/>, which a scan finds. Dynamic, so that the
    /// provider the test names explicitly is no type of an assembly it scans.
    /// </summary>
    private static Assembly AssemblyWithAProvider()
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("ScannedProviders"), AssemblyBuilderAccess.Run);
        var type = assembly.DefineDynamicModule("ScannedProviders").DefineType("ScannedProvider",
            TypeAttributes.Public | TypeAttributes.Class | TypeAttributes.Sealed, typeof(object),
            [typeof(IComponentAssetProvider<DynamicElement>)]);
        type.DefineDefaultConstructor(MethodAttributes.Public);
        var method = type.DefineMethod(nameof(IComponentAssetProvider<DynamicElement>.ConfigureAssets),
            MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot | MethodAttributes.Final,
            typeof(void), [typeof(AssetBuilder)]);
        method.GetILGenerator().Emit(OpCodes.Ret);
        type.DefineMethodOverride(method, typeof(IComponentAssetProvider<DynamicElement>).GetMethod(nameof(IComponentAssetProvider<DynamicElement>.ConfigureAssets))!);
        type.CreateType();
        return assembly;
    }

    /// <summary>The component the explicit and the scanned providers are both for.</summary>
    public sealed class ExplicitProvider : IComponentAssetProvider<DynamicElement>
    {
        public void ConfigureAssets(AssetBuilder assets) { }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnExplicitAssetProvider_WinsOverAScannedOne_WhicheverCallCameFirst(bool explicitFirst)
    {
        var scanned = AssemblyWithAProvider();
        var services = Services();
        Action<UIOptions> explicitCall = options => options.AddAssetProvider<ExplicitProvider>();
        Action<UIOptions> scanCall = options => options.ScanAssembly(scanned);
        services.AddUI(explicitFirst ? explicitCall : scanCall);
        services.AddUI(explicitFirst ? scanCall : explicitCall);

        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IComponentAssetProvider<DynamicElement>>().Should().BeOfType<ExplicitProvider>();
        Assert.Contains(scanned.GetTypes(), type => type.Name == "ScannedProvider");
    }

    [Fact]
    public void AScannedAssetProvider_IsRegistered_WhenNoOtherNamesTheService()
    {
        var services = Services();
        services.AddUI(options => options.ScanAssembly(AssemblyWithAProvider()));

        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IComponentAssetProvider<DynamicElement>>().GetType().Name.Should().Be("ScannedProvider");
    }

    [Fact]
    public void AnAssetProviderTheAppRegisteredItself_StandsOverTheScannedOneAndTheExplicitOne()
    {
        var own = new OwnProvider();
        var services = Services();
        services.AddSingleton<IComponentAssetProvider<DynamicElement>>(own);
        services.AddUI(options => options.ScanAssembly(AssemblyWithAProvider()).AddAssetProvider<ExplicitProvider>());

        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IComponentAssetProvider<DynamicElement>>().Should().BeSameAs(own);
    }

    private sealed class OwnProvider : IComponentAssetProvider<DynamicElement>
    {
        public void ConfigureAssets(AssetBuilder assets) { }
    }

    /// <summary>An app may register a <see cref="UIOptions"/> itself: that is no earlier call of <c>AddUI</c>, and the
    /// call that follows still registers what the server needs (#2366).</summary>
    [Fact]
    public async Task AUIOptionsTheAppRegisteredItself_IsNoEarlierCall_SoTheServerIsRegistered()
    {
        await using var app = await StartAsync(services =>
        {
            services.AddSingleton(new UIOptions());
            services.AddUI(options => options.ScanAssembly(typeof(AddUITwiceTests).Assembly));
        });

        app.Services.GetRequiredService<IServerActionRegistry>().GetAction(
            "eQuantic.UI.Server.Tests.AddUITwiceTests+TwiceActions/Ping").Should().NotBeNull();
        (await Post(app, PingBody)).Status.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ThePoweredByHeaderASecondCallTurnsOff_IsOnNoResponse()
    {
        await using var app = await StartAsync(services =>
        {
            services.AddUI(options => options.ScanAssembly(typeof(AddUITwiceTests).Assembly));
            services.AddUI(options => options.PoweredByHeader = false);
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
