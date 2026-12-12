using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using eQuantic.UI.Primitives;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// A page's first paint waits for nothing its document does not carry (#2298).
/// <para>
/// #2283 linked the shell's stylesheet, which every page is drawn from, and the first paint of a cold load came twice as
/// late under the benchmark's weak 4G: a render-blocking link costs a round trip after the document's first byte, and its
/// bytes crossed beside every module the head preloads. So a browser that does not have the sheet is sent it in the
/// document, with a cookie naming it and a link that fetches it without blocking anything, and a browser whose cookie
/// names the sheet the page paints from is sent the link, which its cache answers. The routes are the dashboard's, read
/// off its pages, never a list.
/// </para>
/// </summary>
public partial class FirstPaintTests(DashboardSite site) : IClassFixture<DashboardSite>
{
    [Page("/first-paint")]
    public sealed class FirstPaintPage : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => new Text("first paint", TypeRole.BodyM);
    }

    /// <summary>Every <c>&lt;link&gt;</c> start tag of a document.</summary>
    [GeneratedRegex("<link\\b[^>]*>")]
    private static partial Regex Links();

    /// <summary>Every classic or module <c>&lt;script src&gt;</c> start tag of a document.</summary>
    [GeneratedRegex("<script\\b[^>]*\\bsrc=[^>]*>")]
    private static partial Regex ScriptsWithSource();

    /// <summary>The shell's own style element and its text, which opens with the frame's rules.</summary>
    [GeneratedRegex("<style(?: nonce=\"[^\"]+\")?>(#app \\{.*?)</style>", RegexOptions.Singleline)]
    private static partial Regex ShellStyle();

    [GeneratedRegex("\\bmedia=\"([^\"]*)\"")]
    private static partial Regex Media();

    [GeneratedRegex("\\bhref=\"([^\"]*)\"")]
    private static partial Regex Href();

    [GeneratedRegex("\\brel=\"([^\"]*)\"")]
    private static partial Regex Rel();

    /// <summary>
    /// What a browser must fetch before it paints the part of <paramref name="document"/> before its app's content ends:
    /// every stylesheet link whose media can match, and every script with a source that neither waits for the parse
    /// (<c>defer</c>, <c>async</c>, a module) nor comes after the content. Each is named by its address.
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
            if (script.Index > content) continue;
            if (Regex.IsMatch(script.Value, "\\b(defer|async)\\b|type=\"module\"")) continue;
            blocking.Add(script.Value);
        }
        return blocking;
    }

    /// <summary>A client that sends a cookie only where a test says so: every request is a visit of its own.</summary>
    private HttpClient Browser() => site.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

    private static async Task<HttpResponseMessage> Request(HttpClient client, string route, string? cookie = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, route);
        request.Headers.AcceptLanguage.ParseAdd("en");
        if (cookie is not null) request.Headers.Add("Cookie", cookie);
        var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return response;
    }

    private static string? ShellCookie(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var cookies)
            ? cookies.FirstOrDefault(cookie => cookie.StartsWith(ShellResources.CookieName + "=", StringComparison.Ordinal))
            : null;

    [Fact]
    public async Task EveryRoute_OnAFirstVisit_PaintsFromItsDocumentAlone()
    {
        var client = Browser();
        var faults = new List<string>();
        foreach (var route in DashboardSite.Routes)
        {
            using var response = await Request(client, route);
            var document = await response.Content.ReadAsStringAsync();
            faults.AddRange(RenderBlocking(document).Select(url => $"{route} waits for {url} before its first paint"));
            if (!ShellStyle().IsMatch(document[..document.IndexOf("</head>", StringComparison.Ordinal)]))
                faults.Add($"{route} carries no shell stylesheet in its head");
        }

        faults.Should().BeEmpty("a browser that has nothing yet paints from the document it was sent");
    }

    /// <summary>
    /// The sheet a first visit is sent in the document is the file a later page links, byte for byte, and the browser
    /// fetches that file once the document is read, so the cookie that names it tells the truth.
    /// </summary>
    [Fact]
    public async Task AFirstVisit_CarriesTheLinkedSheet_AndFetchesItWithoutWaiting()
    {
        var client = Browser();
        using var response = await Request(client, "/");
        var document = await response.Content.ReadAsStringAsync();

        var inline = ShellStyle().Match(document);
        inline.Success.Should().BeTrue();
        var warm = Links().Matches(document).Select(link => link.Value).Single(link => link.Contains("media=\"not all\""));
        var url = Href().Match(warm).Groups[1].Value;
        url.Should().MatchRegex("^/_equantic/shell/[0-9a-f]{16}\\.css$");
        document.IndexOf(warm, StringComparison.Ordinal).Should().BeGreaterThan(document.IndexOf("<div id=\"app\"", StringComparison.Ordinal),
            "the fetch starts after the page's content, behind everything the page needs");
        (await client.GetStringAsync(url)).Should().Be(inline.Groups[1].Value, "the document carries the very file it links later");
        ShellCookie(response).Should().StartWith($"{ShellResources.CookieName}={url["/_equantic/shell/".Length..^".css".Length]};")
            .And.Contain("path=/").And.Contain("httponly").And.Contain("samesite=lax");
    }

    [Fact]
    public async Task ABrowserWhoseCookieNamesTheSheet_IsSentTheLink_AndNothingElse()
    {
        var client = Browser();
        using var first = await Request(client, "/");
        var cookie = ShellCookie(first)!.Split(';')[0];
        var url = Href().Match(Links().Matches(await first.Content.ReadAsStringAsync()).Single(link => link.Value.Contains("media=\"not all\"")).Value)
            .Groups[1].Value;

        using var later = await Request(client, "/table", cookie);
        var document = await later.Content.ReadAsStringAsync();
        var head = document[..document.IndexOf("</head>", StringComparison.Ordinal)];

        RenderBlocking(document).Should().Equal([url], "the one file a later page waits for is the one the browser's cache holds");
        head.Should().Contain($"<link rel=\"stylesheet\" href=\"{url}\"");
        ShellStyle().IsMatch(document).Should().BeFalse("#2283's saving is kept for every page after the first");
        document.Should().NotContain("media=\"not all\"", "nothing is fetched twice");
        ShellCookie(later).Should().BeNull("the cookie already says it");
    }

    /// <summary>A cookie naming a sheet the app no longer paints from (another theme, another mode, another release) is a
    /// first visit for the sheet it paints from now.</summary>
    [Fact]
    public async Task ACookieNamingAnotherSheet_IsAFirstVisit()
    {
        var client = Browser();
        using var response = await Request(client, "/", $"{ShellResources.CookieName}=0123456789abcdef");
        var document = await response.Content.ReadAsStringAsync();

        RenderBlocking(document).Should().BeEmpty();
        ShellStyle().IsMatch(document).Should().BeTrue();
        ShellCookie(response).Should().NotBeNull().And.NotStartWith($"{ShellResources.CookieName}=0123456789abcdef");
    }

    /// <summary>
    /// The cookie is the app's to allow: under a consent policy that has not been given, nothing is written, and every page
    /// carries the sheet, which paints as soon and fetches nothing the server could not count on.
    /// </summary>
    [Fact]
    public async Task WithoutConsentForTheCookie_EveryPageCarriesTheSheet_AndNothingIsWritten()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddUI(options => options.ScanAssembly(Assembly.GetExecutingAssembly()));
        builder.Services.Configure<CookiePolicyOptions>(policy => policy.CheckConsentNeeded = _ => true);
        await using var app = builder.Build();
        app.UseCookiePolicy();
        app.MapUI();
        await app.StartAsync();

        using var response = await Request(app.GetTestClient(), "/first-paint");
        var document = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        ShellStyle().IsMatch(document).Should().BeTrue();
        RenderBlocking(document).Should().BeEmpty();
        document.Should().NotContain("media=\"not all\"", "a fetch no cookie remembers would only be spent again");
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
