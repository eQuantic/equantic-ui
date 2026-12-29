using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace eQuantic.UI.Testing.Tests;

/// <summary>
/// A served page hydrated in a test (#1775): each defect a real site met only once its pages hydrated, on a
/// page of <c>tests/HydrationSite</c>, fails <see cref="HydrationAssert"/> with a message that names it, and a
/// page that hydrates as the server drew it passes. The site is built from the source tree and served by
/// Kestrel; its scripts run in happy-dom under the embedded bun its build used.
/// </summary>
[Collection(nameof(HydrationSiteDrawsCollection))]
public class HydrationAssertTests(HydrationSiteFactory site) : IClassFixture<HydrationSiteFactory>
{
    private static async Task<HydrationException> Fails(Func<Task> hydrate) =>
        (await hydrate.Should().ThrowAsync<HydrationException>()).Which;

    [Fact]
    public async Task APageThatHydratesAsTheServerDrewIt_Passes()
    {
        var report = await HydrationAssert.PageAsync(site, "/");

        report.Passed.Should().BeTrue(report.ToString());
        report.Page.Should().Be("HomePage");
        report.RoutedPage.Should().Be("HomePage");
        report.Hydrated.Should().BeTrue();
        report.Differences.Should().BeEmpty();
    }

    /// <summary>The site registered its own class for the consent, and the browser went on answering with its own: the page
    /// said "Unknown" where the server said "Denied", and the banner's page drew the banner the server had not (#2967).</summary>
    [Theory]
    [InlineData("/consent/asked")]
    [InlineData("/consent/drawn")]
    public async Task ACapabilityTheSiteAnswersItself_IsAnsweredTheSameInTheBrowser(string route)
    {
        var report = await HydrationAssert.PageAsync(site, route);

        report.Passed.Should().BeTrue(report.ToString());
    }

    /// <summary>A null text of a class library whose project leaves nullable types off, which is C#'s default, shows nothing on both
    /// sides, beside a site that turns them on: the browser showed "null" (#3321).</summary>
    [Fact]
    public async Task ANullTextOfALibraryWithNoNullable_ShowsNothingInTheBrowser()
    {
        using (var client = site.CreateClient())
            (await client.GetStringAsync("/signed")).Should().Contain("Signed by Ana, for AnaAna.").And.Contain("Signed by , for .")
                .And.Contain("Left by [].");

        var report = await HydrationAssert.PageAsync(site, "/signed");

        report.Passed.Should().BeTrue(report.ToString());
    }

    [Fact]
    public async Task ALabelTheBrowserDrawsBlank_IsNamedWithBothTexts()
    {
        var failure = await Fails(() => HydrationAssert.PageAsync(site, "/labels"));

        failure.Report.Differences.Should().ContainSingle(difference => difference.Kind == "text")
            .Which.Should().Match<HydrationDifference>(difference => difference.Server == "Our cakes" && difference.Client == "");
        failure.Message.Should().Contain("was 'Our cakes' on the server and '' in the browser");
    }

    [Fact]
    public async Task AnIconSizeTheBrowserRefuses_IsNamedByWhatItThrew()
    {
        var failure = await Fails(() => HydrationAssert.PageAsync(site, "/icon"));

        const string refusal = "An icon's size is a finite number of dp above zero.";
        failure.Report.Errors.Should().Contain(error => error.Contains(refusal, StringComparison.Ordinal));
        failure.Message.Should().Contain("the page reported an error").And.Contain(refusal);
    }

    [Fact]
    public async Task AStringTheServerKeptInTheFirstRequestsLanguage_IsNamedWithBothTexts()
    {
        using (var client = site.CreateClient())
        {
            using var first = new HttpRequestMessage(HttpMethod.Get, "/greeting");
            first.Headers.AcceptLanguage.ParseAdd("pt-BR");
            (await client.SendAsync(first)).EnsureSuccessStatusCode();
        }

        var failure = await Fails(() => HydrationAssert.PageAsync(site, "/greeting"));

        failure.Message.Should().Contain("was 'Olá' on the server and 'Hello' in the browser");
    }

    [Fact]
    public async Task APathTheRouterGivesAnotherPage_IsNamedWithBothPages()
    {
        var failure = await Fails(() => HydrationAssert.PageAsync(site, "/promo"));

        failure.Report.Page.Should().Be("CataloguePage");
        failure.Report.RoutedPage.Should().Be("PromoPage");
        failure.Message.Should().Contain("the server drew CataloguePage, the browser's router chose PromoPage for /promo");
    }

    /// <summary>A redirected page is drawn where it was served: the window, the router and the report stand at
    /// the address the redirect led to, not the one asked for.</summary>
    [Fact]
    public async Task ARedirectedPage_IsDrawnWhereItWasServed()
    {
        var report = await HydrationAssert.PageAsync(site, "/?go=catalogue");

        report.Address.Should().EndWith("/catalogue");
        report.Page.Should().Be("CataloguePage");
        report.RoutedPage.Should().Be("CataloguePage");
    }

    /// <summary>
    /// A page that matches patterns draws in the browser what .NET drew on the server (#1131), and it alone fetches the
    /// regular expressions' twin.
    /// </summary>
    [Fact]
    public async Task APageThatMatchesPatterns_HydratesAsTheServerDrewIt_AndAloneFetchesTheTwin()
    {
        var report = await HydrationAssert.PageAsync(site, "/patterns");

        report.Differences.Should().BeEmpty();
        using var client = site.CreateClient();
        var served = await client.GetStringAsync("/patterns");
        served.Should().Contain("Host: Equantic-UI").And.Contain("Swapped: Smith, John").And.Contain("Refused: Invalid pattern");
        served.Should().Contain("/regex.js", "the page's document preloads the twin's module");
        (await client.GetStringAsync("/")).Should().NotContain("/regex.js", "a page with no pattern downloads none of it");
    }

    /// <summary>
    /// A page whose module imports a shared chunk for its side effects alone hydrates (#1804). The bundler writes
    /// that import with no space after <c>import</c>, and the harness left it relative, which bun could not resolve
    /// among the modules it fetches from the server: the boot failed, and so did 15 of a real site's 18 pages.
    /// </summary>
    [Fact]
    public async Task APageThatImportsAChunkForItsSideEffects_Hydrates()
    {
        using (var client = site.CreateClient())
        {
            var module = await client.GetStringAsync("/_equantic/ShelfOnePage.js");
            module.Should().MatchRegex(@"(^|;)import""\./[^""]+\.js"";",
                "the shelf page imports the ribbon's chunk for its side effects alone, or this case proves nothing");
        }

        var report = await HydrationAssert.PageAsync(site, "/shelf/one");

        report.Passed.Should().BeTrue(report.ToString());
        report.Page.Should().Be("ShelfOnePage");
        report.Hydrated.Should().BeTrue();
    }

    /// <summary>
    /// A page with a section that names its own faces hydrates as the server drew it (#2300): the section's
    /// column carries the face scope on both sides, and the face the section ships, one of the site's own,
    /// is declared by the stylesheet the page links, as every face of an app's catalog is.
    /// </summary>
    [Fact]
    public async Task APageWithASectionThatNamesItsFaces_Hydrates_WithTheScopeAndItsFaceDeclared()
    {
        using (var client = site.CreateClient())
        {
            var page = await client.GetStringAsync("/branded");
            page.Should().Contain("class=\"eq-face-scope ", "the section's own column carries the scope");
            var sheet = System.Text.RegularExpressions.Regex.Match(page, "<link rel=\"stylesheet\" href=\"(?<href>[^\"]+)\">").Groups["href"].Value;
            (await client.GetStringAsync(sheet)).Should().Contain("@font-face { font-family: \"eQuantic Test Face\";",
                "the face the section ships is declared before its text is drawn");
        }

        var report = await HydrationAssert.PageAsync(site, "/branded");

        report.Passed.Should().BeTrue(report.ToString());
        report.Page.Should().Be("BrandedPage");
        report.Hydrated.Should().BeTrue();
        report.Differences.Should().BeEmpty();
    }

    /// <summary>
    /// A page with a section on another spacing grid hydrates as the server drew it (#2448): the section and the one nested
    /// in it each carry the space scope on both sides, and what stands outside carries none. The computed pixels are
    /// <c>tests/e2e/tests/space-scope.spec.ts</c>'s, which no CI job runs; this holds the markup both producers agree on.
    /// </summary>
    [Fact]
    public async Task APageWithSectionsOnOtherSpacingGrids_Hydrates_WithTheirScopes()
    {
        using (var client = site.CreateClient())
        {
            var page = await client.GetStringAsync("/spacing");
            System.Text.RegularExpressions.Regex.Matches(page, "eq-space-scope").Should().HaveCount(2,
                "the section and the one nested in it each declare their scale on their own element");
        }

        var report = await HydrationAssert.PageAsync(site, "/spacing");

        report.Passed.Should().BeTrue(report.ToString());
        report.Page.Should().Be("SpacingPage");
        report.Hydrated.Should().BeTrue();
        report.Differences.Should().BeEmpty();
    }

    /// <summary>
    /// A page with sections of other colours hydrates as the server drew it (#2310, #2311): each section carries its colour
    /// scope on both sides, the one that goes back to the page's theme included, and what stands outside carries none. What
    /// a browser paints is <c>tests/e2e/tests/colour-scope.spec.ts</c>'s, which no CI job runs.
    /// </summary>
    [Fact]
    public async Task APageWithSectionsOfOtherColours_Hydrates_WithTheirScopes()
    {
        using (var client = site.CreateClient())
        {
            var page = await client.GetStringAsync("/colours");
            System.Text.RegularExpressions.Regex.Matches(page, "class=\"[^\"]*eq-color-scope").Should().HaveCount(5,
                "the section, the one nested in it, the two under a box and the one in a control each declare their colours on their own element");
        }

        var report = await HydrationAssert.PageAsync(site, "/colours");

        report.Passed.Should().BeTrue(report.ToString());
        report.Page.Should().Be("ColoursPage");
        report.Hydrated.Should().BeTrue();
        report.Differences.Should().BeEmpty();
    }

    /// <summary>A link escaped in a component with <c>Uri.EscapeDataString</c> is the same on both sides (#1805).</summary>
    [Fact]
    public async Task ALinkEscapedInAComponent_IsTheSameOnBothSides()
    {
        var report = await HydrationAssert.PageAsync(site, "/share");

        report.Passed.Should().BeTrue(report.ToString());
        report.Differences.Should().BeEmpty();
    }

    /// <summary>
    /// A page that draws frames while it hydrates hydrates, and each frame stays empty: nothing is fetched from its
    /// address, and the posts the page sends it as soon as it is drawn reach a document that hears nothing. The
    /// harness refused every frame's page with an error the page's own console received, so a back office that
    /// frames the site it edits failed on every width, whatever its hydration did.
    /// </summary>
    [Fact]
    public async Task APageThatDrawsFrames_Hydrates_AndItsFramesFetchNothing()
    {
        var asked = Program.FramedRequests;

        var report = await HydrationAssert.PageAsync(site, "/frame");

        Program.FramedRequests.Should().Be(asked, "a frame stays empty: nothing is fetched from its address");
        report.Passed.Should().BeTrue(report.ToString());
        report.Page.Should().Be("FramePage");
        report.Hydrated.Should().BeTrue();
        report.Differences.Should().BeEmpty();
    }

    /// <summary>A frame the browser draws otherwise than the server is named, as any other element is.</summary>
    [Fact]
    public async Task AFrameTheBrowserDrawsOtherwise_IsNamedWithBothAddresses()
    {
        var failure = await Fails(() => HydrationAssert.PageAsync(site, "/frame/drifted"));

        failure.Report.Errors.Should().BeEmpty();
        failure.Report.Differences.Should().ContainSingle()
            .Which.Should().Match<HydrationDifference>(difference => difference.Kind == "attribute" && difference.Name == "src"
                && difference.Server == "/framed?drawn=server" && difference.Client == "/framed");
        failure.Message.Should().Contain("was '/framed?drawn=server' on the server and '/framed' in the browser");
    }

    /// <summary>
    /// A page is drawn for the cookies the test gives (#2102): they reach its prefetch, and its server action carries
    /// them once it is mounted. The harness asked for the page with none, so a page drawn for a cookie could only be
    /// hydrated in its anonymous form, and whatever the cookie turned on was never hydrated.
    /// </summary>
    [Fact]
    public async Task APageDrawnForTheCookiesTheTestGives_Hydrates_AndItsServerActionCarriesThem()
    {
        var report = await HydrationAssert.PageAsync(site, "/cookie",
            new HydrationOptions { Cookies = new Dictionary<string, string> { ["hydration-word"] = "Given" } });

        report.Passed.Should().BeTrue(report.ToString());
        report.Page.Should().Be("CookiePage");
        report.Errors.Should().BeEmpty("the page was drawn with the word, and its server action heard the same");
    }

    /// <summary>
    /// A cookie a redirect sets reaches the page it leads to, HttpOnly as it was set, as a site's preview link turns its
    /// ticket into a cookie before it sends the browser to the page.
    /// </summary>
    [Fact]
    public async Task ACookieARedirectSets_ReachesThePageItLeadsTo()
    {
        var report = await HydrationAssert.PageAsync(site, "/cookie/set?word=Redirected&to=%2Fcookie");

        report.Passed.Should().BeTrue(report.ToString());
        report.Address.Should().EndWith("/cookie");
        report.Errors.Should().BeEmpty("the cookie the redirect set reached the page and its server action");
    }

    /// <summary>
    /// A Secure cookie a redirect sets reaches the page and its server action on the loopback, where the test serves the
    /// app and a browser sends it, though the address is plain http.
    /// </summary>
    [Fact]
    public async Task ASecureCookie_ReachesThePageAndItsServerAction_OnTheLoopback()
    {
        var report = await HydrationAssert.PageAsync(site, "/cookie/set?word=Secured&secure=true&to=%2Fcookie");

        report.Passed.Should().BeTrue(report.ToString());
        report.Errors.Should().BeEmpty("a browser sends a Secure cookie to the loopback, to its server actions too");
    }

    /// <summary>
    /// A `__Host-` cookie reaches the page's server action on the loopback too. happy-dom refuses a cookie of that prefix
    /// without Secure, and the window's jar cannot keep Secure there, where happy-dom would then send it nowhere, so a
    /// cookie written to it as a script writes one was dropped and the server action heard nothing.
    /// </summary>
    [Fact]
    public async Task AHostPrefixedCookie_ReachesThePageAndItsServerAction_OnTheLoopback()
    {
        var report = await HydrationAssert.PageAsync(site, "/cookie/set?word=Hosted&secure=true&host=true&to=%2Fcookie");

        report.Passed.Should().BeTrue(report.ToString());
        report.Errors.Should().BeEmpty("a browser keeps a Secure __Host- cookie on the loopback and sends it to the server actions");
    }

    /// <summary>
    /// A page that keeps the navigator in a field starts, and its navigator is the browser's own: it is in no data the
    /// page sends, where the server's arrived and the page was replaced with the message of one that failed (#2771).
    /// </summary>
    [Fact]
    public async Task APageThatKeepsItsNavigator_Hydrates()
    {
        var report = await HydrationAssert.PageAsync(site, "/hands");

        report.Passed.Should().BeTrue(report.ToString());
        report.Page.Should().Be("HandsPage");
        report.Errors.Should().BeEmpty("the navigator the page kept stands at the page");
    }

    /// <summary>The example the wiki gives: what the prefetch loaded is in the form's field in the HTML and once the page
    /// started, though the form itself is each side's own.</summary>
    [Fact]
    public async Task AFormFilledFromWhatThePageLoaded_HoldsItOnBothSides()
    {
        using var client = site.CreateClient();
        var served = await client.GetStringAsync("/profile");

        var report = await HydrationAssert.PageAsync(site, "/profile");

        served.Should().Contain("value=\"Ada\"");
        report.Passed.Should().BeTrue(report.ToString());
        report.Html.Should().Contain("value=\"Ada\"");
    }

    /// <summary>
    /// A page that keeps the editor it builds from the file it loads is served with the file (#3117). The server built the page
    /// before its data, kept the editor of the empty text, and wrote that one: the file came with the browser's scripts.
    /// </summary>
    [Fact]
    public async Task AnEditorAPageKeeps_IsServedWithTheFileThePageLoaded()
    {
        using var client = site.CreateClient();
        var served = await client.GetStringAsync("/open-file");

        var report = await HydrationAssert.PageAsync(site, "/open-file");

        served.Should().Contain(">harbour<").And.Contain(">lighthouse<");
        report.Passed.Should().BeTrue(report.ToString());
        report.Html.Should().Contain(">harbour<").And.Contain(">lighthouse<");
    }

    /// <summary>
    /// A page that holds a focus node, a sheet, an editor, a form with a rule or an object of the app's beside what its
    /// prefetch loads starts, and what it holds works: each page uses its own once mounted, and throws when it is not whole
    /// (#2922). An object of the app's crosses, and the browser draws the owner the server loaded.
    /// </summary>
    [Theory]
    [InlineData("/search", "SearchPage", "The keyboard is on Lisbon.", "_field", "_scope", "_results")]
    [InlineData("/ledger", "LedgerPage", "Ledger", "_sheet")]
    [InlineData("/snippet", "SnippetPage", "2 lines", "_code")]
    [InlineData("/sign-in", "SignInPage", "Email", "_form")]
    [InlineData("/basket", "BasketPage", "Ada has 0, 0 added here.")]
    public async Task WhatAPageWorksWith_IsTheBrowsersOwnAndWorks(string path, string page, string shown, params string[] held)
    {
        using var client = site.CreateClient();
        var served = await client.GetStringAsync(path);

        var report = await HydrationAssert.PageAsync(site, path);

        report.Passed.Should().BeTrue(report.ToString());
        report.Page.Should().Be(page);
        report.Errors.Should().BeEmpty("the page uses what it holds once it is mounted");
        report.Html.Should().Contain(shown);
        foreach (var member in held) served.Should().NotContain($"\"{member}\"", "the server's own says nothing to the browser");
    }

    /// <summary>The same page without its cookie fails, so a row of a page drawn for a cookie cannot pass vacuously.</summary>
    [Fact]
    public async Task APageDrawnForACookie_FailsWithout()
    {
        var failure = await Fails(() => HydrationAssert.PageAsync(site, "/cookie"));

        failure.Report.Errors.Should().ContainSingle(error => error.Contains("The page was drawn with no cookie.", StringComparison.Ordinal));
    }

    /// <summary>A cookie no browser could hold is refused before anything is served, naming it.</summary>
    [Theory]
    [InlineData("bad;name", "value", "'bad;name' is not a cookie name")]
    [InlineData("", "value", "'' is not a cookie name")]
    [InlineData("word", "two words", "The cookie 'word' has a value no browser would send")]
    [InlineData("word", "a;b", "The cookie 'word' has a value no browser would send")]
    public async Task ACookieNoBrowserCouldHold_IsRefused(string name, string value, string said)
    {
        var refused = await FluentActions.Awaiting(() => HydrationAssert.PageAsync(site, "/",
                new HydrationOptions { Cookies = new Dictionary<string, string> { [name] = value } }))
            .Should().ThrowAsync<ArgumentException>();

        refused.Which.Message.Should().Contain(said);
    }

    /// <summary>In development the browser itself says it, naming both pages and the docs (#1778).</summary>
    [Fact]
    public async Task InDevelopment_TheBrowserSaysTheRouterChoseAnotherPage()
    {
        var failure = await Fails(() => HydrationAssert.PageAsync(site, "/promo"));

        failure.Report.Errors.Should().ContainSingle(error => error.Contains("the router chose", StringComparison.Ordinal))
            .Which.Should().Contain("the server drew CataloguePage, the router chose PromoPage for /promo")
            .And.Contain("wiki/ServerIntegration#the-router-and-the-server-choose-the-same-page");
    }

    /// <summary>In production the browser says nothing, and the test still fails: the report reads what each chose.</summary>
    [Fact]
    public async Task InProduction_TheBrowserSaysNothing_AndTheTestStillFails()
    {
        await using var production = site.WithWebHostBuilder(host => host.UseEnvironment("Production"));

        var failure = await Fails(() => HydrationAssert.PageAsync(production, "/promo"));

        failure.Report.Errors.Should().BeEmpty();
        failure.Report.RoutedPage.Should().Be("PromoPage");
        failure.Message.Should().Contain("the browser's router chose PromoPage");
    }

    /// <summary>
    /// A page that composes by the person's request for less motion, under a browser that asks for it (#499): the
    /// server drew it moving, hydration adopts that markup as it is, and the page then rests, its animated value at
    /// its target.
    /// </summary>
    [Fact]
    public async Task UnderABrowserThatAsksForLessMotion_APageHydratesAsServed_ThenRests()
    {
        var report = await HydrationAssert.PageAsync(site, "/motion", new HydrationOptions { ReducedMotion = true });

        report.Passed.Should().BeTrue(report.ToString());
        report.Hydrated.Should().BeTrue();
        report.Differences.Should().BeEmpty();
        report.Html.Should().Contain("Resting").And.Contain("value 1.00").And.NotContain("Moving");
    }

    /// <summary>The same page under a browser with no preference keeps moving as the server drew it.</summary>
    [Fact]
    public async Task UnderABrowserWithNoPreference_APageKeepsMoving()
    {
        var report = await HydrationAssert.PageAsync(site, "/motion");

        report.Passed.Should().BeTrue(report.ToString());
        report.Html.Should().Contain("Moving").And.NotContain("Resting").And.NotContain("value 1.00");
    }

    /// <summary>
    /// A browser on a dark system (#2613): the server drew the page light, since nobody chose a mode and it cannot know
    /// the system's, hydration adopts that markup as it is, and what shows the mode then says dark.
    /// </summary>
    [Fact]
    public async Task OnADarkSystem_APageHydratesAsServed_ThenShowsTheModeItIsDrawnIn()
    {
        var report = await HydrationAssert.PageAsync(site, "/mode", new HydrationOptions { SystemMode = ThemeMode.Dark });

        report.Passed.Should().BeTrue(report.ToString());
        report.Hydrated.Should().BeTrue();
        report.Differences.Should().BeEmpty();
        report.Html.Should().Contain("Drawn dark").And.NotContain("Drawn light");
    }

    [Fact]
    public async Task OnALightSystem_ThatPageStaysAsServed()
    {
        var report = await HydrationAssert.PageAsync(site, "/mode");

        report.Passed.Should().BeTrue(report.ToString());
        report.Html.Should().Contain("Drawn light").And.NotContain("Drawn dark");
    }

    /// <summary>The mode the visitor chose is what the server drew, so a system in the other one moves nothing.</summary>
    [Fact]
    public async Task ARememberedChoice_IsNotMovedByTheSystem()
    {
        var report = await HydrationAssert.PageAsync(site, "/mode", new HydrationOptions
        {
            SystemMode = ThemeMode.Dark, Cookies = new Dictionary<string, string> { ["eq-theme"] = "light" },
        });

        report.Passed.Should().BeTrue(report.ToString());
        report.Html.Should().Contain("Drawn light").And.NotContain("Drawn dark");
    }
}
