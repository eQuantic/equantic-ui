using eQuantic.UI.Primitives;
using System.Reflection;
using eQuantic.UI.Server.Assets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace eQuantic.UI.Server;

/// <summary>
/// What an app says about its UI in <c>AddUI</c>, under one rule for every member, so a developer who learned one of them
/// can guess the next (#2367):
/// <list type="bullet">
/// <item><b>A switch is a property</b>, and configuration says it as well: <c>options.ServerRendering = false</c>, or
/// <c>"Eq": { "UI": { "ServerRendering": false } }</c>. What the code says stands over what configuration said.</item>
/// <item><b>A feature is chosen with <c>Use…</c></b>, which takes what the feature is: <see cref="UseTheme"/>,
/// <see cref="UseLayout{TLayout}"/>, <see cref="UseUploads"/>.</item>
/// <item><b>A list is added to with <c>Add…</c> or <c>Allow…</c></b>, and is never handed out:
/// <see cref="AllowServerActionOrigins"/>.</item>
/// <item><b>An object of settings is configured with <c>Configure…</c></b>, which hands it to a lambda, and has no property
/// beside it: <see cref="ConfigureHtmlShell(Action{HtmlShellOptions})"/>.</item>
/// </list>
/// <para>
/// <see cref="ScanAssembly"/> reads an assembly, and <c>Register…</c> hands a package the host's own builders. What the
/// server reads back of all this is its own business, and internal.
/// </para>
/// </summary>
public class UIOptions
{
    /// <summary>The configuration section the switches are read from.</summary>
    public const string SectionName = "Eq:UI";

    /// <summary>What configuration said of the switches: nothing, until the app's services are built and it is read.</summary>
    private UISwitches _configured = new();

    /// <summary>The app's services once these options were read from them, which is when configuration is known.</summary>
    private IServiceProvider? _services;

    /// <summary>
    /// Reads what only the app's services know, when these options are first resolved: the switches and the theme's cookie
    /// as configuration says them, and the shell, whose lambdas run here in the order the app and its packages added them,
    /// since one may read an option of its own.
    /// </summary>
    internal UIOptions Read(IServiceProvider services)
    {
        _configured = services.GetRequiredService<IOptions<UISwitches>>().Value;
        var cookie = services.GetRequiredService<IOptions<ThemeCookieOptions>>().Value;
        ThemeCookie = cookie.Enabled ? cookie : null;
        var shell = new HtmlShellOptions();
        foreach (var configure in _shellConfigurations) configure(services, shell);
        _htmlShell = shell;
        _services = services;
        return this;
    }

    /// <summary>An <c>AddUI</c> call is about to say more: services are being registered again, whatever provider was built
    /// from them so far.</summary>
    internal void Reopen() => _services = null;

    internal List<Assembly> AssembliesToScan { get; } = new();

    /// <summary>
    /// Lets a Server Action take, as a parameter, the types <paramref name="assemblies"/> declare, besides those of the
    /// assemblies the app scans: a DTO of a library its apps share. A type of any other assembly, the framework's own and a
    /// third party's among them, is refused. .NET's base library is taken by a list of its types, so naming it here adds none.
    /// </summary>
    public UIOptions AllowServerActionTypesFrom(params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);
        ServerActionTypeAssemblies.UnionWith(assemblies);
        return this;
    }

    internal HashSet<Assembly> ServerActionTypeAssemblies { get; } = new();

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
    /// <see cref="AddAssetProvider{TProvider}"/> of any call replaces one of them, whichever call came first.</summary>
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
    /// The shell every page is written into, once these options were read (<see cref="Read"/>). Asked for before, it
    /// throws: an answer then would be a shell without what the app and its packages say of it.
    /// </summary>
    internal HtmlShellOptions HtmlShell => _htmlShell
        ?? throw new InvalidOperationException("The HTML shell is configured when the app's UIOptions are first resolved from its services.");

    private HtmlShellOptions? _htmlShell;
    private readonly List<Action<IServiceProvider, HtmlShellOptions>> _shellConfigurations = [];

    /// <summary>
    /// Whether a page is rendered on the server and sent as HTML, which the browser then takes over: a search engine reads
    /// it, a shared link has its preview, and the first paint waits for no module. On by default, and
    /// <c>Eq:UI:ServerRendering</c> in configuration. One page opts out with <c>[Page("/route", ServerRendering = false)]</c>.
    /// </summary>
    public bool ServerRendering
    {
        get => _serverRendering ?? _configured.ServerRendering ?? true;
        set => _serverRendering = value;
    }

    private bool? _serverRendering;

    /// <summary>
    /// Whether the app rebuilds its modules on a save and reloads the browsers watching it. Null, the default, follows the
    /// environment: on in Development, and under <c>dotnet watch</c> in any environment but Production, whose app serves the
    /// relay only when this says <c>true</c> (#1297). A run under <c>dotnet watch</c> with no launch profile is a Production
    /// one, so a developer who runs that way sets <c>ASPNETCORE_ENVIRONMENT=Development</c>, or says it here or in
    /// configuration (<c>Eq:UI:HotReload</c>).
    /// </summary>
    public bool? HotReload
    {
        get => _hotReload ?? _configured.HotReload;
        set => _hotReload = value;
    }

    private bool? _hotReload;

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
    /// States how the visitor's theme choice is remembered, over what <c>Eq:ThemeCookie</c> says: the cookie's name, how
    /// long it is kept, and whether there is one at all, <c>cookie.Enabled = false</c> for a site that sets no cookie. See
    /// <see cref="ThemeCookieOptions"/>.
    /// </summary>
    public UIOptions ConfigureThemeCookie(Action<ThemeCookieOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        ThemeCookieConfigurations.Add(configure);
        return this;
    }

    internal List<Action<ThemeCookieOptions>> ThemeCookieConfigurations { get; } = [];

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
    internal CultureRouteMap? CultureRoutes { get; private set; }

    /// <summary>The alternate-URL policy, or null when the app never set one. See
    /// <see cref="UseAlternateLinks"/>.</summary>
    internal Func<AlternateRequest, string?>? AlternateUrl { get; private set; }

    /// <summary>The languages the group advertises, when the app named them here. Null means
    /// "ask the app's RequestLocalization" — see <see cref="UseAlternateLinks"/>.</summary>
    internal IReadOnlyList<string>? AlternateCultures { get; private set; }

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
    /// (<see cref="ConfigureThemeCookie"/>).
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
    public UIOptions AddAssetProvider<TProvider>() where TProvider : class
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
    /// Once the app is built there is no collection left to add to, and the call is refused.
    /// </summary>
    public UIOptions RegisterServices(Action<IServiceCollection> registration)
    {
        ArgumentNullException.ThrowIfNull(registration);
        // Once: a package's Use… method called by an app and by a library writes into one UIOptions twice, and a method
        // group is the same delegate both times, so its registration runs once (#2366).
        if (ServiceRegistrations.Contains(registration)) return this;
        if (_services is not null)
            throw new InvalidOperationException("The app is already built, so nothing can be added to its services, and what this says "
                + "of them would be dropped: call it in AddUI(options => …).");
        ServiceRegistrations.Add(registration);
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

    /// <summary>
    /// Lets the code editors of the app's pages ask its server for what a browser cannot know, a list of a project's members, what a
    /// name is, where it is declared: <c>ui.UseCodeServer(code =&gt; code.Serve("pad", editor =&gt; project.Fork().File("Program.cs"),
    /// rule =&gt; rule.RequireAuthorization()))</c>. A component opens the name with <see cref="eQuantic.UI.Code.ICodeServer"/>. What it
    /// may cost is read from <c>Eq:CodeServer</c>.
    /// </summary>
    public UIOptions UseCodeServer(Action<CodeServerBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        // One builder however many times this is called, as for the server events.
        if (CodeServer is null)
        {
            CodeServer = new CodeServerBuilder();
            RegisterServices(CodeServer.Register);
            var code = CodeServer;
            RegisterEndpoints(endpoints => CodeServerEndpoint.Map(endpoints, code.EndpointConventions));
        }
        configure(CodeServer);
        return this;
    }

    /// <summary>The code server the app configured, or null when it called no <see cref="UseCodeServer"/>.</summary>
    internal CodeServerBuilder? CodeServer { get; private set; }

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
    internal IReadOnlyList<(string Pattern, Type Page, string? Title)> DeclaredRoutes => _declaredRoutes;

    private readonly List<(string Pattern, Type Page, string? Title)> _declaredRoutes = new();

    /// <summary>Records a route declared in Program.cs. Called by <c>MapPage&lt;T&gt;</c>.</summary>
    internal void DeclareRoute(string pattern, Type page, string? title)
    {
        _declaredRoutes.Add((pattern, page, title));
    }

    /// <summary>
    /// States what every page's document carries beside the page: its title when the page names none, its metadata, and the
    /// elements of its head. The lambda runs once, when the app starts, in the order it was added among the app's and its
    /// packages'.
    /// </summary>
    public UIOptions ConfigureHtmlShell(Action<HtmlShellOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        return ConfigureHtmlShell((_, shell) => configure(shell));
    }

    /// <summary>
    /// <see cref="ConfigureHtmlShell(Action{HtmlShellOptions})"/> for a shell that depends on a service of the app's, an
    /// option read from configuration among them.
    /// </summary>
    public UIOptions ConfigureHtmlShell(Action<IServiceProvider, HtmlShellOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        _shellConfigurations.Add(configure);
        // After the app was built (a chart package's Use method on the WebApplication), the shell is there to be added to.
        if (_services is not null) configure(_services, HtmlShell);
        return this;
    }

    /// <summary>
    /// The app's Content-Security-Policy, as C#: what the app's own code needs, beside what its
    /// features need. The header is written only once the app calls <see cref="UseContentSecurityPolicy"/>.
    /// </summary>
    internal ContentSecurityPolicyBuilder ContentSecurity { get; } = new();

    /// <summary>
    /// States what a feature connects to or is framed by, for the policy an app may turn on, and turns nothing on itself:
    /// a package calls it (<c>csp =&gt; csp.AllowConnectionsTo("https://api.example.com")</c>), so an app that calls
    /// <see cref="UseContentSecurityPolicy"/>, before it or after it, states nothing about the package.
    /// </summary>
    public UIOptions ConfigureContentSecurityPolicy(Action<ContentSecurityPolicyBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(ContentSecurity);
        return this;
    }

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
                    IValidateOptions<ContentSecurityPolicyOptions>,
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
    /// visitor (a page, a JSON answer) when its request carries no credential. See <see cref="CompressionBuilder"/>.
    /// </summary>
    internal CompressionBuilder Compression { get; } = new();

    /// <summary>
    /// States what the SDK cannot know about the app's responses, which leave compressed when every visitor receives them
    /// alike or their request carries no credential: the cookies that hold no secret of the visitor's
    /// (<c>compression.AllowCookies("ab-variant")</c>), or that answers are never compressed
    /// (<c>compression.AssetsOnly()</c>). The default needs neither. A package declares here the cookies it writes that hold
    /// no secret, as <c>UseGtm</c> does for Google Analytics'.
    /// </summary>
    public UIOptions ConfigureCompression(Action<CompressionBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        configure(Compression);
        return this;
    }

    /// <summary>
    /// Whether the shell's stylesheet (the frame, the theme's faces and its tokens and classes) is linked from every page
    /// after the first one a browser opens, instead of being written into every document (#2298). Off by default, and
    /// <c>Eq:UI:LinkedShellStylesheet</c> in configuration, since what it costs depends on what stands in front of the app.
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
    /// compressed only for a request that carries no credential (<see cref="ConfigureCompression"/>), so a signed-in visitor's
    /// crosses as it is.</item>
    /// <item>It sets a functional cookie, which an app may have to declare in its privacy notice. Under a cookie consent
    /// policy (<c>UseCookiePolicy</c>) that has not been given, nothing is written and every page carries the sheet, as by
    /// default.</item>
    /// <item>The document then varies by that cookie: a cache in front of the app (a CDN) that stores documents has to vary
    /// them by it, or one visitor is sent another's choice of link.</item>
    /// </list>
    /// </summary>
    public bool LinkedShellStylesheet
    {
        get => _linkedShellStylesheet ?? _configured.LinkedShellStylesheet ?? false;
        set => _linkedShellStylesheet = value;
    }

    private bool? _linkedShellStylesheet;

    /// <summary>
    /// Whether a page, a Server Action, an upload and an event format numbers and dates with the regional settings of the
    /// account the server runs under, when the request is in that account's culture (#2398). Off by default, and
    /// <c>Eq:UI:ServerAccountFormats</c> in configuration: every server formats a culture as .NET ships it, whatever
    /// account and system it runs on, and a page in it links the culture's data instead of carrying it, about 9 KB.
    /// <para>
    /// Only Windows has such settings. Turn it on for an app whose formats are set in the regional settings of its server's
    /// account. An app that wants a format of its own states it on the culture it gives <c>UseRequestLocalization</c>, and
    /// that is kept whatever this says.
    /// </para>
    /// </summary>
    public bool ServerAccountFormats
    {
        get => _serverAccountFormats ?? _configured.ServerAccountFormats ?? false;
        set => _serverAccountFormats = value;
    }

    private bool? _serverAccountFormats;

    /// <summary>
    /// Whether every response says <c>x-powered-by: eQuantic.UI</c>: the name alone, with no version. On by default, and
    /// <c>Eq:UI:PoweredByHeader</c> in configuration, for the app whose hardening checklist flags any x-powered-by at all.
    /// Read when the app starts, so any <c>AddUI</c> call may set it.
    /// </summary>
    public bool PoweredByHeader
    {
        get => _poweredByHeader ?? _configured.PoweredByHeader ?? true;
        set => _poweredByHeader = value;
    }

    private bool? _poweredByHeader;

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
