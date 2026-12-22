using eQuantic.UI.Primitives;
using System.Reflection;
using eQuantic.UI.Server.Assets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace eQuantic.UI.Server;

/// <summary>
/// Configuration options for UI services.
/// </summary>
public class UIOptions
{
    internal List<Assembly> AssembliesToScan { get; } = new();

    /// <summary>
    /// Additional assemblies whose complex types are permitted as Server Action parameters,
    /// beyond the scanned application assemblies. Use this to opt in DTOs declared in shared
    /// libraries. Framework/system/third-party types are otherwise rejected by default.
    /// </summary>
    public HashSet<Assembly> AllowedDeserializationAssemblies { get; } = new();

    /// <summary>
    /// Lets pages served from <paramref name="origins"/> call the app's Server Actions besides its own
    /// host: a page on another domain than its actions. Each is a bare <c>scheme://host[:port]</c>, and
    /// they add to <c>Eq:ServerActions:AllowedOrigins</c> in configuration.
    /// </summary>
    public UIOptions AllowServerActionOrigins(params string[] origins)
    {
        ArgumentNullException.ThrowIfNull(origins);
        ServerActionOrigins.AddRange(origins);
        return this;
    }

    internal List<string> ServerActionOrigins { get; } = new();

    /// <summary>
    /// Lets pages served from <paramref name="origins"/> frame the app's pages and talk to them through
    /// <c>IFrameHost</c>: an editor that shows the site to edit it where it is. A message from a page
    /// of any other origin is dropped in the browser, and none is ever posted to one. Each is a bare
    /// <c>scheme://host[:port]</c>, and they add to <c>Eq:FrameHost:AllowedOrigins</c> in
    /// configuration. Beside the app's own origin, they are then the only pages that may frame the
    /// app's pages, with the Content-Security-Policy on (they join its <c>frame-ancestors</c>) or off
    /// (each page is written <c>frame-ancestors 'self'</c> and these). A plain <c>http</c> one stops the
    /// app at start outside Development, unless its host is the loopback. See <see cref="FrameHostOptions"/>.
    /// </summary>
    public UIOptions AllowFrameHostOrigins(params string[] origins)
    {
        ArgumentNullException.ThrowIfNull(origins);
        FrameHostOrigins.AddRange(origins);
        return this;
    }

    internal List<string> FrameHostOrigins { get; } = new();

    internal List<(Type ServiceType, Type ImplementationType)> AssetProviders { get; } = new();

    /// <summary>The services an asset provider found by scanning an assembly was registered for: an explicit
    /// <see cref="WithAssetProvider{TProvider}"/> of any call replaces one of them, whichever call came first.</summary>
    internal HashSet<Type> ScannedAssetProviders { get; } = new();
    internal List<Action<IServiceCollection>> ServiceRegistrations { get; } = new();

    /// <summary>How many of <see cref="ServiceRegistrations"/> an <c>AddUI</c> call has run: each runs once, in the
    /// call that follows the one that added it, whichever call that is (#2366).</summary>
    private int _serviceRegistrationsRun;

    /// <summary>
    /// Runs the registrations no earlier call has run, which are the ones this call's lambda added. A registration may
    /// add another, and it runs in the same pass.
    /// </summary>
    internal void RunServiceRegistrations(IServiceCollection services)
    {
        while (_serviceRegistrationsRun < ServiceRegistrations.Count)
            ServiceRegistrations[_serviceRegistrationsRun++](services);
    }

    internal List<Action<IEndpointRouteBuilder>> EndpointConfigurations { get; } = new();

    /// <summary>
    /// Configuration for the HTML shell (index.html).
    /// </summary>
    public HtmlShellOptions HtmlShell { get; } = new();

    /// <summary>
    /// Enables Server-Side Rendering (SSR) for SEO optimization.
    /// When enabled, pages will be pre-rendered on the server and sent as HTML.
    /// Default is true.
    /// </summary>
    /// <remarks>
    /// SSR provides:
    /// - Better SEO (search engines can index the content)
    /// - Faster First Contentful Paint (FCP)
    /// - Social media preview cards (Open Graph)
    ///
    /// Individual pages can opt-out using [Page(DisableSsr = true)].
    /// </remarks>
    public bool EnableSsr { get; set; } = true;

    /// <summary>
    /// Phase 3 hot reload (SSE + eqc rebuild on save). Null = auto: on in Development, and under
    /// <c>dotnet watch</c> in any environment but Production, whose app serves the relay only when this
    /// says <c>true</c> (#1297). A run under <c>dotnet watch</c> with no launch profile is a Production
    /// one, so a developer who runs that way sets <c>ASPNETCORE_ENVIRONMENT=Development</c> or says it here.
    /// </summary>
    public bool? HotReload { get; set; }

    /// <summary>
    /// Whether this app rebuilds its modules on a save and reloads the browsers watching it:
    /// <see cref="HotReload"/> when the app says, otherwise the Development environment or a run under
    /// <c>dotnet watch</c>, which sets <c>DOTNET_WATCH</c> to 1 on the app it runs, in any environment
    /// but Production (#1297). One decision, read
    /// by the stream that announces a rebuild, the cache of the modules a rebuild rewrites and the
    /// client that listens, which agreed before only while nothing set them apart (#627). Its first
    /// answer, the one MapUI maps the stream by at startup, is every later reader's, whatever the
    /// process's environment does after.
    /// </summary>
    internal bool HotReloads(IHostEnvironment environment) =>
        _hotReloads ??= HotReloads(environment, Environment.GetEnvironmentVariable("DOTNET_WATCH"));

    private bool? _hotReloads;

    /// <summary><see cref="HotReloads(IHostEnvironment)"/> with the variable dotnet watch sets given.</summary>
    internal bool HotReloads(IHostEnvironment environment, string? dotnetWatch) =>
        HotReload ?? (environment.IsDevelopment() || (dotnetWatch == "1" && !environment.IsProduction()));

    public UIOptions WithSsr(bool enabled = true)
    {
        EnableSsr = enabled;
        return this;
    }

    /// <summary>
    /// The write-once design-system theme (an <see cref="eQuantic.UI.Primitives.IAppTheme"/>) this app
    /// renders with — <c>PhotonTheme.Instance</c>, <c>MaterialTheme.Instance</c>,
    /// <c>MaterialTheme.FromSeed(seed)</c>, or a brand theme. Null until set. When set, the SSR pipeline
    /// lowers the shared components with it, emits its token CSS, and bridges it to the client (boot
    /// calls <c>setPhotonTheme</c>) so hydration + client re-renders match the server.
    /// </summary>
    internal eQuantic.UI.Primitives.IAppTheme? Theme { get; private set; }

    /// <summary>The mode the app DECLARES for a request, or null to follow the operating system (the default).</summary>
    internal Func<Microsoft.AspNetCore.Http.HttpContext, eQuantic.UI.Primitives.ThemeMode?>? InitialThemeMode { get; private set; }

    /// <summary>The cookie the theme is remembered in, or null when the app has turned it off.</summary>
    internal ThemeCookieOptions? ThemeCookie { get; private set; } = new();

    /// <summary>
    /// Name and lifetime of the cookie the visitor's theme choice is remembered in.
    /// <para>
    /// It is ONE setting because both halves must agree: the browser's controller writes this
    /// cookie and the server reads it. Configure them separately and they drift, at which point the
    /// server reads a name nobody writes — persistence stops working while every part of it still
    /// looks correct.
    /// </para>
    /// <para>
    /// Worth naming when two eQuantic apps share a domain and should not inherit each other's
    /// theme, or when an existing site already has a cookie convention.
    /// </para>
    /// </summary>
    public UIOptions UseThemeCookie(string name = "eq-theme", int days = 365)
    {
        ThemeCookie = new ThemeCookieOptions { Name = name, Days = days };
        return this;
    }

    /// <summary>
    /// Do not remember the theme at all — no cookie is written, and every visit starts from
    /// <see cref="UseInitialThemeMode(eQuantic.UI.Primitives.ThemeMode)"/> or the operating system.
    /// <para>
    /// For a site that must not set a cookie before consent. It is a build-time switch, so an app
    /// that wants to start persisting the moment a visitor accepts a banner needs its own hand on
    /// the writing rather than this.
    /// </para>
    /// </summary>
    public UIOptions WithoutThemeCookie()
    {
        ThemeCookie = null;
        return this;
    }

    /// <summary>
    /// How this page is reached in each of the app's other languages. Set it and every rendered
    /// page carries its own <c>rel="alternate" hreflang</c> set — one link per supported culture,
    /// the page ITSELF among them, plus <c>x-default</c> — instead of each page spelling the group
    /// out by hand and drifting the day a language is added.
    /// <para>
    /// The cultures come from the app's own <c>RequestLocalization</c>, because that is where a
    /// .NET app already declares them; the SDK ships no second list to keep in step. An app that
    /// never wired localization has one language, and one language has no alternates.
    /// </para>
    /// <para>
    /// The delegate answers a URL, absolute or rooted, or NULL when the page has no version in
    /// that language — a group that promises a translation which 404s is worse than a smaller
    /// group. <see cref="AlternateUrls"/> has the two common shapes ready.
    /// </para>
    /// <para>
    /// NAME THE LANGUAGES unless the app shares its localization options through DI. The middleware
    /// overload every sample uses — <c>app.UseRequestLocalization(o => …)</c> — builds its options
    /// INLINE and registers nothing, so asking the container answers with the invariant default and
    /// the head comes out empty. An app that calls
    /// <c>services.Configure&lt;RequestLocalizationOptions&gt;(…)</c> and then
    /// <c>app.UseRequestLocalization()</c> can leave this out and keep one list.
    /// </para>
    /// <example>
    /// <code>
    /// options.UseAlternateLinks(AlternateUrls.PathPrefix(), "en", "pt-BR", "es");
    /// options.UseAlternateLinks(r => r.Culture == "pt-BR" ? $"/pt{r.Request.Path}" : r.Request.Path);
    /// </code>
    /// </example>
    /// </summary>
    public UIOptions UseAlternateLinks(Func<AlternateRequest, string?> url, params string[] cultures)
    {
        AlternateUrl = url;
        AlternateCultures = cultures.Length > 0 ? cultures : null;
        return this;
    }

    /// <summary>
    /// Serve every page under a LANGUAGE PREFIX — <c>/pt-BR/pricing</c> — with the first culture
    /// named here staying unprefixed.
    /// <para>
    /// One declaration reaches the three places that have to agree: the endpoints each page is
    /// mapped at, the client route table the runtime navigates with, and the href every in-app
    /// link carries. A prefix the app never named matches no endpoint, so it 404s rather than
    /// serving one language under another language's URL.
    /// </para>
    /// <para>
    /// Negotiation stays ASP.NET's: this configures the platform's own
    /// <c>RequestLocalizationOptions</c> from the list (default, supported cultures, and its
    /// <c>RouteDataRequestCultureProvider</c> first, reading the <c>{culture:culture}</c> segment)
    /// and teaches the route constraint map the word <c>culture</c>. The app adds
    /// <c>app.UseRequestLocalization()</c> and is done. An app that prefers the middleware's lambda
    /// overload — which builds its options inline and sees nothing from DI — passes the same list
    /// there with <see cref="CultureRouteExtensions.UseCultureRoutes(RequestLocalizationOptions, string[])"/>.
    /// </para>
    /// <para>
    /// A bare URL asked for in a prefixed language (a cookie the switcher wrote, an Accept-Language)
    /// is redirected to its prefixed address, so what a reader sees, shares and bookmarks always
    /// names its language; and the <c>hreflang</c> group is emitted from the same map unless the
    /// app declared its own policy with <see cref="UseAlternateLinks"/>.
    /// </para>
    /// </summary>
    /// <example>
    /// <code>
    /// builder.Services.AddUI(o => o.UseCultureRoutes("en", "pt-BR", "es"));
    /// …
    /// app.UseRequestLocalization();
    /// app.MapUI();
    /// </code>
    /// </example>
    public UIOptions UseCultureRoutes(params string[] cultures)
    {
        CultureRoutes = CultureRouteMap.From(cultures);
        // Once, however many calls name the languages: a library has no business choosing an app's, so a second call is
        // the app's own mistake, and the last map wins here and where the options read it, when they are first asked for.
        if (!_registersCultureRoutes)
        {
            _registersCultureRoutes = true;
            ServiceRegistrations.Add(services => services.AddCultureRoutes(this));
        }

        return this;
    }

    private bool _registersCultureRoutes;

    /// <summary>The language-prefix policy, or null when the app never asked for one.</summary>
    public CultureRouteMap? CultureRoutes { get; private set; }

    /// <summary>The alternate-URL policy, or null when the app never set one. See
    /// <see cref="UseAlternateLinks"/>.</summary>
    public Func<AlternateRequest, string?>? AlternateUrl { get; private set; }

    /// <summary>The languages the group advertises, when the app named them here. Null means
    /// "ask the app's RequestLocalization" — see <see cref="UseAlternateLinks"/>.</summary>
    public IReadOnlyList<string>? AlternateCultures { get; private set; }

    /// <summary>
    /// Pin the app to one light/dark mode instead of following the operating system.
    /// <para>
    /// This drives <c>color-scheme</c>, which is the only thing every token actually reads: they
    /// resolve through <c>light-dark()</c>. Declaring a mode that did NOT reach
    /// <c>color-scheme</c> left two answers to one question — the page painted whatever the OS
    /// wanted while a toggle reported what the app had asked for, so a dark desktop got a dark
    /// page offering to "switch to dark".
    /// </para>
    /// <para>
    /// Leave it unset to follow the OS, which is what most apps want. Then the first paint is the
    /// OS's choice, and what a component reads as the app's mode is only settled in the browser, once the
    /// page hydrates — a server cannot know a preference it was never sent.
    /// </para>
    /// </summary>
    public UIOptions UseInitialThemeMode(eQuantic.UI.Primitives.ThemeMode mode) => UseInitialThemeMode(_ => mode);

    /// <summary>
    /// The mode each request starts in, for an app that keeps it somewhere of its own: the signed-in
    /// person's profile, a header, a tenant's setting. Null follows the operating system.
    /// <para>
    /// The page's colors and its components read this one answer. The visitor's choice in the browser still
    /// outranks it while the app remembers one; an app that remembers it itself turns the cookie off
    /// (<see cref="WithoutThemeCookie"/>).
    /// </para>
    /// <para>
    /// A function that throws is reported to the app's log, and its page is served as if it had answered null.
    /// </para>
    /// </summary>
    public UIOptions UseInitialThemeMode(Func<Microsoft.AspNetCore.Http.HttpContext, eQuantic.UI.Primitives.ThemeMode?> mode)
    {
        ArgumentNullException.ThrowIfNull(mode);
        InitialThemeMode = mode;
        return this;
    }

    /// <summary>Select the write-once theme for the whole app (SSR + client). See <see cref="Theme"/>.</summary>
    public UIOptions UseTheme(eQuantic.UI.Primitives.IAppTheme theme)
    {
        Theme = theme ?? throw new ArgumentNullException(nameof(theme));
        return this;
    }

    /// <summary>
    /// The app's layout: the component every page is shown inside, on the server and in the browser,
    /// <c>ui.UseLayout&lt;ConsoleLayout&gt;()</c>. It takes the page through its one constructor parameter,
    /// <c>public ConsoleLayout(VisualNode body)</c>, and places it where the page belongs: the frame
    /// around it (a sidebar, a toolbar) is written once, here, instead of in every page.
    /// <para>
    /// In the browser the layout STAYS MOUNTED across client navigations: a navigation hands it the new
    /// page, its instance and its state are kept (a sidebar left open stays open), and only the page is
    /// replaced. A layout reads the page being shown with <c>Navigator.Of(context).Location</c>. Without a
    /// layout every page is shown as it builds, as before.
    /// </para>
    /// <para>
    /// The word is .NET's: Blazor's layout, which takes the page as its <c>Body</c>. A page written as
    /// DOM (<c>MapPage</c> over an <c>HtmlElement</c>) is not a node a layout can place, and is shown
    /// without it.
    /// </para>
    /// </summary>
    /// <typeparam name="TLayout">A component with a public constructor whose one parameter is the page.</typeparam>
    /// <exception cref="InvalidOperationException"><typeparamref name="TLayout"/> has no public constructor
    /// taking one <see cref="VisualNode"/>, or is abstract.</exception>
    public UIOptions UseLayout<TLayout>() where TLayout : UiComponent
    {
        var layout = typeof(TLayout);
        if (layout.IsAbstract || layout.GetConstructor([typeof(VisualNode)]) is not { IsPublic: true })
        {
            throw new InvalidOperationException(
                $"{layout.FullName} cannot be the app's layout: a layout is built around every page, so it "
                + $"needs a public constructor that takes the page, public {layout.Name}(VisualNode body), "
                + "on a class that is not abstract.");
        }

        Layout = layout;
        return this;
    }

    /// <summary>The app's layout (<see cref="UseLayout{TLayout}"/>), or null when it declared none.</summary>
    internal Type? Layout { get; private set; }

    /// <summary>
    /// Registers an asset provider for a specific component type.
    /// The provider will supply additional or overriding assets for the component.
    /// </summary>
    public UIOptions WithAssetProvider<TProvider>() where TProvider : class
    {
        var providerType = typeof(TProvider);
        foreach (var iface in providerType.GetInterfaces())
        {
            if (iface.IsGenericType && iface.GetGenericTypeDefinition() == typeof(IComponentAssetProvider<>))
            {
                AssetProviders.Add((iface, providerType));
                return this;
            }
        }

        throw new ArgumentException(
            $"{providerType.Name} does not implement IComponentAssetProvider<T>.",
            nameof(TProvider));
    }

    /// <summary>
    /// Registers a custom service registration callback.
    /// Used by packages to add services to the DI container during AddUI(): the callback runs once, in the
    /// <c>AddUI</c> call that follows the lambda it was added in, however many calls an app and its libraries make
    /// (they all configure one <see cref="UIOptions"/>). It reads the options, and what it registers
    /// should read them when the service is first resolved, so that a later call's setting is honoured.
    /// </summary>
    public UIOptions RegisterServices(Action<IServiceCollection> registration)
    {
        ArgumentNullException.ThrowIfNull(registration);
        // Once: a package's Use… method called by an app and by a library writes into one UIOptions twice, and a method
        // group is the same delegate both times, so its registration runs once (#2366).
        if (!ServiceRegistrations.Contains(registration)) ServiceRegistrations.Add(registration);
        return this;
    }

    /// <summary>
    /// Registers a custom endpoint configuration callback.
    /// Used by packages to map routes during MapUI(). A callback is kept once: a package's Use… method called by an app
    /// and by a library writes into one <see cref="UIOptions"/> twice, and a method group is the same delegate both
    /// times, so its route is mapped once (#2366). A lambda is a delegate of its own each time.
    /// </summary>
    public UIOptions RegisterEndpoints(Action<IEndpointRouteBuilder> configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        if (!EndpointConfigurations.Contains(configuration)) EndpointConfigurations.Add(configuration);
        return this;
    }

    /// <summary>
    /// Lets the server publish to topics the app's components subscribe to (<c>IServerEvents</c> in a
    /// component, <see cref="IServerEventPublisher"/> on the server), over one stream per page.
    /// <paramref name="configure"/> says who may subscribe to which topics (a topic no template
    /// matches is refused) and fills the seams an app may need: its own backplane, lifecycle
    /// handlers, the limits read from <c>Eq:ServerEvents</c>.
    /// </summary>
    public UIOptions UseServerEvents(Action<ServerEventsBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        // One builder however many times this is called: a library and the app may each declare
        // their topics. A builder per call mapped the endpoints twice, which made every request to
        // them ambiguous, and the last call's templates replaced the others'.
        if (ServerEvents is null)
        {
            ServerEvents = new ServerEventsBuilder();
            RegisterServices(ServerEvents.Register);
            var events = ServerEvents;
            RegisterEndpoints(endpoints => endpoints.MapServerEvents(events.EndpointConventions));
        }
        configure(ServerEvents);
        return this;
    }

    /// <summary>The server events the app configured, or null when it called no
    /// <see cref="UseServerEvents"/>: the page is told, so a subscription is refused at once.</summary>
    internal ServerEventsBuilder? ServerEvents { get; private set; }

    /// <summary>
    /// Lets the app's pages upload files to it, in resumable parts, under the policies
    /// <paramref name="configure"/> accepts, and its Server Actions receive them as an
    /// <see cref="eQuantic.UI.Primitives.UploadedFile"/>:
    /// <c>ui.UseUploads(uploads =&gt; uploads.Accept(Models))</c>. Where the files are kept and for how
    /// long is read from <c>Eq:Uploads</c>.
    /// </summary>
    public UIOptions UseUploads(Action<UploadsBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        // One builder however many times this is called, as for the server events: a library and the
        // app may each accept their policies, and the endpoint is mapped once.
        if (Uploads is null)
        {
            Uploads = new UploadsBuilder();
            RegisterServices(Uploads.Register);
            RegisterEndpoints(endpoints => endpoints.MapUploads());
        }
        configure(Uploads);
        return this;
    }

    /// <summary>The uploads the app configured, or null when it called no <see cref="UseUploads"/>.</summary>
    internal UploadsBuilder? Uploads { get; private set; }

    /// <summary>
    /// Routes the app declared in <c>Program.cs</c> with <c>MapPage&lt;T&gt;</c>, rather than on the
    /// page with <c>[Page]</c>.
    /// <para>
    /// Both are read everywhere a route is read — the endpoint table, the client's route table for
    /// SPA navigation, and the SSR page index — because a route that only half-registers is worse
    /// than one that does not: the page serves, and then the first client-side link to it reloads
    /// the whole document for no visible reason.
    /// </para>
    /// </summary>
    public IReadOnlyList<(string Pattern, Type Page, string? Title)> DeclaredRoutes => _declaredRoutes;

    private readonly List<(string Pattern, Type Page, string? Title)> _declaredRoutes = new();

    /// <summary>Records a route declared in Program.cs. Called by <c>MapPage&lt;T&gt;</c>.</summary>
    internal void DeclareRoute(string pattern, Type page, string? title)
    {
        _declaredRoutes.Add((pattern, page, title));
    }

    public UIOptions ConfigureHtmlShell(Action<HtmlShellOptions> configure)
    {
        configure(HtmlShell);
        return this;
    }

    /// <summary>
    /// The app's Content-Security-Policy, as C#: what the app's own code needs, beside what its
    /// features need. An integration declares here what its feature connects to whether or not the app
    /// turned the policy on, and the header is written only once the app calls
    /// <see cref="UseContentSecurityPolicy"/>.
    /// </summary>
    public ContentSecurityPolicyBuilder ContentSecurity { get; } = new();

    /// <summary>
    /// Writes a strict Content-Security-Policy on every page (#1267), with
    /// <c>X-Content-Type-Options: nosniff</c> and <c>Referrer-Policy: strict-origin-when-cross-origin</c>
    /// on every response. Scripts are admitted by the request's nonce, which the shell stamps on every
    /// script it writes, so the app states only the origins its own code connects to or is framed by:
    /// <c>ui.UseContentSecurityPolicy(csp =&gt; csp.AllowConnectionsTo("https://api.example.com"))</c>.
    /// What varies per environment, report-only among it, is read from
    /// <c>Eq:ContentSecurityPolicy</c>.
    /// </summary>
    public UIOptions UseContentSecurityPolicy(Action<ContentSecurityPolicyBuilder>? configure = null)
    {
        if (!ContentSecurity.Enabled)
        {
            ContentSecurity.Enabled = true;
            RegisterServices(services =>
            {
                // Read lazily, when the options are first asked for, so a feature that declares what it
                // connects to after this call is still in the policy.
                services.AddOptions<ContentSecurityPolicyOptions>()
                    .BindConfiguration(ContentSecurityPolicyOptions.SectionName)
                    .Configure(policy =>
                    {
                        policy.ReportOnly |= ContentSecurity.ReportsOnly;
                        policy.ReportUri ??= ContentSecurity.ViolationsEndpoint;
                        foreach (var source in ContentSecurity.ConnectSources) policy.ConnectSources.Add(source);
                        foreach (var source in ContentSecurity.FrameAncestors) policy.FrameAncestors.Add(source);
                    })
                    .ValidateOnStart();
                services.TryAddEnumerable(ServiceDescriptor.Singleton<
                    Microsoft.Extensions.Options.IValidateOptions<ContentSecurityPolicyOptions>,
                    ContentSecurityPolicyOptionsValidator>());
                services.TryAddSingleton<ContentSecurityPolicy>();
                services.TryAddEnumerable(ServiceDescriptor.Transient<IStartupFilter, SecurityHeaders>());
            });
        }
        configure?.Invoke(ContentSecurity);
        return this;
    }

    /// <summary>
    /// What the app's responses leave compressed (#2333): what every visitor receives alike always, and what answers one
    /// visitor (a page, a JSON answer) when its request carries no credential. An integration declares here the cookies
    /// it writes that hold no secret, as <c>UseGtm</c> does for Google Analytics'. See <see cref="CompressionBuilder"/>.
    /// </summary>
    public CompressionBuilder Compression { get; } = new();

    /// <summary>
    /// States what the SDK cannot know about the app's responses, for <see cref="Compression"/>: the cookies that hold
    /// no secret of the visitor's (<c>compression.AllowCookies("ab-variant")</c>), or that answers are never
    /// compressed (<c>compression.AssetsOnly()</c>). The default needs neither.
    /// </summary>
    public UIOptions ConfigureCompression(Action<CompressionBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(Compression);
        return this;
    }

    /// <summary>Whether a page links the shell's stylesheet once the browser has it, rather than carrying it (#2298).</summary>
    internal bool LinksShellStylesheet { get; private set; }

    /// <summary>
    /// Links the shell's stylesheet (the frame, the theme's faces and its tokens and classes) from every page after the
    /// first one a browser opens, instead of writing it into every document, which is the default.
    /// <para>
    /// The first page a browser opens still carries the sheet, so its first paint waits for nothing. That page fetches the
    /// file once its content is read, without waiting for it, and the response sets the <c>eq-shell</c> cookie to the
    /// file's hash. A later request whose cookie names the file is sent a link, which the browser's cache answers.
    /// </para>
    /// <para>
    /// What it buys and what it costs:
    /// </para>
    /// <list type="bullet">
    /// <item>It saves the sheet's bytes, about 15 KB with Photon's theme, on every document after the first. A document is
    /// compressed only for a request that carries no credential (<see cref="Compression"/>), so a signed-in visitor's
    /// crosses as it is.</item>
    /// <item>It sets a functional cookie, which an app may have to declare in its privacy notice. Under a cookie consent
    /// policy (<c>UseCookiePolicy</c>) that has not been given, nothing is written and every page carries the sheet, as by
    /// default.</item>
    /// <item>The document then varies by that cookie: a cache in front of the app (a CDN) that stores documents has to vary
    /// them by it, or one visitor is sent another's choice of link.</item>
    /// </list>
    /// </summary>
    public UIOptions UseLinkedShellStylesheet()
    {
        LinksShellStylesheet = true;
        return this;
    }

    /// <summary>
    /// Turns off the <c>x-powered-by: eQuantic.UI</c> response header. It is ON by default —
    /// provenance, name only, no version — and this exists for the app whose hardening checklist
    /// flags any x-powered-by at all. Read when the app starts, so any <c>AddUI</c> call may set it.
    /// </summary>
    public bool DisablePoweredByHeader { get; set; }

    /// <summary>Fluent spelling of <see cref="DisablePoweredByHeader"/>.</summary>
    public UIOptions WithoutPoweredByHeader()
    {
        DisablePoweredByHeader = true;
        return this;
    }

    /// <summary>
    /// Scan an assembly for components with [Page] and [ServerAction] attributes.
    /// </summary>
    public UIOptions ScanAssembly(Assembly assembly)
    {
        // An assembly is scanned once: the same call made twice would map each of its pages twice, and every request to
        // one would be ambiguous.
        if (AssembliesToScan.Contains(assembly)) return this;
        AssembliesToScan.Add(assembly);

        // Scan for Error Pages
        var pageTypes = assembly.GetTypes()
            .Where(t => t.GetCustomAttributes<PageAttribute>().Any() && TwinName.OwnersCross(t));

        foreach (var type in pageTypes)
        {
            var attr = type.GetCustomAttributes<PageAttribute>().First();
            RegisterErrorPage(type, attr.Route);
        }

        return this;
    }

    internal Type? NotFoundPageType { get; private set; }
    internal Type? ErrorPageType { get; private set; }

    internal void RegisterErrorPage(Type type, string route)
    {
        if (route == "/404") NotFoundPageType = type;
        if (route == "/500") ErrorPageType = type;
    }
}
