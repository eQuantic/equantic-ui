using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using eQuantic.UI.Primitives;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// A page's first paint waits for nothing its document does not carry (#2298).
/// <para>
/// #2283 linked the shell's stylesheet, which every page is drawn from, and the first paint of a cold load came twice as
/// late under the benchmark's weak 4G: a render-blocking link costs a round trip after the document's first byte, and its
/// bytes crossed beside every module the head preloads. By default every document carries the sheet again. An app that
/// opts in with <c>UseLinkedShellStylesheet</c> is sent the sheet on a browser's first page, with a cookie naming it and a
/// link that fetches it without blocking anything, and a link on every later page, which the browser's cache answers.
/// </para>
/// <para>
/// The default is read on every route of the dashboard, off its pages, never a list. The option is read on an app of this
/// assembly's pages, since no sample turns it on.
/// </para>
/// </summary>
public partial class FirstPaintTests(DashboardSite site) : IClassFixture<DashboardSite>
{
    [Page("/first-paint")]
    public sealed class FirstPaintPage : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => new Text("first paint", TypeRole.BodyM);
    }

    /// <summary>The routes the option is read on: two, so a later page is another page.</summary>
    private static readonly string[] OwnRoutes = ["/first-paint", "/document"];

    /// <summary>Every <c>&lt;link&gt;</c> start tag of a document.</summary>
    [GeneratedRegex("<link\\b[^>]*>")]
    private static partial Regex Links();

    /// <summary>Every <c>&lt;script src&gt;</c> start tag of a document.</summary>
    [GeneratedRegex("<script\\b[^>]*\\bsrc=[^>]*>")]
    private static partial Regex ScriptsWithSource();

    [GeneratedRegex("\\bmedia=\"([^\"]*)\"")]
    private static partial Regex Media();

    [GeneratedRegex("\\bhref=\"([^\"]*)\"")]
    private static partial Regex Href();

    [GeneratedRegex("\\brel=\"([^\"]*)\"")]
    private static partial Regex Rel();

    [GeneratedRegex("\\b(defer|async)\\b|type=\"module\"")]
    private static partial Regex WaitsForTheParse();

    /// <summary>
    /// What a browser must fetch before it paints the part of <paramref name="document"/> up to its app's content: every
    /// stylesheet link whose media can match, and every script with a source before the content that neither waits for the
    /// parse (<c>defer</c>, <c>async</c>, a module). A stylesheet link is named by its address, a script by its tag.
    /// </summary>
    private static IReadOnlyList<string> RenderBlocking(string document)
    {
        var content = document.IndexOf("<div id=\"app\"", StringComparison.Ordinal);
        content.Should().BeGreaterThan(0, "every page's content is inside #app");
        var blocking = new List<string>();
        foreach (System.Text.RegularExpressions.Match link in Links().Matches(document))
        {
            if (!Rel().Match(link.Value).Groups[1].Value.Split(' ').Contains("stylesheet", StringComparer.OrdinalIgnoreCase)) continue;
            // A stylesheet whose media never matches is fetched and applied to nothing: it waits for nobody.
            if (Media().Match(link.Value) is { Success: true } media && media.Groups[1].Value.Trim() == "not all") continue;
            blocking.Add(Href().Match(link.Value).Groups[1].Value);
        }
        foreach (System.Text.RegularExpressions.Match script in ScriptsWithSource().Matches(document))
        {
            if (script.Index > content || WaitsForTheParse().IsMatch(script.Value)) continue;
            blocking.Add(script.Value);
        }
        return blocking;
    }

    /// <summary>The address of the fetch after the content that warms the cache, or null.</summary>
    private static string? Fetched(string document) =>
        Links().Matches(document).Select(link => link.Value).SingleOrDefault(link => link.Contains("media=\"not all\""))
            is { } fetch ? Href().Match(fetch).Groups[1].Value : null;

    private static string HeadOf(string document) => document[..document.IndexOf("</head>", StringComparison.Ordinal)];

    /// <summary>The hash the shell names the file of <paramref name="sheet"/> by.</summary>
    private static string HashOf(string sheet) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(sheet)))[..16];

    private static async Task<HttpResponseMessage> Request(HttpClient client, string route, string? cookie = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, route);
        request.Headers.AcceptLanguage.ParseAdd("en");
        if (cookie is not null) request.Headers.Add("Cookie", cookie);
        var response = await client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return response;
    }

    private static string? ShellCookie(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var cookies)
            ? cookies.FirstOrDefault(cookie => cookie.StartsWith(ShellResources.CookieName + "=", StringComparison.Ordinal))
            : null;

    /// <summary>An app of this assembly's pages that links the shell's stylesheet, under a consent policy when one is given.</summary>
    private static async Task<WebApplication> Linked(Action<CookiePolicyOptions>? consent = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddUI(options => options.ScanAssembly(Assembly.GetExecutingAssembly()).UseLinkedShellStylesheet());
        if (consent is not null) builder.Services.Configure(consent);
        var app = builder.Build();
        if (consent is not null) app.UseCookiePolicy();
        app.MapUI();
        await app.StartAsync();
        return app;
    }

    // ---- By default every document carries the sheet.

    /// <summary>
    /// The guard on every route of the dashboard, by default: a first visit, and a browser that holds the cookie an app that
    /// linked the sheet would have set, both paint from the document alone, which carries the sheet, links it nowhere and
    /// sets no cookie.
    /// </summary>
    [Fact]
    public async Task ByDefault_EveryRoute_PaintsFromItsDocumentAlone()
    {
        // A client that sends a cookie only where the test says so: every request is a visit of its own.
        var client = site.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var home = await Request(client, "/");
        var cookie = $"{ShellResources.CookieName}={HashOf(ShellSheet.Carried(await home.Content.ReadAsStringAsync())!)}";
        var faults = new List<string>();
        foreach (var route in DashboardSite.Routes)
        foreach (var sent in new[] { null, cookie })
        {
            using var response = await Request(client, route, sent);
            var document = await response.Content.ReadAsStringAsync();
            var visit = sent is null ? "a first visit" : "a visit with the cookie";
            faults.AddRange(RenderBlocking(document).Select(url => $"{route}, {visit}, waits for {url} before its first paint"));
            if (ShellSheet.Carried(HeadOf(document)) is null) faults.Add($"{route}, {visit}, carries no shell stylesheet in its head");
            if (ShellSheet.LinkedUrl(document) is { } linked) faults.Add($"{route}, {visit}, links {linked}");
            if (ShellCookie(response) is { } set) faults.Add($"{route}, {visit}, sets {set}");
        }

        faults.Should().BeEmpty("by default every document carries the sheet its first paint needs, and nothing varies by a cookie");
    }

    // ---- Under UseLinkedShellStylesheet the first page carries the sheet and a later one links it.

    /// <summary>
    /// The guard on a first visit, under the option: each page paints from its document, which carries the very file a later
    /// page links, fetches that file once its content is read without waiting for it, and sets the cookie naming it.
    /// </summary>
    [Fact]
    public async Task Linked_AFirstVisit_PaintsFromItsDocument_AndFetchesTheFileWithoutWaiting()
    {
        await using var app = await Linked();
        var client = app.GetTestClient();
        foreach (var route in OwnRoutes)
        {
            using var response = await Request(client, route);
            var document = await response.Content.ReadAsStringAsync();

            RenderBlocking(document).Should().BeEmpty($"{route} on a first visit waits for nothing");
            var carried = ShellSheet.Carried(HeadOf(document));
            carried.Should().NotBeNull();
            var url = Fetched(document);
            url.Should().MatchRegex("^/_equantic/shell/[0-9a-f]{16}\\.css$");
            document.IndexOf(url!, StringComparison.Ordinal).Should().BeGreaterThan(document.IndexOf("<div id=\"app\"", StringComparison.Ordinal),
                "the fetch starts after the page's content, behind everything the page needs");
            using var file = await client.GetAsync(url);
            (await file.Content.ReadAsStringAsync()).Should().Be(carried, "the document carries the very file it links later");
            file.Headers.CacheControl!.ToString().Should().Be("public, max-age=31536000, immutable");
            ShellCookie(response).Should().StartWith($"{ShellResources.CookieName}={HashOf(carried!)};")
                .And.Contain("path=/").And.Contain("httponly").And.Contain("samesite=lax");
        }
    }

    /// <summary>The guard on a later visit, under the option: the one file the page waits for is the one the cache holds.</summary>
    [Fact]
    public async Task Linked_ABrowserWhoseCookieNamesTheSheet_IsSentTheLink_AndNothingElse()
    {
        await using var app = await Linked();
        var client = app.GetTestClient();
        using var first = await Request(client, OwnRoutes[0]);
        var cookie = ShellCookie(first)!.Split(';')[0];
        var url = Fetched(await first.Content.ReadAsStringAsync());

        using var later = await Request(client, OwnRoutes[1], cookie);
        var document = await later.Content.ReadAsStringAsync();

        RenderBlocking(document).Should().Equal([url], "the one file a later page waits for is the one the browser fetched");
        HeadOf(document).Should().Contain($"<link rel=\"stylesheet\" href=\"{url}\"");
        ShellSheet.Carried(document).Should().BeNull("the option saves the sheet's bytes on every page after the first");
        Fetched(document).Should().BeNull("nothing is fetched twice");
        ShellCookie(later).Should().BeNull("the cookie already says it");
    }

    /// <summary>A cookie naming a sheet the app no longer paints from (another theme, another mode, another release) is a
    /// first visit for the sheet it paints from now.</summary>
    [Fact]
    public async Task Linked_ACookieNamingAnotherSheet_IsAFirstVisit()
    {
        await using var app = await Linked();
        using var response = await Request(app.GetTestClient(), OwnRoutes[0], $"{ShellResources.CookieName}=0123456789abcdef");
        var document = await response.Content.ReadAsStringAsync();

        RenderBlocking(document).Should().BeEmpty();
        ShellSheet.Carried(document).Should().NotBeNull();
        ShellCookie(response).Should().NotBeNull().And.NotStartWith($"{ShellResources.CookieName}=0123456789abcdef");
    }

    /// <summary>
    /// The cookie is the app's consent policy's to allow: under one that has not been given, nothing is written, and every
    /// page carries the sheet as by default.
    /// </summary>
    [Fact]
    public async Task Linked_WithoutConsentForTheCookie_EveryPageCarriesTheSheet_AndNothingIsWritten()
    {
        await using var app = await Linked(policy => policy.CheckConsentNeeded = _ => true);
        using var response = await Request(app.GetTestClient(), OwnRoutes[0]);
        var document = await response.Content.ReadAsStringAsync();

        ShellSheet.Carried(document).Should().NotBeNull();
        RenderBlocking(document).Should().BeEmpty();
        Fetched(document).Should().BeNull("a fetch no cookie remembers would only be spent again");
        ShellCookie(response).Should().BeNull();
    }

    /// <summary>The instrument, on the document #2283 served: a linked sheet in the head is a wait.</summary>
    [Fact]
    public void ALinkedSheetInTheHead_IsAWait() =>
        RenderBlocking("<html><head><link rel=\"stylesheet\" href=\"/a.css\"><link rel=\"stylesheet\" href=\"/b.css\" media=\"not all\">"
                       + "<script src=\"/c.js\"></script><script src=\"/d.js\" defer></script></head><body><div id=\"app\"></div>"
                       + "<script src=\"/e.js\"></script></body></html>")
            .Should().Equal("/a.css", "<script src=\"/c.js\">");
}
