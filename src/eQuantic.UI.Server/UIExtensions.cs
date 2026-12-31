using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using eQuantic.UI.Server.Assets;
using eQuantic.UI.Server.Client;
using eQuantic.UI.Server.Metadata;
using eQuantic.UI.Server.Authorization;
using eQuantic.UI.Server.Rendering;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace eQuantic.UI.Server;

/// <summary>
/// Extension methods for configuring eQuantic.UI in ASP.NET Core.
/// </summary>
public static class UIExtensions
{
    // Deterministic Build ID based on Assembly Timestamp
    // This allows browser caching to work across server restarts, 
    // invalidating only when the code actually changes.
    internal static readonly string BuildId = GetDeterministicBuildId();

    /// <summary>
    /// Whether a page of this server runs the dev loop, the error overlay and the hot-reload client: in
    /// Development, where the overlay installs, and wherever the server streams rebuilds. The server
    /// decides it and names the runtime that carries the loop in the page's import map, so a production
    /// page loads none of it and no client guesses (#1359).
    /// </summary>
    internal static bool ServesDevLoop(HttpContext context)
    {
        var environment = context.RequestServices.GetRequiredService<IWebHostEnvironment>();
        return environment.IsDevelopment()
            || context.RequestServices.GetRequiredService<UIOptions>().HotReloads(environment);
    }

    /// <summary>The SDK's version as this assembly was built, its source revision included: what the
    /// error overlay's report names (#1108).</summary>
    private static readonly string? SdkVersion = typeof(UIExtensions).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

    /// <summary>
    /// The id every served bundle carries in its URL, so a browser may cache it forever and still
    /// pick up a new one the moment it exists.
    /// <para>
    /// It has to move when the APP moves. Reading only this assembly's timestamp meant the id
    /// stayed frozen through every change a developer actually makes — their own pages — and the
    /// browser went on serving the JavaScript from before the edit: the page renders, the handlers
    /// are the old ones, and nothing says so. The app's assembly is written by the same build that
    /// writes the bundles, so the LATER of the two is the honest answer.
    /// </para>
    /// </summary>
    private static string GetDeterministicBuildId()
    {
        try
        {
            var stamps = new[] { Assembly.GetEntryAssembly(), typeof(UIExtensions).Assembly }
                .Select(assembly => assembly?.Location)
                .Where(location => !string.IsNullOrEmpty(location) && File.Exists(location))
                .Select(location => File.GetLastWriteTimeUtc(location!).Ticks)
                .ToArray();
            if (stamps.Length > 0) return stamps.Max().ToString("x");
        }
        catch { /* Fallback to random if file access fails */ }

        return Guid.NewGuid().ToString("N");
    }

    /// <summary>
    /// Adds UI services to the DI container, and is safe to call again, as ASP.NET Core's own <c>Add…</c> are (#2366): an
    /// app, and each library it uses, may call it with a lambda of its own.
    /// <para>
    /// A call finds the <see cref="UIOptions"/> an earlier call made and runs its lambda on that one object, as
    /// <c>AddMvcCore</c> finds the <c>ApplicationPartManager</c> its predecessor left, and makes one only when there is none.
    /// So the app's pages, a library's pages and every call's topics, origins and settings are one configuration, and
    /// the services registered once read it when they are first resolved, never when the call that registered them ran.
    /// The registrations a lambda adds (<see cref="UIOptions.RegisterServices"/>) run once, in the call that follows it.
    /// </para>
    /// <para>
    /// Every service an app may provide itself is registered with <c>TryAdd…</c>: one it registers before
    /// <c>AddUI</c> stands, and one it registers after replaces the SDK's. The authorization result handler is the
    /// exception that wraps, in every call: see <see cref="Authorization.NavigationAuthorizationResultHandler"/>.
    /// </para>
    /// </summary>
    public static IServiceCollection AddUI(this IServiceCollection services, Action<UIOptions>? configure = null)
    {
        // The marker an earlier call left, which is how it is told: the options an app registered itself are no call.
        var options = services.LastOrDefault(descriptor =>
            descriptor.ServiceType == typeof(AddUIRegistration) && !descriptor.IsKeyedService)
            ?.ImplementationInstance is AddUIRegistration earlier ? earlier.Options : null;
        var first = options is null;
        if (first)
        {
            options = new UIOptions();
            services.AddSingleton(new AddUIRegistration(options));
            // The one object every call writes to, read for what only the built app knows (its configuration, and the shell
            // a package writes from an option of its own) when it is first resolved, which the start does.
            services.AddSingleton(provider => options.Read(provider));
        }

        options!.Reopen();
        configure?.Invoke(options);

        // Execute package service registrations: the ones this call's lambda added, and none an earlier call ran.
        options.RunServiceRegistrations(services);

        // What is registered once, by the call that made the options: the registrations that cannot be TryAdd, a chain
        // of options, and the services that read the options only when they are resolved.
        if (first) RegisterServer(services, options);

        // A refused CLIENT NAVIGATION into a page that requires authorization is answered 401 or 403, which the router
        // acts on, instead of a challenge a fetch cannot follow (#673). The handler that answers it WRAPS the handler the
        // app registered before this call, so the app's own answers stand for every request
        // that is not a navigation; the framework's when there is none. Every call does it, and it leaves the handler
        // alone while the SDK's is the last one registered, so a handler the app registered between a library's call
        // and its own is wrapped too, and the refused navigation is answered 401 or 403 as ever (#673, #2383).
        NavigationAuthorizationResultHandler.Decorate(services);

        // What a call's lambda may have added, whichever call it is: the providers of the assemblies it scanned.
        RegisterAssetProviders(services, options);

        return services;
    }

    /// <summary>The registrations of the first <c>AddUI</c> call: see <see cref="AddUI"/>.</summary>
    private static void RegisterServer(IServiceCollection services, UIOptions options)
    {
        // Provenance on every response — a startup filter, so no Program.cs has to remember a
        // middleware call and even the static bundles carry it. See PoweredByHeader for why the
        // value is the name alone. It reads UIOptions.PoweredByHeader when the app starts.
        services.TryAddEnumerable(ServiceDescriptor.Transient<IStartupFilter, PoweredByHeader>());

        // The faces the app serves (#1055, #1056), one set the render and the font routes share: read at
        // the first request from the theme the app chose and the catalogs of the assemblies it scans, and
        // added to as pages name other families.
        services.TryAddSingleton(provider => ServedFonts.Of(options.Theme ?? PhotonTheme.Instance, options.AssembliesToScan,
            provider.GetService<ILoggerFactory>()?.CreateLogger("eQuantic.UI.Fonts")));
        // What every page links and no request changes (#2283): the stylesheet a page is drawn from, and the data of a
        // theme the runtime does not carry, answered from /_equantic/shell by the hash of their text.
        services.TryAddSingleton(provider => new ShellResources(provider.GetRequiredService<UIOptions>(), provider.GetRequiredService<ServedFonts>()));
        // The root the sections lived under before #2375, refused at start by name, so an app that kept it is told
        // where its settings went instead of losing them in silence.
        services.AddOptions<RetiredConfigurationRootOptions>().ValidateOnStart();
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<RetiredConfigurationRootOptions>, RetiredConfigurationRootValidator>());
        // The switches, which configuration says too (#2367), and the cookie the visitor's theme choice is kept in: the code's
        // word stands over the configuration's, in the options for the first and here for the second. A value the setting
        // cannot take stops the app at start, naming its key.
        services.AddOptions<UISwitches>().BindConfiguration(UIOptions.SectionName).ValidateOnStart();
        services.AddOptions<ThemeCookieOptions>()
            .BindConfiguration(ThemeCookieOptions.SectionName)
            .Configure(cookie =>
            {
                foreach (var configure in options.ThemeCookieConfigurations) configure(cookie);
            })
            .ValidateOnStart();
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<ThemeCookieOptions>, ThemeCookieOptionsValidator>());
        // The origins whose pages may call the app's actions besides its own host (#678): read from
        // configuration, added to in Program.cs, and checked at start, so a malformed one stops the app
        // instead of refusing the page it was written for.
        services.AddOptions<ServerActionsOptions>()
            .BindConfiguration(ServerActionsOptions.SectionName)
            .Configure(actions =>
            {
                foreach (var origin in options.ServerActionOrigins) actions.AllowedOrigins.Add(origin);
            })
            .ValidateOnStart();
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<ServerActionsOptions>, ServerActionsOptionsValidator>());
        // The same origins, for every other endpoint a page sends to: the uploads ask it (#1214).
        services.TryAddSingleton<AllowedRequestOrigins>();
        // The pages that may frame the app's pages and talk to them (#2078): read from configuration,
        // added to in Program.cs, checked at start, and handed to the browser in the page's
        // configuration, where IFrameHost compares every message's origin with them.
        services.AddOptions<FrameHostOptions>()
            .BindConfiguration(FrameHostOptions.SectionName)
            .Configure(hosts =>
            {
                foreach (var origin in options.FrameHostOrigins) hosts.AllowedOrigins.Add(origin);
            })
            .ValidateOnStart();
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<FrameHostOptions>, FrameHostOptionsValidator>());
        // The same origins as the page serves them: in its configuration, and in the header that lets
        // them alone frame it, with the policy on or off.
        services.TryAddSingleton<FrameHosts>();
        // A page that may talk to the app's pages has to be able to frame them: each one joins the
        // policy's frame-ancestors when the app turned the policy on, and FrameHosts writes them
        // alone when it did not.
        services.AddOptions<ContentSecurityPolicyOptions>()
            .Configure<IOptions<FrameHostOptions>>((policy, hosts) =>
            {
                foreach (var origin in hosts.Value.AllowedOrigins)
                    policy.FrameAncestors.Add(ServerActionOrigins.Normalize(origin) ?? origin);
            });
        // The assemblies are read when the registry is first resolved, after every call's ScanAssembly.
        services.TryAddSingleton<IServerActionRegistry>(_ =>
        {
            var registry = new ServerActionRegistry();

            // Scan registered assemblies
            foreach (var assembly in options.AssembliesToScan)
            {
                registry.ScanAssembly(assembly);
            }

            return registry;
        });

        // Add authorization service for Server Actions
        // TryAdd allows users to override with their own implementation
        services.TryAddSingleton<IServerActionAuthorizationService, ServerActionAuthorizationService>();
        // An action and a page are decided by the app's policy provider and evaluator, which ASP.NET Core
        // registers with AddAuthorization: an app that only marked an action [Authorize] never called it,
        // and its action would be refused for want of them. It adds what is missing and changes nothing
        // the app registered (#1320).
        services.AddAuthorization();

        // Add SSR rendering service
        services.TryAddSingleton<IServerRenderingService, ServerRenderingService>();
        // The server half of the light/dark hand, so a component whose constructor asks for it resolves
        // while its page is drawn. It is inert: the mode a page is drawn in is the request's
        // (RequestThemeMode), and a component reads it from its context.
        services.TryAddSingleton<eQuantic.UI.Primitives.IThemeController, SsrThemeController>();
        // The request's route, for a prefetch outside the tree (#1395), with the accessor it reads.
        services.AddRequestRoute();

        // The server half of the LANGUAGE hand (Track L D6). It reports the culture ASP.NET's own
        // middleware negotiated — a switcher rendering server-side must show the language the page
        // is actually in, and a component that resolves nothing has to guess.
        services.TryAddSingleton<eQuantic.UI.Primitives.ICultureController, SsrCultureController>();
        // Consent is read from the request's eq-consent cookie, so the server paints the same
        // answer the browser holds — see SsrConsent for why that is knowledge, not simulation.
        services.TryAddSingleton<eQuantic.UI.Primitives.IConsent, SsrConsent>();
        // The request's thread is the UI thread here: SetState runs inline, posted work runs now.
        services.TryAddSingleton<eQuantic.UI.Primitives.IUiDispatcher, SsrUiDispatcher>();

        // What a device capability IS during server rendering: absent — see AbsentCapabilities.
        // A page that takes a camera or the app's storage has to be CONSTRUCTIBLE here, or the one
        // page that does something is the one page a crawler never sees. TryAdd throughout, so an
        // app with a genuine server-side answer for any of them registers it and wins.

        services.TryAddSingleton<eQuantic.UI.Primitives.IAppStorage, AbsentCapabilities.Storage>();
        services.TryAddSingleton<eQuantic.UI.Primitives.ISecretStore, AbsentCapabilities.Storage>();
        services.TryAddSingleton<eQuantic.UI.Primitives.ITextClipboard, AbsentCapabilities.Clipboard>();
        services.TryAddSingleton<eQuantic.UI.Primitives.IPhotoLibrary, AbsentCapabilities.PhotoLibrary>();
        services.TryAddSingleton<eQuantic.UI.Primitives.IFilePicker, AbsentCapabilities.FilePicker>();
        services.TryAddSingleton<eQuantic.UI.Primitives.IFileSaver, AbsentCapabilities.FileSaver>();
        services.TryAddSingleton<eQuantic.UI.Primitives.IUploads, AbsentCapabilities.Uploads>();
        services.TryAddSingleton<eQuantic.UI.Primitives.ICamera, AbsentCapabilities.Camera>();
        services.TryAddSingleton<eQuantic.UI.Primitives.ILocation, AbsentCapabilities.Location>();
        services.TryAddSingleton<eQuantic.UI.Primitives.IMotionSensor, AbsentCapabilities.MotionSensor>();
        services.TryAddSingleton<eQuantic.UI.Primitives.IBiometrics, AbsentCapabilities.Biometrics>();
        services.TryAddSingleton<eQuantic.UI.Primitives.IPasskeys, AbsentCapabilities.Passkeys>();
        services.TryAddSingleton<eQuantic.UI.Primitives.IMaps, AbsentCapabilities.Maps>();
        services.TryAddSingleton<eQuantic.UI.Primitives.INetworkStatus, AbsentCapabilities.NetworkStatus>();
        services.TryAddSingleton<eQuantic.UI.Primitives.IAppLifecycle, AbsentCapabilities.AppLifecycle>();
        services.TryAddSingleton<eQuantic.UI.Primitives.IServerEvents, AbsentCapabilities.ServerEvents>();
        services.TryAddSingleton<eQuantic.UI.Code.ICodeServer, AbsentCapabilities.CodeServer>();
        services.TryAddSingleton<eQuantic.UI.Primitives.IAnalytics, AbsentCapabilities.Analytics>();
        services.TryAddSingleton<eQuantic.UI.Primitives.IClock, AbsentCapabilities.Clock>();
        services.TryAddSingleton<eQuantic.UI.Primitives.IFrameHost, AbsentCapabilities.FrameHost>();
        // What ends hot reload with the host's services, for a host disposed without being stopped (#1375).
        services.TryAddSingleton<HotReload.HotReloadLifetime>();
        services.TryAddSingleton<eQuantic.UI.Primitives.IFrameTicker, AbsentCapabilities.FrameTicker>();

        // Response compression (#1002, #2333). What every visitor receives alike (the runtime, the modules, the styles,
        // the pictures) is always compressed. What answers one visitor (a page's HTML, an action's JSON) is compressed
        // only when its request is anonymous: a page's answer may hold a secret beside text another site chose, and
        // compressed, its length gives the secret away (BREACH), but only to a request that carries the visitor's
        // credentials, since any other is one the other site could send itself. AnonymousAnswerCompression decides it
        // per response, over ASP.NET's own provider. The options list the assets alone: the answers are admitted by
        // that provider, so one that is not it decides by the list and never compresses an answer.
        services.AddResponseCompression(opts =>
        {
            opts.EnableForHttps = true;
            opts.MimeTypes = AnonymousAnswerCompression.SharedAssets;
        });
        services.TryAddSingleton(provider => new AmbientCredentials(
            provider.GetRequiredService<UIOptions>(), provider.GetService<IOptions<CookiePolicyOptions>>()?.Value));
        // ASP.NET's provider decides by media type alone, so it gives way to ours wherever it was registered, before
        // AddUI or by the call above; a provider of the app's own type is the app's decision, and stays.
        for (var i = services.Count - 1; i >= 0; i--)
        {
            if (services[i] is { IsKeyedService: false } descriptor
                && descriptor.ServiceType == typeof(IResponseCompressionProvider)
                && descriptor.ImplementationType == typeof(ResponseCompressionProvider))
                services.RemoveAt(i);
        }
        services.TryAddSingleton<IResponseCompressionProvider, AnonymousAnswerCompression>();
        // The copies a publish compressed once, beside each of the app's modules (#2338).
        services.TryAddSingleton<PublishedCopies>();
        // The compression has to be applied as well as registered, and the developer writes nothing for it:
        // it stands in front of the pipeline, so what the runtime's endpoint, the static files and a page
        // answer all pass through it (#1002). TryAddEnumerable, so a second AddUI adds nothing.
        services.TryAddEnumerable(ServiceDescriptor.Transient<IStartupFilter, ResponseCompressionFirst>());
        // Brotli at Optimal, its quality 4, never Fastest, its quality 1 (#2333): ASP.NET writes a response to its compression
        // in pieces of about 4 KB, and Brotli's fastest quality compresses each piece nearly afresh. On the benchmark's
        // documents, `/` left in 21,147 bytes at Fastest, 10,864 at Optimal and 15,759 in gzip, and `/grid` in 209,987 in
        // 4.8 ms at Fastest and 57,444 in 2.5 ms at Optimal. Gzip, which the pieces do not hurt, stays at its fastest: it
        // is the encoding of a browser that does not take Brotli. DocumentCompressionTests holds it.
        services.Configure<BrotliCompressionProviderOptions>(opts => opts.Level = CompressionLevel.Optimal);
        services.Configure<GzipCompressionProviderOptions>(opts => opts.Level = CompressionLevel.Fastest);
    }

    /// <summary>
    /// The asset providers the options name and the ones the scanned assemblies hold, on every call: a call's lambda may
    /// name more of either, and <c>TryAdd</c> leaves what an app or an earlier call registered.
    /// </summary>
    private static void RegisterAssetProviders(IServiceCollection services, UIOptions options)
    {
        // Explicit asset providers (AddAssetProvider<T>) take priority, whichever call named them: one replaces the
        // provider an earlier call's scan registered for the same service, and leaves one the app registered itself.
        foreach (var (serviceType, implType) in options.AssetProviders)
        {
            if (options.ScannedAssetProviders.Remove(serviceType))
                services.Replace(ServiceDescriptor.Singleton(serviceType, implType));
            else
                services.TryAddSingleton(serviceType, implType);
        }

        // Auto-register IComponentAssetProvider<T> implementations from scanned assemblies, where nothing is
        // registered for the service: not an explicit provider, not the app's own.
        var providerInterfaceBase = typeof(IComponentAssetProvider<>);
        foreach (var assembly in options.AssembliesToScan)
        {
            try
            {
                foreach (var type in assembly.GetTypes().Where(t => t is { IsAbstract: false, IsInterface: false }))
                {
                    foreach (var iface in type.GetInterfaces())
                    {
                        if (iface.IsGenericType && iface.GetGenericTypeDefinition() == providerInterfaceBase
                            && !services.Any(registered => registered.ServiceType == iface))
                        {
                            services.AddSingleton(iface, type);
                            options.ScannedAssetProviders.Add(iface);
                        }
                    }
                }
            }
            catch
            {
                // Skip assemblies that fail to load types
            }
        }
    }

    /// <summary>
    /// Declares a page's route HERE, beside every other endpoint, instead of on the page itself:
    /// <c>app.MapPage&lt;HomePage&gt;("/")</c>.
    /// <para>
    /// The attribute stays, and for a page whose route is part of what it IS — a 404, a login — it
    /// remains the better answer. This is for the rest: routes an app wants to read in one place,
    /// routes that differ between hosts, a page mounted at a path its own file has no business
    /// knowing. It is also the only way to route a page from an assembly you do not own.
    /// </para>
    /// <para>
    /// Call it before the request that needs it — which in practice means where every other
    /// endpoint is declared, in Program.cs. The route registers in all three places a route has to
    /// exist: the endpoint table, the SSR page index, and the client's table for SPA navigation. A
    /// route that only half-registers is worse than none, because the page serves and then the
    /// first client-side link to it reloads the whole document for no visible reason.
    /// </para>
    /// </summary>
    /// <param name="endpoints">The endpoint builder this page is registered on.</param>
    /// <param name="route">The pattern, ASP.NET style: <c>/docs/{slug}</c>.</param>
    /// <param name="title">The document title, as <c>[Page(Title = …)]</c> would give it.</param>
    public static IEndpointRouteBuilder MapPage<TPage>(
        this IEndpointRouteBuilder endpoints, string route, string? title = null)
        where TPage : class
    {
        var pageType = typeof(TPage);
        if (!typeof(IComponent).IsAssignableFrom(pageType)
            && !typeof(Primitives.UiComponent).IsAssignableFrom(pageType))
        {
            throw new ArgumentException(
                $"{pageType.Name} is not a page: it has to be a component (StatelessComponent, "
                + "StatefulComponent, or a write-once UiComponent).", nameof(TPage));
        }

        // A page declared inside a [ServerOnly] or a [RuntimeProvided] class, or an attribute, has no
        // module the browser can load, as the build writes none for its owner (#584): refused here,
        // where a [Page] of the same shape is left out of the route table, rather than served and
        // broken. The message names every owner TwinName.OwnersCross refuses: it listed the ones that
        // never reach the browser, and a [RuntimeProvided] one does, inside the runtime. An exception
        // class of the app's is no such owner: it is a class, with a module of its own (#611).
        if (!TwinName.OwnersCross(pageType))
        {
            throw new ArgumentException(
                $"{pageType.FullName} is declared inside a type the build writes no module for ([ServerOnly], "
                + "[RuntimeProvided] or an attribute), so it has none either: declare the page outside it.",
                nameof(TPage));
        }

        var options = endpoints.ServiceProvider.GetRequiredService<UIOptions>();
        options.DeclareRoute(route, pageType, title);

        // The same two endpoints a [Page] gets — the route, and its language-prefixed twin.
        // The page's own [Authorize] travels with it, wherever it is routed from (#673).
        foreach (var pattern in CultureEndpointPatterns(options, route))
            endpoints.MapGetAndHead(pattern, async context => await ServeAppShell(context, pageType, new DeclaredPage(title, null)))
                .WithPageAuthorization(pageType);
        return endpoints;
    }

    /// <summary>
    /// GET and HEAD at <paramref name="pattern"/>. HTTP defines HEAD as GET without the content (RFC
    /// 9110, section 9.3.2), and an uptime monitor, a link checker or a crawler asks with it: mapped
    /// for GET alone, a HEAD fell through to the fallback and every page answered 404 (#575). The
    /// handler is the GET's, and the server writes no body for a HEAD.
    /// </summary>
    private static IEndpointConventionBuilder MapGetAndHead(this IEndpointRouteBuilder endpoints, string pattern, RequestDelegate handler) =>
        endpoints.MapMethods(pattern, [HttpMethods.Get, HttpMethods.Head], handler).RunInTheServedCulture();

    /// <summary>
    /// The endpoints one page route answers at: itself, and — when the app declared language
    /// prefixes — the same route behind <c>{culture:culture}</c>. ONE constrained pattern rather
    /// than a literal endpoint per language: the <c>culture</c> constraint admits exactly the
    /// prefixes the app named (anything else is a 404, which is the whole reason to name them),
    /// and the platform's <c>RouteDataRequestCultureProvider</c> reads the bound value. The home
    /// route is the case worth naming — <c>/</c> under <c>pt-BR</c> is <c>/pt-BR</c>, not
    /// <c>/pt-BR/</c>, which would be a second URL for one page.
    /// </summary>
    private static IEnumerable<string> CultureEndpointPatterns(UIOptions options, string route)
    {
        yield return route;
        if (options.CultureRoutes is null) yield break;
        yield return route == "/" ? $"/{{{CultureRouteConstraint.Name}:{CultureRouteConstraint.Name}}}"
                                  : $"/{{{CultureRouteConstraint.Name}:{CultureRouteConstraint.Name}}}{route}";
    }

    /// <summary>
    /// The same routes for the CLIENT's table, with the prefixes spelled out. The browser's matcher
    /// accepts a constraint it does not know, so <c>{culture:culture}</c> there would take any
    /// segment and claim <c>/fr/pricing</c> for a page the server refuses; the literal list keeps
    /// the two matchers answering the same.
    /// </summary>
    private static IEnumerable<string> CultureClientPatterns(UIOptions options, string route)
    {
        yield return route;
        if (options.CultureRoutes is not { } map) yield break;
        foreach (var prefix in map.Prefixed)
            yield return route == "/" ? $"/{prefix}" : $"/{prefix}{route}";
    }

    /// <summary>
    /// Maps the route of every page the scanned assemblies declare with <c>[Page]</c>. <see cref="MapUI"/> calls it, and
    /// it is no call of the app's own: an app that called both mapped every page twice, which made every request to a
    /// route ambiguous.
    /// </summary>
    internal static IEndpointRouteBuilder MapPages(this IEndpointRouteBuilder endpoints)
    {
        var options = endpoints.ServiceProvider.GetRequiredService<UIOptions>();
        var registry = endpoints.ServiceProvider.GetRequiredService<IServerActionRegistry>();

        // Get all page routes from scanned assemblies
        foreach (var assembly in options.AssembliesToScan)
        {
            var pageTypes = assembly.GetTypes()
                .Where(t => t.GetCustomAttributes<PageAttribute>().Any() && TwinName.OwnersCross(t));

            foreach (var pageType in pageTypes)
            {
                var pageAttrs = pageType.GetCustomAttributes<PageAttribute>();
                
                foreach (var pageAttr in pageAttrs) 
                {
                    // The bare route, plus the constrained one when the app declared languages.
                    var declared = new DeclaredPage(pageAttr.Title, pageAttr.Description);
                    // The endpoint carries the page's TYPE: by its simple name, two pages of one name in
                    // two namespaces rendered as one (#514).
                    // And its [Authorize], as the endpoint's metadata: the app's authorization
                    // middleware refuses a request before the page is built (#673).
                    foreach (var route in CultureEndpointPatterns(options, pageAttr.Route))
                        endpoints.MapGetAndHead(route, async context => await ServeAppShell(context, pageType, declared))
                            .WithPageAuthorization(pageType);
                }
            }
        }

        // What every page links and no request changes (#2283), by the hash of its text: immutable, and compressed as
        // the rest of what every user receives alike. Public as the runtime is: a sign-in page under an app's fallback
        // policy is drawn from the same sheet.
        endpoints.MapGetAndHead(ShellResources.Route + "/{file}", async context =>
        {
            var resources = context.RequestServices.GetRequiredService<ShellResources>();
            var file = (string?)context.GetRouteValue("file") ?? "";
            // A culture's address another instance wrote from other ICU data is answered with this instance's file for that
            // culture, which is not the address's text and so is never kept (#2292).
            var (resource, cacheControl) = resources.Find(file) is { } found
                ? (found, "public, max-age=31536000, immutable")
                : (resources.CultureStandIn(file), "no-cache");
            if (resource is null)
            {
                context.Response.StatusCode = 404;
                return;
            }
            context.Response.ContentType = resource.ContentType;
            context.Response.Headers["Cache-Control"] = cacheControl;
            await context.Response.WriteAsync(resource.Text);
        }).AllowAnonymous();

        // A culture switch's format half (#471): what the culture a page switches to with no reload
        // formats with and what its calendar is called, written from .NET as the shell writes them
        // for a request in that culture, so a number reads after the switch as the server writes it
        // on the next request. A name that is no culture .NET knows is not found.
        endpoints.MapGetAndHead("/_equantic/culture/{name}.json", async context =>
        {
            var name = (string?)context.GetRouteValue("name");
            var account = context.RequestServices.GetRequiredService<UIOptions>().ServerAccountFormats;
            var document = string.IsNullOrEmpty(name) ? null : CultureBridge.FormatDocument(name, account);
            if (document is null)
            {
                context.Response.StatusCode = 404;
                return;
            }
            context.Response.ContentType = "application/json";
            context.Response.Headers["Cache-Control"] = "no-cache";
            await context.Response.WriteAsync(document);
        });

        // The faces the theme's stylesheet declares (#1055), by the hash of their bytes: immutable, and only
        // what the theme and the app's catalogs named, since a name is the only way in. Public as the
        // runtime is: a sign-in page under a fallback policy is set in them too.
        endpoints.MapGetAndHead("/_equantic/fonts/{name}", context =>
        {
            if (context.RequestServices.GetRequiredService<ServedFonts>().Find((string?)context.GetRouteValue("name") ?? "") is not { } font)
            {
                context.Response.StatusCode = 404;
                return Task.CompletedTask;
            }
            return SendFont(context, font);
        }).AllowAnonymous();

        // A face by its identity, an assembly and a resource (#1056): what a page the server rendered names
        // a face outside the theme's stylesheet by, with the hash of its bytes as its version, which every
        // instance answers by loading the assembly by its name (#1080), and what a page the browser builds
        // asks for, without the version, since it does not know the bytes' hash. Only a face an eQuantic
        // build embedded, or a file the theme serves (ServedFonts.Locate). Its own version is the file;
        // anything else is sent on to the URL a page names the file by, and the redirect is asked again
        // every time, so a new build's file is found under its new hash.
        endpoints.MapGetAndHead("/_equantic/fonts/{assembly}/{**resource}", context =>
        {
            if (context.RequestServices.GetRequiredService<ServedFonts>().Locate(
                (string?)context.GetRouteValue("assembly") ?? "", (string?)context.GetRouteValue("resource") ?? "") is not (var font, var url))
            {
                context.Response.StatusCode = 404;
                return Task.CompletedTask;
            }
            if (context.Request.Query["v"] == font.Version) return SendFont(context, font);
            context.Response.Headers["Cache-Control"] = "no-cache";
            context.Response.Redirect(url);
            return Task.CompletedTask;
        }).AllowAnonymous();

        // The tab's icon at the address every browser and every crawler asks for, whatever a page
        // links (#1240): the favicon.ico the build wrote from the app's icon. An app's own favicon.ico
        // wins, wherever its web root has it, a referenced project's static web assets included: with
        // minimal hosting the routing runs before UseStaticFiles, and the static files serve nothing a
        // route matched, so this route answers from the same file provider they read. Under
        // MapStaticAssets, where the file is an endpoint too, this one's order is after it rather than
        // beside it, which routing would refuse as ambiguous. Not immutable: the address never changes
        // and the icon may, so a browser asks again daily.
        endpoints.MapGetAndHead("/favicon.ico", async context =>
        {
            if (Icons(context).Favicon is not { } favicon)
            {
                context.Response.StatusCode = 404;
                return;
            }
            context.Response.ContentType = "image/x-icon";
            context.Response.Headers["Cache-Control"] = "public, max-age=86400";
            await context.Response.SendFileAsync(favicon);
        }).AllowAnonymous().WithOrder(1);

        // The runtime's set (#2196): the core, the dev runtime and the modules the core does not carry, each under ONE
        // URL, a folder named by the hash of the set's files. The hash comes from the build that wrote the set and
        // changes with the SDK, never with an app's build, so a module has the same URL before and after a hot reload and
        // its lowering registers once per document. Immutable, and answered with the copy the build that wrote the set
        // compressed once, at the best level of the encoding the browser prefers (#2338): the core leaves in about 165 KB of
        // Brotli, where compressing it as each request is answered sent 194 KB.
        // The folder is a literal route, as the old runtime's were: a pattern would match as broadly as
        // /_equantic/{name}.js below, and the two would be ambiguous.
        endpoints.MapGetAndHead(ServedRuntimeSet.Route + "/{set}/{**file}", async context =>
        {
            var set = ServedRuntimeSet.Current;
            var file = (string?)context.GetRouteValue("file") ?? string.Empty;
            var environment = context.RequestServices.GetRequiredService<IWebHostEnvironment>();
            if ((string?)context.GetRouteValue("set") != set.Hash
                || !set.Serves(file, environment.IsDevelopment(), ServesDevLoop(context)))
            {
                context.Response.StatusCode = 404;
                return;
            }
            var encodings = set.EncodingsOf(file);
            var encoding = CompressedCopies.Preferred(context.Request, encodings);
            using var stream = set.Open(file, encoding);
            if (stream is null)
            {
                context.Response.StatusCode = 404;
                return;
            }
            context.Response.ContentType = file.EndsWith(".map", StringComparison.Ordinal) ? "application/json" : "application/javascript";
            context.Response.Headers["Cache-Control"] = file.EndsWith(".map", StringComparison.Ordinal)
                ? "no-cache"
                : "public, max-age=31536000, immutable";
            if (encodings.Count > 0)
            {
                CompressedCopies.Describe(context.Response, encoding);
                context.Response.ContentLength = stream.Length;
            }
            await stream.CopyToAsync(context.Response.Body);
        })
        // The SDK's own code is public: a sign-in page under an app's fallback policy has to load it
        // to come alive (#673). What a page may show is the page's route's to decide.
        .AllowAnonymous();

        // Debug/Fallback: Manually serve component files if StaticFiles misses them
        endpoints.MapGetAndHead("/_equantic/{name}.js", async context =>
        {
            var name = (string?)context.GetRouteValue("name");
            var environment = context.RequestServices.GetRequiredService<IWebHostEnvironment>();
            var path = AssetPaths.Resolve(Path.Combine(environment.WebRootPath, "_equantic"), name, ".js");
            // Not under the web root: the local directory, as a development run lays it out, and only in
            // Development, where it is the build the developer is running. Found there, the module is
            // served as one found under the web root is, and its status is 200: a browser refuses to
            // run a module answered 404 (#1296).
            var localPath = environment.IsDevelopment()
                ? AssetPaths.Resolve(Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "_equantic"), name, ".js")
                : null;
            var found = path is not null && File.Exists(path) ? path
                : localPath is not null && File.Exists(localPath) ? localPath
                : null;

            if (found is not null)
            {
                context.Response.ContentType = "application/javascript";
                // Hot reload rewrites fixed-name bundles in place, and the build id in their URL is
                // the process's — immutable caching would pin the browser to the pre-edit code
                // forever. A rebuilding app revalidates; any other stays immutable.
                var hotReloads = context.RequestServices.GetRequiredService<UIOptions>()
                    .HotReloads(context.RequestServices.GetRequiredService<IWebHostEnvironment>());
                context.Response.Headers["Cache-Control"] = hotReloads
                    ? "no-cache"
                    : "public, max-age=31536000, immutable";
                // A publish leaves each module compressed at the best level beside it, and the module is answered with that
                // copy (#2338). A build that is not published has none, and is compressed as it is answered.
                var encodings = context.RequestServices.GetRequiredService<PublishedCopies>().Of(found);
                var encoding = CompressedCopies.Preferred(context.Request, encodings);
                if (encodings.Count > 0) CompressedCopies.Describe(context.Response, encoding);
                await context.Response.SendFileAsync(encoding is null ? found : PublishedCopies.Path(found, encoding));
            }
            else
            {
                context.Response.StatusCode = 404;
                // Plain text, and only Development says where it looked: the paths are the server's
                // own, and this route serves anyone, so no other environment writes back what the
                // request named (#1296).
                if (path is not null && environment.IsDevelopment())
                {
                    context.Response.ContentType = "text/plain; charset=utf-8";
                    await context.Response.WriteAsync($"Component {name} not found at {path} or {localPath}");
                }
            }
        }).AllowAnonymous();

        // Debug/Fallback: serve component source maps so C# breakpoints bind — including on pages reached
        // via client-side (SPA) navigation, where the page bundle is dynamically imported. Without this,
        // the `.js` loads but its `.js.map` 404s and the debugger can't map back to C#. Not cached
        // immutably (the map URL carries no version query, so a stale map must be revalidated).
        endpoints.MapGetAndHead("/_equantic/{name}.js.map", async context =>
        {
            var name = (string?)context.GetRouteValue("name");
            var webRoot = context.RequestServices.GetRequiredService<IWebHostEnvironment>().WebRootPath;
            var candidates = new[]
            {
                AssetPaths.Resolve(Path.Combine(webRoot, "_equantic"), name, ".js.map"),
                AssetPaths.Resolve(Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "_equantic"), name, ".js.map"),
            };
            var mapPath = candidates.FirstOrDefault(candidate => candidate is not null && File.Exists(candidate));

            if (mapPath != null)
            {
                context.Response.ContentType = "application/json";
                context.Response.Headers["Cache-Control"] = "no-cache";
                await context.Response.SendFileAsync(mapPath);
            }
            else
            {
                context.Response.StatusCode = 404;
            }
        }).AllowAnonymous();

        return endpoints;
    }

    /// <summary>
    /// Maps the UI fallback route to serve the SPA HTML shell.
    /// Includes mapping of pages, runtime assets, and the endpoints the browser calls: the Server Actions, and the
    /// uploads' and the server events' when the app configured them. The app writes no other call for them to be
    /// answered, and they run after every middleware it wrote.
    /// <para>
    /// The Server Actions are posted to <c>/api/_equantic/actions</c>, a path the SDK reserves: a route of the app's own
    /// at the same path makes every request to it ambiguous, and <c>MapUI</c> on a route group takes the group's prefix,
    /// while the browser still posts to the fixed path.
    /// </para>
    /// </summary>
    public static IEndpointRouteBuilder MapUI(this IEndpointRouteBuilder endpoints)
    {
        var options = endpoints.ServiceProvider.GetRequiredService<UIOptions>();

        // Phase 3 hot reload — in Development and under dotnet watch, unless the app says: watch
        // sources, re-run the SDK's eqc target, notify browsers over SSE (the runtime replays live
        // state after the reload).
        var environment = endpoints.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>();
        if (options.HotReloads(environment))
        {
            var hotReload = new HotReload.HotReloadService(environment.ContentRootPath);
            hotReload.Start();
            // Its lifetime is the app's. dotnet watch stops an app it restarts with SIGTERM to that
            // process alone, and a rebuild still running would go on writing the files the restart's
            // own build writes.
            endpoints.ServiceProvider.GetRequiredService<IHostApplicationLifetime>()
                .ApplicationStopping.Register(hotReload.Dispose);
            // And with the host's services, since disposing a host does not stop it: a host disposed
            // unstopped kept watching its root and kept its compiler (#1375).
            endpoints.ServiceProvider.GetRequiredService<HotReload.HotReloadLifetime>().Hold(hotReload);
            endpoints.MapGet("/_equantic/hmr", hotReload.HandleClient).AllowAnonymous();
        }

        if (environment.IsDevelopment())
        {
            // The runtime's maps (#1108) are answered by the set's own route above, in Development alone: a frame inside the
            // SDK leads to the SDK's C# where eqc transpiled it and to the runtime's module elsewhere.

            // The stage-one source maps (TS intermediate → C#, C# text embedded) for the error
            // overlay's second hop, mapped where the overlay installs, in Development alone: the
            // maps carry the app's C#, and a run under dotnet watch in another environment streams
            // rebuilds without serving its source. Name-only — no separators survive the check, so
            // nothing above obj/eQuantic/ts is reachable.
            endpoints.MapGet("/_equantic/src-map/{name}", async context =>
            {
                var name = context.Request.RouteValues["name"] as string ?? "";
                var valid = name.EndsWith(".ts.map", StringComparison.Ordinal)
                    && !name.Contains('/') && !name.Contains('\\') && !name.Contains("..");
                var path = valid
                    ? Path.Combine(environment.ContentRootPath, "obj", "eQuantic", "ts", name)
                    : null;
                if (path is null || !File.Exists(path))
                {
                    context.Response.StatusCode = 404;
                    return;
                }
                context.Response.ContentType = "application/json";
                context.Response.Headers.CacheControl = "no-cache";
                await context.Response.SendFileAsync(path);
            }).AllowAnonymous();
        }

        // The Server Actions' endpoint, beside the uploads' and the events' that the package configurations below map.
        // An endpoint and not a middleware, so it runs after every middleware the app wrote, wherever it put
        // UseAuthentication, UseAuthorization and UseRequestLocalization, and the app writes no call of its own for it.
        // It is anonymous to ASP.NET Core's authorization middleware ON PURPOSE, as theirs are: each action is decided
        // by the SDK's rule (IServerActionAuthorizationService, the app's fallback policy standing for an action that names
        // no requirement), where a method's [Authorize] closes its component's [AllowAnonymous] and the middleware would
        // open the endpoint. The endpoint is one for every action, so no metadata on it can say which one a body names.
        // It carries no antiforgery metadata either: it takes a JSON body and refuses another content type and another
        // site before reading it (#678, #1291), which is the defence a form token gives a form, and the app's
        // UseAntiforgery passes it.
        // The authorization service is built per request, by the endpoint, and never here: one that reads the request in
        // its constructor, or holds what only an asynchronous scope can dispose, is built only inside a request. One that
        // cannot be built answers the action a JSON 500, and in Development builder.Build() has already refused it.
        var actions = ActivatorUtilities.CreateInstance<ServerActionsEndpoint>(endpoints.ServiceProvider);
        endpoints.MapPost(ServerActionsEndpoint.Path, actions.HandleAsync).AllowAnonymous().RunInTheServedCulture();

        // Apply package endpoint configurations
        foreach (var configuration in options.EndpointConfigurations)
        {
            configuration(endpoints);
        }

        // Ensure all page routes and assets are mapped
        endpoints.MapPages();

        endpoints.MapFallback(async context =>
        {
            // An unknown route IS a 404, and the status code says so unconditionally — a 200 that
            // merely looks like a 404 teaches every crawler and monitor that the page exists.
            // ServeAppShell(null) then resolves options.NotFoundPageType (registered by
            // ScanAssembly when the app declares a `[Page("/404")]`) and boots that page as the
            // content; absent one, the shell boots and the runtime paints its styled default.
            context.Response.StatusCode = 404;
            await ServeAppShell(context, null, null);
        }).RunInTheServedCulture();

        return endpoints;
    }

    /// <summary>The head links for the generated icon set — empty when an app declared no icon.</summary>
    /// <summary>
    /// A face's bytes, immutable, since every URL that answers them names their hash. Compressed once when
    /// it was read, and sent so to a browser that takes Brotli, which every current one does: the app's own
    /// response compression is not relied on, since no middleware of it runs unless the app adds one.
    /// </summary>
    private static async Task SendFont(HttpContext context, ServedFont font)
    {
        var encoding = CompressedCopies.Preferred(context.Request, [CompressedCopies.Brotli]);
        var body = encoding is null ? font.Bytes : font.Brotli;
        context.Response.ContentType = font.ContentType;
        CompressedCopies.Describe(context.Response, encoding);
        context.Response.ContentLength = body.Length;
        context.Response.Headers["Cache-Control"] = "public, max-age=31536000, immutable";
        await context.Response.Body.WriteAsync(body);
    }

    private static IReadOnlyList<string> GeneratedIconTags(HttpContext context) => Icons(context).Tags;

    /// <summary>
    /// What the app's web root holds of its icon: the links every page carries, and the file that
    /// answers <c>/favicon.ico</c>. Read through the web root's file provider, the one UseStaticFiles
    /// reads, so a file a referenced project contributes as a static web asset counts as the app's own.
    /// </summary>
    private sealed record IconSet(IReadOnlyList<string> Tags, IFileInfo? Favicon)
    {
        public static readonly IconSet None = new([], null);
    }

    private static IconSet Icons(HttpContext context)
    {
        var files = context.RequestServices.GetService<IWebHostEnvironment>()?.WebRootFileProvider;
        return files is null ? IconSet.None : IconSets.GetValue(files, ReadIcons);
    }

    private static IconSet ReadIcons(IFileProvider files)
    {
        IFileInfo? Find(string path) => files.GetFileInfo(path) is { Exists: true, IsDirectory: false } file ? file : null;
        var own = Find("favicon.ico");
        var built = Find("_equantic/icons/favicon.ico");

        // The tab's 16, 32 and 48 in one file at the root (#1240), 180 is what iOS Safari pins to a
        // home screen, and the manifest carries the install icons — each answers a different
        // question, so each gets its own link. The root's favicon is linked whichever file answers
        // it, and the sizes are the built file's, so an app's own favicon.ico is linked without them.
        var tags = new List<string>();
        if ((own ?? built) is not null)
        {
            var link = HtmlTag.Link("icon", "/favicon.ico");
            tags.Add((own is null ? link.Attr("sizes", "16x16 32x32 48x48") : link).Render(nonce: null));
        }
        if (Find("_equantic/icons/apple-touch-icon.png") is not null)
            tags.Add(HtmlTag.Link("apple-touch-icon", "/_equantic/icons/apple-touch-icon.png").Render(nonce: null));
        if (Find("_equantic/icons/site.webmanifest") is not null)
            tags.Add(HtmlTag.Link("manifest", "/_equantic/icons/site.webmanifest").Render(nonce: null));
        return new IconSet(tags, own ?? built);
    }

    /// <summary>
    /// Read once per web root's file provider: the icon set is a build output and cannot change under
    /// a running app. Keyed by the PROVIDER rather than per process, since a process may host more
    /// than one app and the first one asked answered for all of them, and rather than by the root's
    /// path, which two hosts can share with different providers. Weak, so a stopped host's entry goes
    /// with its provider.
    /// </summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<IFileProvider, IconSet> IconSets = new();

    /// <summary>
    /// The header a CLIENT NAVIGATION sends. The request goes to the target URL itself rather than
    /// to some side channel, which is the whole reason this works: route params, query values and
    /// the page's own resolution are the ones a full load would have, because it IS the same route.
    /// </summary>
    internal const string NavigationHeader = "X-EQ-Navigate";

    /// <summary>
    /// What a route's document says about its page before the page speaks, the same for a full load
    /// and a client navigation: the app's defaults, then what the route declares, then its translation
    /// group, each winning over the one before by key. What the page says itself
    /// (<see cref="AdoptPageMetadata"/>) goes on top.
    /// <para>
    /// The route's title used to be applied after the page, and only when the metadata had none, which
    /// the app's default title always filled, so no page ever got it; and a navigation never looked at
    /// it, answering with the app's title over the one the client had just set from its route table.
    /// </para>
    /// </summary>
    private static MetadataCollection PageMetadata(HttpContext context, UIOptions options, DeclaredPage? declared)
    {
        var shell = options.HtmlShell;
        var metadata = new MetadataCollection { Title = shell.Title };
        foreach (var tag in shell.DefaultMetadata.Tags) metadata.AddOrUpdate(tag);
        var seo = new SeoBuilder(metadata);
        if (!string.IsNullOrEmpty(declared?.Title)) seo.Title(declared.Title);
        if (!string.IsNullOrEmpty(declared?.Description)) seo.Description(declared.Description);
        // The translation group, BEFORE the page speaks: an app-wide policy is a default, and a page
        // with something better to say (a slug that is not a translation of this one) writes its own
        // Alternate and wins by key.
        AddAlternateLinks(context, options, seo);
        return metadata;
    }

    /// <summary>What the page says of itself (<c>IHandleMetadata</c>), over everything before it.</summary>
    private static void AdoptPageMetadata(MetadataCollection metadata, MetadataCollection? page)
    {
        if (page is null) return;
        if (!string.IsNullOrEmpty(page.Title)) metadata.Title = page.Title;
        foreach (var tag in page.Tags) metadata.AddOrUpdate(tag);
    }

    /// <summary>
    /// What a client navigation needs and could not get: the page's SERVER DATA and its METADATA.
    /// <para>
    /// A link used to swap the component and nothing else — no prefetch ran, so every navigated-to
    /// page rendered its empty state, and the head kept the previous document's title and canonical.
    /// Both are the same moment of the lifecycle: the things the server does around a page that the
    /// client never repeated.
    /// </para>
    /// <para>
    /// It runs the same code the shell runs, minus the DRAWING: prefetch, then metadata, from the
    /// request's own services, in one order and described in one place. Skipping the markup is what
    /// makes this cheap enough for the router to warm a page on hover — a tree build per hovered
    /// link would cost more than the round trip it saves.
    /// </para>
    /// </summary>
    /// <summary>The modules a page is drawn from: its own, and the app's layout's (#1782), each by the name eqc writes it
    /// under. By its class's own name, the index knew no page inside another class and none that takes a <c>$</c>, and its
    /// document carried the whole catalog.</summary>
    private static IReadOnlyCollection<string>? ModulesOf(Type? page, UIOptions options) =>
        page is null ? null : options.Layout is { } layout ? [TwinName.OfType(page), TwinName.OfType(layout)] : [TwinName.OfType(page)];

    private static async Task ServePageState(HttpContext context, Type? page, DeclaredPage? declared)
    {
        context.Response.ContentType = "application/json; charset=utf-8";
        // The answer to a navigation says so, with the header the request carried, whatever its
        // status: a page that answers 404 for content that does not exist still sends its title, its
        // head and its state, and the client applies them as a full load of it shows them. Read off
        // the status alone, the payload was dropped, and the previous page's head stayed.
        context.Response.Headers[NavigationHeader] = "1";

        // The document's metadata FIRST: the app's and the route's need nothing prepared, so a page
        // the server does not render (SSR off, a page that turns it off, a prefetch that failed)
        // still answers the title and the head a full load of it writes. It answered `{}`, and the
        // previous page's description and canonical stayed.
        var options = context.RequestServices.GetRequiredService<UIOptions>();
        var metadata = PageMetadata(context, options, declared);
        var prepared = await PreparedOrNull(context, options, page);
        if (prepared is not null)
        {
            // The page's own answer travels too — a route that matched while its content did not
            // exist says so to a client navigation the same way it says it to a full load.
            if (prepared.StatusCode != StatusCodes.Status200OK)
                context.Response.StatusCode = prepared.StatusCode;
            AdoptPageMetadata(metadata, prepared.Metadata);
        }
        LocalizeCanonical(context, options, metadata);

        var payload = new StringBuilder("{");
        // The page this server resolved for the URL, by its module's name, as the document names it: the
        // browser's router chose its own, and says so when the two differ (#1778).
        if (page is not null) payload.Append("\"page\":").Append(JsonSerializer.Serialize(TwinName.OfType(page))).Append(',');
        payload.Append("\"title\":").Append(JsonSerializer.Serialize(metadata.Title));
        payload.Append(",\"head\":").Append(JsonSerializer.Serialize(metadata.RenderTags()));
        if (prepared?.SerializedState is { Length: > 0 } state)
            payload.Append(",\"state\":").Append(state);
        // The strings the page reads, which the document navigated from was not handed (#1782). The
        // layout's are already in the browser.
        if (page is not null
            && CultureBridge.PageStrings(context, System.Globalization.CultureInfo.CurrentUICulture, [TwinName.OfType(page)]) is { } strings)
            payload.Append(",\"strings\":").Append(strings);
        payload.Append('}');
        await context.Response.WriteAsync(payload.ToString());
    }

    /// <summary>
    /// The page's server-side moment without its drawing (prefetch, then its own metadata), or null
    /// where there is none: SSR off, no page, or a preparation that failed. A navigation must not be
    /// able to 500 the app: without the payload's state the page renders its empty state, which is
    /// exactly where it was before this endpoint existed.
    /// </summary>
    private static async Task<ServerRenderResult?> PreparedOrNull(HttpContext context, UIOptions options, Type? page)
    {
        var rendering = page is null || !options.ServerRendering
            ? null
            : context.RequestServices.GetService<IServerRenderingService>();
        if (rendering is null) return null;
        try
        {
            var result = await rendering.PreparePageAsync(page!, context);
            return result.Success ? result : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// A bare URL asked for in a PREFIXED language goes to its prefixed address: the language the
    /// middleware negotiated for the request — the cookie the switcher writes, Accept-Language —
    /// becomes the URL, so what a reader sees, shares and bookmarks always names its language.
    /// 302, not 301: the preference is the reader's, and it changes. A URL that already carries a
    /// segment is left alone, and so is the default culture, which has none.
    /// </summary>
    internal static bool RedirectToLanguageUrl(HttpContext context, UIOptions options)
    {
        if (options.CultureRoutes is not { } map) return false;
        var culture = System.Globalization.CultureInfo.CurrentUICulture.Name;
        if (map.IsDefault(culture) || map.SegmentFor(culture).Length == 0) return false;

        var path = context.Request.Path.HasValue ? context.Request.Path.Value! : "/";

        // The PATH decides whether the URL already names its language, and the route values do not.
        // This asked `RouteValues.ContainsKey("culture")`, which is only there when a culture-prefixed
        // route MATCHED — and a request that matched nothing at all, which is every 404, carries no
        // route values however plainly its path starts with /pt-BR. So an unknown path in a prefixed
        // language was redirected to PathFor(culture, path), which for an already-prefixed path is
        // that same path: six of seven languages had no 404 page at all, only a redirect to itself
        // until the browser gave up with ERR_TOO_MANY_REDIRECTS.
        if (!map.IsDefault(map.Split(path).Culture)) return false;

        // The path as a URL writes it: a decoded one holds what a header cannot carry, and a page whose
        // address has an accent answered 500 instead of its redirect (#1296).
        var target = map.PathFor(culture, context.Request.Path.ToUriComponent()) + context.Request.QueryString;
        // Only ever to this app: the target starts with the language's segment, so it is a path of this
        // origin, and the guard says so where a reader, and an analyzer, can see it (#1296).
        if (!IsLocalPath(target)) return false;
        context.Response.Redirect(target, permanent: false);
        return true;
    }

    /// <summary>Whether a redirect target is a path of this origin: rooted, and neither protocol-relative
    /// (<c>//</c>) nor a backslash a browser reads as one (<c>/\</c>), so it names no other host. The rule
    /// of ASP.NET Core's own local redirect.</summary>
    internal static bool IsLocalPath(string target) =>
        target.Length > 0 && target[0] == '/'
        && (target.Length == 1 || (target[1] != '/' && target[1] != '\\'));

    private static async Task ServeAppShell(HttpContext context, Type? page, DeclaredPage? declared)
    {
        // Never stored, by the browser or by any cache between it and the server, and said here once
        // for both answers of a page's route: the document carries what this visitor's cookies chose
        // (theme, density, culture) and the page's own state, and so does the data a navigation asks
        // for. The next visitor's is not this one's. The document went with no Cache-Control at all,
        // so a CDN rule that caches HTML served one visitor's prefetched data to the next (#1288).
        context.Response.Headers.CacheControl = "no-store";

        // A client navigation asks the same route for the page's data instead of a document.
        if (context.Request.Headers.ContainsKey(NavigationHeader))
        {
            await ServePageState(context, page, declared);
            return;
        }

        var options = context.RequestServices.GetRequiredService<UIOptions>();
        if (RedirectToLanguageUrl(context, options)) return;

        var shell = options.HtmlShell;
        // The request's nonce, on every script and style the shell writes (#1266): the template's
        // own, the app's head tags and CSS, and the page's assets. Only where a policy reads it: with
        // none written, the attribute admitted nothing and was sent on every element (#2283).
        var policy = context.RequestServices.GetService<ContentSecurityPolicy>();
        var nonce = policy is null ? null : ShellNonce.Of(context);
        // The head tags rendered for THIS request: the HtmlShell is a singleton, so this list is the
        // request's own, and what the page adds below never reaches the next request.
        var headTags = shell.HeadTags.Select(tag => tag.Render(nonce)).ToList();

        // The theme's stylesheet, on EVERY page: the theme the app chose (options.UseTheme), or
        // Photon's, the one the browser runtime falls back to. It carries the document's rules and
        // every variable the lowered markup names, so a page whose app chose no theme is drawn from
        // one rather than left to the browser's defaults with variables nothing defines. The
        // template writes it before the app's own CSS, so an app's rule wins every tie with it. It is
        // the same for every page and every visitor, so an app may choose to link it once the browser
        // has it (ShellResources, #2283, #2298).
        //
        // The mode THIS request paints in: what the visitor last chose, or the app's declared
        // default when they have not chosen. The cookie is written by the browser's own controller
        // on a toggle (see WebThemeController) — no round trip, and the server can read it, which
        // localStorage would never let it do. This is what removes the flash: the very first byte
        // already carries the right mode, instead of the default arriving and hydration correcting
        // it in front of the reader.
        var requestedMode = RequestThemeMode.Of(context, options);
        // The faces the theme and the app's catalogs ship are declared in it, and their files preloaded here.
        var fonts = context.RequestServices.GetRequiredService<ServedFonts>();
        var resources = context.RequestServices.GetRequiredService<ShellResources>();
        // In the head, so the first paint waits for nothing; linked only when the app chose to link it and the request's
        // cookie says the browser's cache holds it (#2298).
        var style = resources.StyleFor(context, requestedMode);

        // A CHOSEN theme also crosses as data, into window.__EQ_THEME__, so boot can setPhotonTheme
        // before hydration and the client's re-renders resolve the colours and shapes the server
        // rendered. Photon's, chosen or not, the runtime already carries, so nothing crosses for it.

        // Track L D4/D5: the request's culture rides the shell — <html lang> for assistive tech
        // (pronunciation follows it), and window.__EQ_CULTURE__ with the ACTIVE catalog inlined, so the
        // client writes every number and date as the server wrote them and resolves exactly the strings
        // it rendered, before hydration. The format culture travels on every page, catalog or not
        // (#471): a named culture's data as the file the shell links for it, and the data of a culture
        // the app changed written into __EQ_CULTURE__ (#2292). The culture itself is ASP.NET's answer
        // (RequestLocalization when the app wired it, the process default otherwise) — the SDK
        // only reads the statics, per the plan.
        var uiCulture = System.Globalization.CultureInfo.CurrentUICulture;
        var formatCulture = System.Globalization.CultureInfo.CurrentCulture;
        var htmlLang = uiCulture.Name.Length > 0 ? uiCulture.Name : "en";
        // Which way the page reads, beside its language and from the same culture (#1568): every start
        // and end the realizer writes is logical CSS, so this one attribute mirrors the page.
        var htmlDir = uiCulture.TextInfo.IsRightToLeft ? "rtl" : "ltr";

        // The app icon the SDK generated, linked without the app saying so. Stating it once — in
        // Assets/ — and having it appear in the tab, on a pinned home screen and in the install
        // manifest is the whole point; asking an author to also write four <link> tags would be
        // handing back the work we just took.
        headTags.AddRange(GeneratedIconTags(context));

        // What the document says before the page speaks (PageMetadata), restarted for an error page.
        var metadata = PageMetadata(context, options, declared);

        // Attempt SSR if page name is provided and SSR is enabled
        // The placeholder a page shows until its module mounts, when the server does not render it:
        // the class boot.ts writes too, styled by the theme's stylesheet.
        var ssrContent = "<div class=\"eq-loading\">Loading...</div>";
        // The page's paint servers, if it drew any — see GradientSink for why they are not inside
        // each drawing any more.
        string? vectorDefs = null;
        var ssrEnabled = false;
        // Whether rendering was attempted and BROKE, which is the only case the app's error page
        // answers. A page that opted out of server rendering shows its placeholder instead.
        var ssrFailed = false;
        string? serializedState = null;

        // ONE adoption for BOTH doors to the same page: the mapped route, and the fallback every
        // URL that matched nothing comes through. They were two copies of this and drifted — the
        // fallback quietly kept neither the payload nor the assets, so a not-found page that loads
        // its branding served it and then hydrated blank, unstyled. A local function instead of a
        // second copy, because the next thing a render result carries has one place to be adopted.
        void AdoptSsr(Rendering.ServerRenderResult adopted)
        {
            ssrContent = adopted.Html!;
            vectorDefs = adopted.VectorDefs;
            ssrEnabled = true;
            serializedState = adopted.SerializedState;

            AdoptPageMetadata(metadata, adopted.Metadata);

            // The page's atomic CSS rides here. Without it the fallback served the right markup
            // with none of its classes defined.
            if (adopted.Assets != null)
            {
                foreach (var tag in adopted.Assets.RenderTags(nonce))
                {
                    if (!headTags.Contains(tag))
                        headTags.Add(tag);
                }
            }
        }

        if (page != null && options.ServerRendering)
        {
            var renderingService = context.RequestServices.GetService<IServerRenderingService>();
            if (renderingService != null)
            {
                try
                {
                    var result = await renderingService.RenderPageAsync(page, context);
                    ssrFailed = result.Failed;
                    if (result.Success && result.Html != null)
                    {
                        AdoptSsr(result);

                        // What the PAGE asked to answer with (IHandleStatus). A route that matched
                        // while its content did not exist renders the right thing for a reader and
                        // must not tell every machine the request succeeded — a crawler would index
                        // the empty page and a link checker would call the site healthy.
                        //
                        // This one stays HERE and not in AdoptSsr: the fallback's status is already
                        // 404 from the endpoint, and a page answering 200 must not raise it back.
                        if (result.StatusCode != StatusCodes.Status200OK)
                            context.Response.StatusCode = result.StatusCode;
                    }
                }
                catch (Exception ex)
                {
                    ssrFailed = true;
                    var logger = context.RequestServices.GetService<ILogger<UIOptions>>();
                    logger?.LogWarning(ex, "SSR failed for page {PageName}, falling back to client-side rendering", page.FullName);
                }
            }
        }

        if (page == null)
        {
            // 404 Not Found Handling — the fallback endpoint already set the status; here the
            // app's registered /404 page (if any) takes over the CONTENT.
            // Only one the visitor may see: no endpoint carries its requirement on this path (#673).
            if (options.NotFoundPageType != null
                && await PageAuthorization.AllowsAsync(context, options.NotFoundPageType))
            {
                page = options.NotFoundPageType;
                
                // Try to render the 404 page via SSR
                if (options.ServerRendering)
                {
                    try 
                    {
                        var renderingService = context.RequestServices.GetService<IServerRenderingService>();
                        if (renderingService != null)
                        {
                            var result = await renderingService.RenderPageAsync(page, context);
                            if (result.Success && result.Html != null)
                            {
                                AdoptSsr(result);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        // The 404 page failing must not fail the 404, so this still swallows — but
                        // SILENTLY is how the missing line above survived: a page that threw here
                        // looked exactly like a page that rendered.
                        context.RequestServices.GetService<ILoggerFactory>()?
                            .CreateLogger("eQuantic.UI.NotFound")
                            .LogWarning(ex, "The registered /404 page failed to render; serving the shell without it");
                    }
                }
            }
        }

        // 500 Error Handling during SSR.
        //
        // NOT when the answer is already 404. Reaching here with a 404 means the app's own
        // not-found page failed to render, and the request is still what it was: a URL that
        // matches nothing. Upgrading it to 500 tells every crawler and link checker the server
        // broke, when what happened is the resource does not exist — and it undoes the contract
        // the branch above exists to hold, that a 404 page failing must not fail the 404.
        var alreadyNotFound = context.Response.StatusCode == StatusCodes.Status404NotFound;

        if (!ssrEnabled && page != null && options.ServerRendering && !alreadyNotFound)
        {
            // The page was not rendered here: either it opted out of server rendering, and shows its
            // placeholder until its module mounts, or its render BROKE, and in production the app's
            // error page answers for it. Only the second is a 500. This used to read the placeholder's
            // text to decide, which both cases carry, so a client-only page in an app with a /500 page
            // was answered with the error page.
            var isDev = context.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
            if (!isDev && options.ErrorPageType != null && ssrFailed
                && await PageAuthorization.AllowsAsync(context, options.ErrorPageType))
            {
                // Re-attempt SSR with the 500 page
                try
                {
                    var errorPage = options.ErrorPageType;
                    var renderingService = context.RequestServices.GetService<IServerRenderingService>();
                    if (renderingService != null)
                    {
                         var result = await renderingService.RenderPageAsync(errorPage, context);
                         if (result.Success && result.Html != null)
                         {
                             context.Response.StatusCode = 500;
                             page = errorPage;
                             // The error page is not the route that failed: it speaks over the
                             // app's defaults, never under the failed route's title.
                             metadata = PageMetadata(context, options, null);
                             // The THIRD door to a rendered page, and it was drifting like the other
                             // two: an error page that loads its own branding kept none of it.
                             AdoptSsr(result);
                         }
                    }
                }
                catch { /* Fallback to client-side error */ }
            }
        }

        // The canonical LAST, after the page has had its say. A page writes
        // seo.Canonical("https://site/products") once, and under a language prefix that same
        // string tells a search engine to index the ENGLISH page instead of this one — the exact
        // opposite of what putting the language in the URL was for, and silent: the markup looks
        // right on every page.
        LocalizeCanonical(context, options, metadata);

        // The app's route table and whether it has server actions, worked out once (AppSurface).
        var surface = AppSurface.Of(options, route => CultureClientPatterns(options, route));

        var isDevelopment = context.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();

        var hotReloads = options.HotReloads(context.RequestServices.GetRequiredService<IWebHostEnvironment>());

        // The client's configuration, written by System.Text.Json and nothing else. Its strings were
        // quoted by hand, escaping the backslash and the quote, so a route title holding a line break
        // was a syntax error in a script every page carries, and stopped the client of the whole app
        // (#526); a `</script>` closed the element, and the theme cookie's name went in raw. The
        // serializer's default encoder escapes every code unit a script cannot carry, `<` among them,
        // and JSON is a JavaScript expression.
        // The page's MODULE, which the build names after the type and the types it is nested in
        // (TwinName.OfType, #584), so a page declared inside a class loads the module eqc wrote.
        var pageModule = page is null ? null : TwinName.OfType(page);
        // The layout's module, named as a page's is, on every document of an app that declared
        // one: the browser shows each write-once page inside it, the one it hydrates and every one
        // it navigates to, and a page written as DOM without it, as the server renders them.
        var layoutModule = options.Layout is { } layout ? TwinName.OfType(layout) : null;
        var devLoop = ServesDevLoop(context);

        // The modules the boot reaches, fetched from the head at once rather than found one import at a time (#2196):
        // the core's closure, the layout's graph and the page's, each by the URL the browser then imports it by.
        var modulePreloads = ServedModuleGraph
            .Of(context.RequestServices.GetService<IWebHostEnvironment>()?.WebRootFileProvider)
            .Preloads(ServedRuntimeSet.Current, devLoop, BuildId, layoutModule, pageModule);

        var configJson = JsonSerializer.Serialize(new ClientConfig(
            Page: pageModule,
            Layout: layoutModule,
            Version: BuildId,
            Ssr: ssrEnabled,
            // Whether this server streams rebuilds, so the page listens exactly when there is a stream.
            HotReload: hotReloads,
            // What the page was rendered at: hydration adopts this markup, so it lowers at the same
            // density and then switches the whole page to the browser's own at once (#623).
            Density: DensityCookie.NameOf(DensityCookie.Resolve(context)),
            // The cookie config crosses to the browser because the browser is what WRITES it while the
            // server READS it. Two places to configure would drift, and a drifted name fails silently:
            // the server reads a cookie nobody writes, so persistence stops while everything still
            // looks right. `false` is the app having turned it off.
            ThemeCookie: options.ThemeCookie is { } cookie ? new ClientThemeCookie(cookie.Name, cookie.Days) : false,
            // The language-prefix policy crosses because the browser has to APPLY it: an href lowered
            // after hydration, and the switcher's own navigation, both need to know which segments are
            // languages. Guessing by shape would call a page named `pt` a language.
            CultureRoutes: options.CultureRoutes is { } cultureMap
                ? new ClientCultureRoutes(cultureMap.Default, cultureMap.Prefixed.ToList())
                : null,
            Routes: surface.Routes,
            // Whether the server serves events crosses because only the server knows: without it, a
            // page whose app never called UseServerEvents opened a stream the app's fallback
            // answered, and retried it forever while no subscription heard why.
            ServerEvents: options.ServerEvents is not null,
            // The pages allowed to frame this one and talk to it (#2078): the browser checks every
            // message's origin against them, and only the server reads the configuration that names
            // them. Written when there are any.
            FrameHosts: context.RequestServices.GetService<FrameHosts>()?.Origins is { Count: > 0 } frameHosts
                ? frameHosts
                : null,
            // What a developer reports an error raised inside the SDK against, read where it is
            // decided, the Server's own assembly. Development alone: a version is nothing a visitor needs.
            SdkVersion: isDevelopment ? SdkVersion : null), ClientConfig.Json);

        var hasServerActions = surface.HasServerActions;

        // A named format culture's data is a file the shell links, unless the request's culture is not .NET's own (#2292).
        var cultureFormat = resources.FormatOf(formatCulture);
        var template = HtmlTemplateEngine.FromResource("eQuantic.UI.Server.Templates.app-shell.html");
        var html = template.Render(ctx =>
        {
            // Variables
            // The nonce first: a value written before it can never be read as its placeholder.
            ctx.Set("NonceAttribute", ShellNonce.Attribute(nonce))
               .SetOrEmpty("HtmlClass", shell.HtmlClass)
               .Set("HtmlLang", htmlLang)
               .Set("HtmlDir", htmlDir)
               .Set("Title", System.Web.HttpUtility.HtmlEncode(metadata.Title ?? string.Empty))
               .Set("MetadataTags", metadata.RenderTags())
               .SetOrEmpty("FontPreloads", fonts.Preloads)
               .Set("BuildId", BuildId)
               // The runtime's set, in a folder its hash names: the import map points the core and the prefix at it.
               .Set("RuntimeSet", ServedRuntimeSet.Current.Hash)
               .Set("RuntimeFile", ServedRuntimeSet.CoreFile(devLoop))
               .SetOrEmpty("ModulePreloads", string.Join("\n        ",
                   modulePreloads.Select(url => HtmlTag.Link("modulepreload", url).Render(nonce))))
               .SetOrEmpty("ShellStyle", style.Inline)
               .SetOrEmpty("ShellStylesheet", style.Linked)
               .SetOrEmpty("ShellStylesheetFetched", style.Fetched)
               // One element per AddStyles call, so a malformed chunk cannot swallow the next one.
               .SetOrEmpty("AppStyles", string.Join("\n        ",
                   shell.Styles.Select(css => $"<style{ShellNonce.Attribute(nonce)}>{StyleElementText.Of(css)}</style>")))
               .Set("HeadTags", string.Join("\n    ", headTags))
               .Set("SsrEnabled", ssrEnabled.ToString().ToLowerInvariant())
               .Set("SsrContent", ssrContent)
               .SetOrEmpty("VectorDefs", vectorDefs)
               .Set("ConfigJson", configJson)
               .SetOrEmpty("InitialState", serializedState != null ? $"window.__INITIAL_STATE__ = {Json.JsonInScript.Of(serializedState)};" : null)
               .SetOrEmpty("ThemeData", resources.ThemeDataUrl)
               .SetOrEmpty("CultureFormatData", cultureFormat.Url)
               .SetOrEmpty("CultureData", $"window.__EQ_CULTURE__ = {CultureBridge.BuildCultureData(context, uiCulture, formatCulture, cultureFormat.Written, ModulesOf(page, options))};");

            // Conditions
            ctx.When("IsDevelopment", isDevelopment)
               .When("HasInitialState", serializedState != null)
               .When("SsrEnabled", ssrEnabled)
               .When("HasServerActions", hasServerActions)
               // The rebuild stream is the page's one source of reloads (HotReloadService), so the
               // refresh script dotnet watch injects into every page it serves is told the page is
               // taken, by the guard it keeps against connecting twice. It reloaded the page as soon
               // as the server took an edit, with the modules from before it, and the rebuild
               // reloaded it again seconds later (#1275). WatchScriptGuardTests pins the guard's name
               // in the SDK global.json selects.
               .When("HotReloads", hotReloads)
               ;
        });

        // The page's policy, with the nonce its scripts carry, when the app turned one on (#1267), and
        // the frame hosts alone may frame it when that policy does not already say so (#2078).
        if (policy is not null) policy.WriteTo(context.Response, nonce!);
        context.RequestServices.GetService<FrameHosts>()?.RestrictFraming(context.Response);
        context.Response.ContentType = "text/html";
        await context.Response.WriteAsync(html);
    }
    /// <summary>
    /// The page's <c>rel="alternate" hreflang</c> set, from the app's URL policy and the languages
    /// it advertises.
    /// <para>
    /// Three rules the standard imposes, all of them enforced here rather than left to the app:
    /// the set includes the page ITSELF (a group that omits the current page is discarded whole),
    /// every URL is ABSOLUTE (a relative hreflang is dropped silently), and <c>x-default</c> names
    /// the default culture's URL, which is where a visitor whose language matched nothing lands.
    /// </para>
    /// <para>
    /// Nothing is emitted when the app declared no policy, or when it has a single culture: a
    /// translation group of one says the page exists in no other language, which is a claim, not
    /// an absence.
    /// </para>
    /// </summary>
    /// <summary>
    /// Puts the request's language on the canonical URL, when the app serves languages as a path
    /// prefix. Idempotent — a canonical that already names a language has it replaced, not stacked
    /// — and it only ever rewrites the PATH, so the scheme and host a page chose stay its own.
    /// </summary>
    private static void LocalizeCanonical(HttpContext context, UIOptions options, MetadataCollection metadata)
    {
        if (options.CultureRoutes is not { } map) return;
        var culture = System.Globalization.CultureInfo.CurrentUICulture.Name;

        foreach (var tag in metadata.Tags.OfType<LinkTag>().Where(t => t.Rel == "canonical").ToList())
        {
            var localized = LocalizeUrlPath(map, culture, tag.Href);
            if (localized == tag.Href) continue;
            metadata.AddOrUpdate(new LinkTag("canonical", localized));
            metadata.AddOrUpdate(new PropertyMetaTag("og:url", localized));
        }
    }

    /// <summary>The same URL with the language on its path. Absolute or rooted — an absolute one
    /// keeps everything but the path.</summary>
    private static string LocalizeUrlPath(CultureRouteMap map, string culture, string url)
    {
        if (url.StartsWith('/')) return map.PathFor(culture, url);
        if (!Uri.TryCreate(url, UriKind.Absolute, out var absolute)) return url;
        if (absolute.Scheme is not ("http" or "https")) return url;
        var builder = new UriBuilder(absolute) { Path = map.PathFor(culture, absolute.AbsolutePath) };
        return builder.Uri.ToString();
    }

    private static void AddAlternateLinks(HttpContext context, UIOptions options, SeoBuilder seo)
    {
        // Declared language prefixes ARE an alternate-URL policy — the map answers where every page
        // lives in every language — so an app that asked for them gets the hreflang group for
        // free, and its own policy still wins when it wrote one.
        var policy = options.AlternateUrl
            ?? (options.CultureRoutes is { } map
                ? request => map.PathFor(request.Culture, request.Request.Path.HasValue ? request.Request.Path.Value! : "/")
                : (Func<AlternateRequest, string?>?)null);
        if (policy is null) return;

        var localization = context.RequestServices
            .GetService<Microsoft.Extensions.Options.IOptions<RequestLocalizationOptions>>()?.Value;
        // The app's own list first, the container's second: `app.UseRequestLocalization(o => …)`
        // builds its options INLINE and registers nothing, so the container answers with the
        // invariant default — a single culture, and a head that comes out empty without saying why.
        var cultures = (options.AlternateCultures
                ?? options.CultureRoutes?.All.ToList()
                ?? localization?.SupportedUICultures?.Select(culture => culture.Name).ToList()
                ?? [])
            .Where(name => name.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (cultures.Count < 2) return;

        foreach (var culture in cultures)
        {
            if (policy(new AlternateRequest(culture, context.Request)) is not { Length: > 0 } url) continue;
            seo.Alternate(culture, AlternateUrls.Absolute(context.Request, url));
        }

        // x-default follows the app's OWN default when the middleware shared one — the same question
        // it already answered for a request that matched nothing — and otherwise the FIRST language
        // the app named, because the order it writes them in is the order it means them.
        var fallback = localization?.DefaultRequestCulture.UICulture.Name is { Length: > 0 } named
            && cultures.Contains(named, StringComparer.OrdinalIgnoreCase)
                ? named
                : cultures[0];
        if (policy(new AlternateRequest(fallback, context.Request)) is { Length: > 0 } defaultUrl)
            seo.AlternateDefault(AlternateUrls.Absolute(context.Request, defaultUrl));
    }

}
