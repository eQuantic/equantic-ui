using Microsoft.AspNetCore.Http;
using System.Net;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The language as the first path segment, declared ONCE (<c>UseCultureRoutes</c>) and honoured by
/// the endpoints, the negotiated culture, the client's route table, the hreflang group and every
/// in-app href — all on the platform's own pieces: a route constraint, the built-in route-data
/// culture provider, <c>RequestLocalizationOptions</c> configured through DI.
/// </summary>
public class CultureRouteTests
{
    private sealed class PricingPage : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) =>
            new Link("/about", new Text("About", TypeRole.Heading));
    }

    private sealed class AboutPage : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => new Text("About", TypeRole.Heading);
    }

    private sealed class HomePage : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => new Text("Home", TypeRole.Heading);
    }

    /// <summary>A page stating its canonical once, in the default language's spelling.</summary>
    private sealed class TermsPage : StatelessComponent, eQuantic.UI.Server.Metadata.IHandleMetadata
    {
        public void ConfigureMetadata(eQuantic.UI.Server.Metadata.SeoBuilder seo) => seo.Canonical("https://site.test/terms");

        public override VisualNode Build(ComponentContext context) => new Text("Terms", TypeRole.Heading);
    }

    private static async Task<(WebApplication App, HttpClient Client)> StartAppAsync(bool lambdaOverload = false)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            WebRootPath = Directory.CreateTempSubdirectory("eq-culture-routes-").FullName,
        });
        builder.WebHost.UseTestServer();
        builder.Services.AddUI(options =>
        {
            options.ServerRendering = true;
            options.ScanAssembly(typeof(CultureRouteTests).Assembly);
            options.UseCultureRoutes("en", "pt-BR", "es");
        });

        var app = builder.Build();
        // The easy path reads the options AddUI configured; the lambda overload builds its own and
        // names the list again — both must land in the same place.
        if (lambdaOverload) app.UseRequestLocalization(o => o.UseCultureRoutes("en", "pt-BR", "es"));
        else app.UseRequestLocalization();
        app.MapPage<HomePage>("/", title: "Home");
        app.MapPage<PricingPage>("/pricing", title: "Pricing");
        app.MapPage<AboutPage>("/about", title: "About");
        app.MapPage<TermsPage>("/terms", title: "Terms");
        app.MapUI();
        await app.StartAsync();
        var client = app.GetTestClient();
        client.DefaultRequestHeaders.Accept.ParseAdd("text/html");
        return (app, client);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task APrefixedUrl_RendersInThatLanguage_AndLinksStayInIt(bool lambdaOverload)
    {
        var (app, client) = await StartAppAsync(lambdaOverload);
        await using var _ = app;

        var response = await client.GetAsync("/pt-BR/pricing");
        var html = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        html.Should().Contain("<html lang=\"pt-BR\"");
        // The author wrote `/about`; the render's link policy carried the language.
        html.Should().Contain("href=\"/pt-BR/about\"");
        html.Should().NotContain("href=\"/about\"");
    }

    [Fact]
    public async Task TheDefaultCulture_StaysUnprefixed()
    {
        var (app, client) = await StartAppAsync();
        await using var _ = app;

        var response = await client.GetAsync("/pricing");
        var html = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        html.Should().Contain("<html lang=\"en\"");
        html.Should().Contain("href=\"/about\"");
    }

    [Fact]
    public async Task TheHome_UnderAPrefix_IsTheBareSegment()
    {
        var (app, client) = await StartAppAsync();
        await using var _ = app;

        // `/` under pt-BR is `/pt-BR` — one URL for the home, not a second one with a slash.
        var response = await client.GetAsync("/pt-BR");
        var html = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        html.Should().Contain("<html lang=\"pt-BR\"").And.Contain("Home");
    }

    [Fact]
    public async Task APrefixTheAppNeverDeclared_IsNotALanguage()
    {
        var (app, client) = await StartAppAsync();
        await using var _ = app;

        // The constraint admits the declared prefixes and nothing else: English under /fr/ would
        // let a crawler index a French URL that is not French.
        var response = await client.GetAsync("/fr/pricing");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    /// <summary>
    /// A path nothing serves, asked for UNDER a prefix, is a 404 and not a redirect to itself.
    /// <para>
    /// It redirected forever. The rule "a bare URL in a prefixed language goes to its prefixed
    /// address" read <c>RouteValues["culture"]</c> to decide whether the URL already named its
    /// language — and a request that matched no route at all, which is every 404, has no route
    /// values however plainly its path starts with /pt-BR. So the redirect target was the request's
    /// own URL, and a reader in six of the seven languages of a site got ERR_TOO_MANY_REDIRECTS
    /// instead of a not-found page. Both halves are asserted: the status, and that the response is
    /// not a redirect back to where it came from.
    /// </para>
    /// </summary>
    [Fact]
    public async Task APathNothingServes_UnderAPrefix_IsNotFound_NotARedirectToItself()
    {
        var (app, client) = await StartAppAsync();
        await using var _ = app;
        // The reader's language is the prefixed one, which is what makes the redirect rule apply at
        // all: with the default culture there is nothing to redirect to and the bug never showed.
        client.DefaultRequestHeaders.Add("Cookie", ".AspNetCore.Culture=c%3Dpt-BR%7Cuic%3Dpt-BR");

        var response = await client.GetAsync("/pt-BR/nothing-serves-this");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Headers.Location.Should().BeNull();
    }

    [Fact]
    public async Task ABareUrl_AskedForInAPrefixedLanguage_GoesToItsAddress()
    {
        var (app, client) = await StartAppAsync();
        await using var _ = app;
        // The cookie CultureSwitcher writes — ASP.NET's own, read by its own provider.
        client.DefaultRequestHeaders.Add("Cookie", ".AspNetCore.Culture=c%3Dpt-BR%7Cuic%3Dpt-BR");

        var response = await client.GetAsync("/pricing?tab=2");

        response.StatusCode.Should().Be(HttpStatusCode.Found);
        response.Headers.Location!.ToString().Should().Be("/pt-BR/pricing?tab=2");
    }

    /// <summary>#1296: a path with a character a header cannot carry is redirected in its encoded form.</summary>
    [Fact]
    public async Task ABareUrlWithAnAccent_GoesToItsAddress_Encoded()
    {
        var (app, client) = await StartAppAsync();
        await using var _ = app;
        client.DefaultRequestHeaders.Add("Cookie", ".AspNetCore.Culture=c%3Dpt-BR%7Cuic%3Dpt-BR");

        var response = await client.GetAsync("/not%C3%ADcias");

        response.StatusCode.Should().Be(HttpStatusCode.Found);
        response.Headers.Location!.OriginalString.Should().Be("/pt-BR/not%C3%ADcias");
    }

    /// <summary>The redirect's target is always this app's own: it starts with the language's segment, so
    /// a path that names another host stays a path under it. Driven on the request itself, since an HTTP
    /// client reads such a path as another host before it is sent.</summary>
    [Theory]
    [InlineData("//elsewhere.example/x", "/pt-BR//elsewhere.example/x")]
    [InlineData("/\\elsewhere.example", "/pt-BR/%5Celsewhere.example")]
    public void TheRedirect_StaysOnThisApp_WhateverThePathNames(string path, string expected)
    {
        var options = new UIOptions();
        options.UseCultureRoutes("en", "pt-BR", "es");
        var context = new DefaultHttpContext();
        context.Request.Path = new PathString(path);
        var before = System.Globalization.CultureInfo.CurrentUICulture;
        System.Globalization.CultureInfo.CurrentUICulture = new System.Globalization.CultureInfo("pt-BR");
        try
        {
            UIExtensions.RedirectToLanguageUrl(context, options).Should().BeTrue();
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentUICulture = before;
        }

        context.Response.StatusCode.Should().Be(StatusCodes.Status302Found);
        context.Response.Headers.Location.ToString().Should().Be(expected);
    }

    /// <summary>The guard every culture redirect passes: a path of this origin, never one a browser reads as
    /// another host.</summary>
    [Theory]
    [InlineData("/", true)]
    [InlineData("/pt-BR/pricing?tab=2", true)]
    [InlineData("/pt-BR//elsewhere.example", true)]
    [InlineData("//elsewhere.example", false)]
    [InlineData("/\\elsewhere.example", false)]
    [InlineData("https://elsewhere.example", false)]
    [InlineData("elsewhere.example", false)]
    [InlineData("", false)]
    public void ARedirectTarget_IsLocal_OnlyAsAPathOfThisOrigin(string target, bool local) =>
        UIExtensions.IsLocalPath(target).Should().Be(local);

    [Fact]
    public async Task TheRouteValue_WinsOverTheCookie()
    {
        var (app, client) = await StartAppAsync();
        await using var _ = app;
        client.DefaultRequestHeaders.Add("Cookie", ".AspNetCore.Culture=c%3Des%7Cuic%3Des");

        // A URL naming a language is a promise about what the page says: the provider that reads
        // the segment sits ahead of the cookie's.
        var html = await client.GetStringAsync("/pt-BR/pricing");

        html.Should().Contain("<html lang=\"pt-BR\"");
    }

    [Fact]
    public async Task TheClientTable_AndTheHreflangGroup_FollowTheSameMap()
    {
        var (app, client) = await StartAppAsync();
        await using var _ = app;

        var html = await client.GetStringAsync("/pricing");

        // The browser matches the literal prefixes (its matcher would accept any segment for a
        // constraint it does not know), and learns the map to prefix hrefs it lowers itself.
        var config = ShellConfig.In(html);
        config.GetProperty("routes").EnumerateArray().Select(route => route.GetProperty("pattern").GetString())
            .Should().Contain(["/pt-BR/pricing", "/es/pricing"]);
        config.GetProperty("cultureRoutes").GetProperty("default").GetString().Should().Be("en");
        config.GetProperty("cultureRoutes").GetProperty("prefixed").EnumerateArray().Select(prefix => prefix.GetString())
            .Should().Equal(["pt-BR", "es"]);
        // hreflang from the same map, with no separate policy declared.
        html.Should().Contain("hreflang=\"pt-BR\" href=\"http://localhost/pt-BR/pricing\"");
        html.Should().Contain("hreflang=\"en\" href=\"http://localhost/pricing\"");
        html.Should().Contain("hreflang=\"x-default\" href=\"http://localhost/pricing\"");
    }

    [Fact]
    public void TheMap_ReplacesAPrefix_NeverStacksOne()
    {
        var map = CultureRouteMap.From(["en", "pt-BR"]);

        map.PathFor("pt-BR", "/pricing").Should().Be("/pt-BR/pricing");
        map.PathFor("pt-BR", "/pt-BR/pricing").Should().Be("/pt-BR/pricing");
        map.PathFor("en", "/pt-BR/pricing").Should().Be("/pricing");
        map.PathFor("pt-BR", "/").Should().Be("/pt-BR");
        map.Split("/PT-br/about").Should().Be(("pt-BR", "/about"));
        map.Split("/about").Should().Be(("en", "/about"));
    }

    [Fact]
    public async Task AMappedRoutesTitle_AndAPagesCanonical_FollowTheLanguage_OnANavigationToo()
    {
        var (app, client) = await StartAppAsync();
        await using var _ = app;

        // A title MapPage declares reaches the document, as [Page(Title)] does (#416).
        (await client.GetStringAsync("/pt-BR/pricing")).Should().Contain("<title>Pricing</title>");

        // A navigation's head carries the canonical a full load writes, in the request's language:
        // it went out as the page wrote it, so a Portuguese page told a crawler it was the English one.
        using var request = new HttpRequestMessage(HttpMethod.Get, "/pt-BR/terms");
        request.Headers.Add("X-EQ-Navigate", "1");
        var response = await client.SendAsync(request);
        var payload = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        payload.GetProperty("title").GetString().Should().Be("Terms");
        payload.GetProperty("head").GetString().Should().Contain("href=\"https://site.test/pt-BR/terms\"");
        // And the translation group a full load writes, which the client now replaces as a set.
        payload.GetProperty("head").GetString().Should().Contain("hreflang=\"es\"").And.Contain("hreflang=\"x-default\"");
    }
}
