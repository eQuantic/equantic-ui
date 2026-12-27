using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// Track L D4/D5 over the REAL pipeline: culture selection is ASP.NET's
/// (<c>UseRequestLocalization</c>, wired by the APP), and the shell carries the answer —
/// <c>&lt;html lang&gt;</c> from the request's UI culture, and <c>window.__EQ_CULTURE__</c>
/// inlining the catalog that culture resolves to (exact → parent → neutral, a FILE pick because
/// the chain was flattened at build time).
/// </summary>
public class CultureBridgeTests
{
    private static async Task<(WebApplication App, HttpClient Client, string WebRoot)> StartAppAsync(
        bool withCatalogs = true)
    {
        var webRoot = Directory.CreateTempSubdirectory("eq-culture-").FullName;
        if (withCatalogs)
        {
            var strings = Path.Combine(webRoot, "_equantic", "strings");
            Directory.CreateDirectory(strings);
            File.WriteAllText(Path.Combine(strings, "neutral.json"),
                """{"Strings/Hero.Title":"Build products, not plumbing."}""");
            File.WriteAllText(Path.Combine(strings, "pt-BR.json"),
                """{"Strings/Hero.Title":"Construa produtos, não encanamento."}""");
        }

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { WebRootPath = webRoot });
        builder.WebHost.UseTestServer();
        builder.Services.AddUI(options => options.ServerRendering = false);

        var app = builder.Build();
        // The APP wires negotiation (D5) — the SDK only reads the statics the middleware set.
        app.UseRequestLocalization(options =>
        {
            // The cultures are .NET's own, whatever machine runs the suite (#2386). With the account's overrides, which
            // ASP.NET applies by default, a culture named like the account's own takes the account's regional settings, so
            // on a Windows account in pt-BR the request's pt-BR is no longer the culture .NET ships and the page writes its
            // data into the document, as it does for any culture changed from .NET's: these tests are about .NET's own.
            // Set before the cultures are added, which are built with it.
            options.CultureInfoUseUserOverride = false;
            options.AddSupportedUICultures("pt-BR", "fr", "ar");
            options.AddSupportedCultures("pt-BR", "fr", "ar");
        });
        app.MapUI();
        await app.StartAsync();
        return (app, app.GetTestClient(), webRoot);
    }

    private static Task<HttpResponseMessage> GetWithLanguage(HttpClient client, string acceptLanguage)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add("Accept-Language", acceptLanguage);
        return client.SendAsync(request);
    }

    /// <summary>
    /// How a page's format culture travels (#2292). The invariant culture's not at all: it is the runtime's own
    /// (<c>INVARIANT_FORMAT</c>, which <c>format-subset.spec.ts</c> compares with what <c>CultureFormatBridge</c> writes
    /// for it) and the one a page boots in (#2283). A culture .NET ships, as the file the shell links for it, the same for
    /// every page in that culture. One the app changed, which no file holds, written into the document, from the one
    /// serialization the comparison made, and the document writes what it is handed.
    /// </summary>
    [Fact]
    public void AFormatCulture_IsLinked_Written_OrNeither()
    {
        var resources = new ShellResources(new UIOptions(), ServedFonts.Of(Primitives.PhotonTheme.Instance, [], null));
        var context = new Microsoft.AspNetCore.Http.DefaultHttpContext
        {
            RequestServices = new ServiceCollection().BuildServiceProvider(),
        };
        var invariant = System.Globalization.CultureInfo.InvariantCulture;
        var portuguese = System.Globalization.CultureInfo.GetCultureInfo("pt-BR");
        var changed = (System.Globalization.CultureInfo)portuguese.Clone();
        changed.NumberFormat.CurrencySymbol = "BRL";

        resources.FormatOf(invariant).Should().Be(default(ShellResources.CultureFormatLink),
            "the runtime boots in the invariant format");
        var named = resources.FormatOf(portuguese);
        named.Url.Should().MatchRegex("^/_equantic/shell/culture\\.pt-BR\\.[0-9a-f]{16}\\.js$");
        named.Written.Should().BeNull("a named culture's format is the file the shell links, not text every document repeats");
        var own = resources.FormatOf(changed);
        own.Url.Should().BeNull("no file holds a culture the app changed");
        own.Written.Should().Be(Web.CultureFormatBridge.SerializeJson(changed));

        using var plain = JsonDocument.Parse(CultureBridge.BuildCultureData(context, invariant, invariant, resources.FormatOf(invariant).Written));
        using var linked = JsonDocument.Parse(CultureBridge.BuildCultureData(context, invariant, portuguese, named.Written));
        using var written = JsonDocument.Parse(CultureBridge.BuildCultureData(context, invariant, changed, own.Written));

        plain.RootElement.GetProperty("formatName").GetString().Should().BeEmpty();
        plain.RootElement.TryGetProperty("format", out _).Should().BeFalse();
        linked.RootElement.GetProperty("formatName").GetString().Should().Be("pt-BR");
        linked.RootElement.TryGetProperty("format", out _).Should().BeFalse();
        written.RootElement.GetProperty("format").GetProperty("numberFormat").GetProperty("currencySymbol")
            .GetString().Should().Be("BRL", "a culture no file holds still travels, in the document");
    }

    /// <summary>
    /// A request culture the app changed is not the culture .NET ships under its name, so no file holds its data: the page
    /// links none, and its document carries the data the server formatted with, as before #2292. Linked, it would have
    /// handed the browser .NET's own pt-BR, or a file another instance cannot write.
    /// </summary>
    [Fact]
    public async Task ACultureTheAppChanged_TravelsInTheDocument_AndLinksNoFile()
    {
        var custom = (System.Globalization.CultureInfo)System.Globalization.CultureInfo.GetCultureInfo("pt-BR").Clone();
        custom.NumberFormat.CurrencySymbol = "BRL";
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            WebRootPath = Directory.CreateTempSubdirectory("eq-culture-").FullName,
        });
        builder.WebHost.UseTestServer();
        builder.Services.AddUI(options => options.ServerRendering = false);
        await using var app = builder.Build();
        app.UseRequestLocalization(new RequestLocalizationOptions
        {
            DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture(custom),
            SupportedCultures = [custom],
            SupportedUICultures = [custom],
        });
        app.MapUI();
        await app.StartAsync();

        // This app declares no page: its not-found page is drawn from the same shell, culture and all.
        var html = await (await app.GetTestClient().GetAsync("/")).Content.ReadAsStringAsync();

        ShellSheet.CultureDataUrl(html).Should().BeNull("no file holds a culture the app changed");
        CultureData(html).GetProperty("format").GetProperty("numberFormat").GetProperty("currencySymbol").GetString()
            .Should().Be("BRL", "the browser formats with the data the server formatted with");
    }

    [Fact]
    public async Task TheShellSpeaksTheRequestsCulture()
    {
        var (app, client, _) = await StartAppAsync();
        await using var _1 = app;

        var html = await (await GetWithLanguage(client, "pt-BR")).Content.ReadAsStringAsync();

        html.Should().Contain("<html lang=\"pt-BR\"",
            "assistive tech picks pronunciation from the document language");
        html.Should().Contain("window.__EQ_CULTURE__ = {\"name\":\"pt-BR\"");
        html.Should().Contain("Construa produtos",
            "the ACTIVE culture's catalog rides the shell — first paint needs no fetch");
    }

    [Fact]
    public async Task ACultureWithoutItsOwnCatalog_FallsBackToNeutral_ButKeepsItsName()
    {
        var (app, client, _) = await StartAppAsync();
        await using var _1 = app;

        var html = await (await GetWithLanguage(client, "fr")).Content.ReadAsStringAsync();

        html.Should().Contain("<html lang=\"fr\"");
        html.Should().Contain("\"name\":\"fr\"");
        html.Should().Contain("Build products",
            "no fr.json exists — the neutral catalog answers, exactly as ResourceManager would");
    }

    /// <summary>
    /// The page names the catalogs the build wrote, so a switch to a language with none of its own asks
    /// for <c>neutral</c> and nothing else (#825). English in an app whose neutral strings are English
    /// asked for <c>en.json</c>, a 404, on the way to <c>neutral.json</c>.
    /// </summary>
    [Fact]
    public async Task ThePageNamesTheCatalogsTheBuildWrote()
    {
        var (app, client, _) = await StartAppAsync();
        await using var _1 = app;

        var html = await (await GetWithLanguage(client, "pt-BR")).Content.ReadAsStringAsync();

        CultureData(html).GetProperty("catalogs").EnumerateArray().Select(name => name.GetString())
            .Should().Equal("neutral", "pt-BR");
    }

    /// <summary>
    /// A Portuguese culture other than Brazil's reads the neutral <c>pt</c> catalog, which the SDK's
    /// own strings now write (#1221): <c>pt-PT</c> has no catalog of its own, so the walk takes its
    /// parent before the neutral one, as ResourceManager does on the server, while <c>pt-BR</c> keeps
    /// its own.
    /// </summary>
    [Fact]
    public async Task APortugueseCultureWithoutItsOwnCatalog_ReadsItsParents_AndBrazilKeepsItsOwn()
    {
        var webRoot = Directory.CreateTempSubdirectory("eq-culture-").FullName;
        var strings = Path.Combine(webRoot, "_equantic", "strings");
        Directory.CreateDirectory(strings);
        File.WriteAllText(Path.Combine(strings, "neutral.json"), """{"SdkResources/UploadChooseFiles":"Choose files"}""");
        File.WriteAllText(Path.Combine(strings, "pt.json"), """{"SdkResources/UploadChooseFiles":"Escolher ficheiros"}""");
        File.WriteAllText(Path.Combine(strings, "pt-BR.json"), """{"SdkResources/UploadChooseFiles":"Escolher arquivos"}""");

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { WebRootPath = webRoot });
        builder.WebHost.UseTestServer();
        builder.Services.AddUI(options => options.ServerRendering = false);
        await using var app = builder.Build();
        app.UseRequestLocalization(options =>
        {
            options.AddSupportedUICultures("pt-PT", "pt-AO", "pt-BR");
            options.AddSupportedCultures("pt-PT", "pt-AO", "pt-BR");
        });
        app.MapUI();
        await app.StartAsync();
        var client = app.GetTestClient();

        foreach (var culture in new[] { "pt-PT", "pt-AO" })
        {
            var data = CultureData(await (await GetWithLanguage(client, culture)).Content.ReadAsStringAsync());
            data.GetProperty("strings").GetProperty("SdkResources/UploadChooseFiles").GetString()
                .Should().Be("Escolher ficheiros", $"{culture} has no catalog of its own and its parent is pt");
        }

        var brazil = CultureData(await (await GetWithLanguage(client, "pt-BR")).Content.ReadAsStringAsync());
        brazil.GetProperty("strings").GetProperty("SdkResources/UploadChooseFiles").GetString().Should().Be("Escolher arquivos");
        brazil.GetProperty("catalogs").EnumerateArray().Select(name => name.GetString())
            .Should().Equal("neutral", "pt", "pt-BR");
    }

    [Fact]
    public async Task AnAppWithNoCatalog_NamesNone()
    {
        var (app, client, _) = await StartAppAsync(withCatalogs: false);
        await using var _1 = app;

        var html = await (await GetWithLanguage(client, "pt-BR")).Content.ReadAsStringAsync();

        CultureData(html).GetProperty("catalogs").GetArrayLength().Should().Be(0);
    }

    /// <summary>
    /// The FORMAT culture travels on every page, catalog or not (#471): an app with no resx was
    /// handed no culture at all, so the browser formatted in its host's locale while the server
    /// formatted in the request's, and the SSR markup and the hydrated page printed one number two
    /// ways. The strings travel only when there are some.
    /// </summary>
    [Fact]
    public async Task NoCatalogsAtAll_StillCarriesTheFormatCulture_AndNoStrings()
    {
        var (app, client, _) = await StartAppAsync(withCatalogs: false);
        await using var _1 = app;

        var html = await (await GetWithLanguage(client, "pt-BR")).Content.ReadAsStringAsync();

        html.Should().Contain("<html lang=\"pt-BR\"", "the language is true even with no strings");
        var data = CultureData(html);
        data.GetProperty("formatName").GetString().Should().Be("pt-BR");
        data.TryGetProperty("strings", out _).Should().BeFalse("an app with no resx has no strings to send");
        data.TryGetProperty("format", out _).Should().BeFalse("the format culture's data is the file the page links");
        html.Should().NotContain("\"numberFormat\"", "no document carries a culture's format data (#2292)");
        var format = await LinkedFormat(client, html, "pt-BR");
        format.GetProperty("numberFormat").GetProperty("currencySymbol").GetString().Should().Be("R$");
        format.GetProperty("numberFormat").GetProperty("numberDecimalSeparator").GetString().Should().Be(",");
        format.GetProperty("dateTimeFormat").GetProperty("shortDatePattern").GetString().Should().Be("dd/MM/yyyy");
    }

    /// <summary>The format half is the request's FORMAT culture's, written from .NET's own data for
    /// it, beside the catalog the UI culture picks.</summary>
    [Fact]
    public async Task TheFormatHalf_IsTheFormatCulturesOwnData()
    {
        var (app, client, _) = await StartAppAsync();
        await using var _1 = app;

        var html = await (await GetWithLanguage(client, "fr")).Content.ReadAsStringAsync();
        var data = CultureData(html);
        var format = await LinkedFormat(client, html, "fr");

        var culture = System.Globalization.CultureInfo.GetCultureInfo("fr");
        format.GetRawText().Should().Be(eQuantic.UI.Web.CultureFormatBridge.SerializeJson(culture));
        format.GetProperty("numberFormat").GetProperty("currencySymbol").GetString().Should().Be("¤",
            "a neutral culture has no currency of its own, and .NET writes the generic ¤ for it");
        data.GetProperty("strings").GetProperty("Strings/Hero.Title").GetString().Should().StartWith("Build products");
    }

    /// <summary>
    /// A culture switch fetches the format half of the culture it switches to: what the shell would
    /// write for a request in it, from the server that renders the next one. A name that is no
    /// culture is not found.
    /// </summary>
    [Fact]
    public async Task TheCultureEndpoint_AnswersAFormatCulturesHalf()
    {
        var (app, client, _) = await StartAppAsync(withCatalogs: false);
        await using var _1 = app;

        var response = await client.GetAsync("/_equantic/culture/de-DE.json");
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("formatName").GetString().Should().Be("de-DE");
        document.RootElement.GetProperty("format").GetRawText().Should().Be(
            eQuantic.UI.Web.CultureFormatBridge.SerializeJson(System.Globalization.CultureInfo.GetCultureInfo("de-DE")));
        document.RootElement.GetProperty("format").GetProperty("dateTimeFormat").GetProperty("firstDayOfWeek").GetInt32()
            .Should().Be(1, "a calendar's first day travels in the culture's date data, its names' one source");
        document.RootElement.TryGetProperty("calendar", out _).Should().BeFalse(
            "the calendar's names were a second copy of the format data's, beside it");

        (await client.GetAsync("/_equantic/culture/not-a-culture.json")).StatusCode
            .Should().Be(System.Net.HttpStatusCode.NotFound);
    }

    /// <summary>
    /// The page says which way it reads beside its language, from the request's UI culture as .NET's
    /// TextInfo says it (#1568), and the culture data the browser is handed says the same, so a component
    /// with no Directionality above it reads it there, and a switch writes it on the document.
    /// </summary>
    [Theory]
    [InlineData("ar", "rtl", true)]
    [InlineData("pt-BR", "ltr", false)]
    [InlineData("fr", "ltr", false)]
    public async Task TheShellSaysWhichWayThePageReads(string culture, string dir, bool rightToLeft)
    {
        var (app, client, _) = await StartAppAsync();
        await using var _1 = app;

        var html = await (await GetWithLanguage(client, culture)).Content.ReadAsStringAsync();

        html.Should().Contain($"<html lang=\"{culture}\" dir=\"{dir}\"");
        CultureData(html).GetProperty("rightToLeft").GetBoolean().Should().Be(rightToLeft);
    }

    /// <summary>A switch reads the direction of the culture it switches to from the culture's document.</summary>
    [Fact]
    public async Task TheCultureEndpoint_SaysWhichWayTheCultureReads()
    {
        var (app, client, _) = await StartAppAsync(withCatalogs: false);
        await using var _1 = app;

        async Task<bool> RightToLeft(string name)
        {
            using var document = JsonDocument.Parse(await client.GetStringAsync($"/_equantic/culture/{name}.json"));
            return document.RootElement.GetProperty("rightToLeft").GetBoolean();
        }

        (await RightToLeft("ar-EG")).Should().BeTrue();
        (await RightToLeft("he")).Should().BeTrue();
        (await RightToLeft("en-US")).Should().BeFalse();
    }

    /// <summary>The object the shell assigns to <c>window.__EQ_CULTURE__</c>.</summary>
    /// <summary>
    /// A named format culture's data travels as a file under the shell's folder (#2292): fetched from the page's head and
    /// deferred, so it is asked for beside the modules and has run before the boot module, answered immutable, the same
    /// address on any instance of the app, whether or not that instance rendered the culture. An address of the culture
    /// under a hash this instance does not write, which another instance's ICU data gives, is answered with this
    /// instance's file and never kept. An address that is no culture's file is not found.
    /// </summary>
    [Fact]
    public async Task ANamedCulturesFormat_IsAFileTheShellLinks_AnsweredByAnyInstance()
    {
        var (app, client, _) = await StartAppAsync(withCatalogs: false);
        await using var _1 = app;
        var (other, otherClient, _) = await StartAppAsync(withCatalogs: false);
        await using var _2 = other;

        var html = await (await GetWithLanguage(client, "pt-BR")).Content.ReadAsStringAsync();
        var url = ShellSheet.CultureDataUrl(html);
        url.Should().MatchRegex("^/_equantic/shell/culture\\.pt-BR\\.[0-9a-f]{16}\\.js$");
        html.IndexOf(url!, StringComparison.Ordinal).Should().BeLessThan(html.IndexOf("</head>", StringComparison.Ordinal),
            "asked for from the head, beside the modules, rather than once the last byte of the content has arrived");
        html.Should().Contain($"<script src=\"{url}\" defer",
            "deferred, so it blocks no first paint and runs after the parse, before the boot module that installs it");

        var response = await client.GetAsync(url);
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("text/javascript");
        response.Headers.CacheControl!.ToString().Should().Be("public, max-age=31536000, immutable");
        var text = await response.Content.ReadAsStringAsync();
        (await otherClient.GetStringAsync(url)).Should().Be(text, "an instance that never rendered pt-BR writes the same file");

        using var standIn = await otherClient.GetAsync("/_equantic/shell/culture.pt-BR.0123456789abcdef.js");
        standIn.StatusCode.Should().Be(System.Net.HttpStatusCode.OK,
            "an instance whose ICU data gives another hash still hands the page its culture, rather than leave it to Intl");
        standIn.Headers.CacheControl!.NoCache.Should().BeTrue("the answer is not that address's text, so it is never kept");
        (await standIn.Content.ReadAsStringAsync()).Should().Be(text);

        foreach (var missing in new[]
                 {
                     "/_equantic/shell/culture.xx-XX.0123456789abcdef.js",
                     "/_equantic/shell/culture.pt-BR.0123456789ABCDEF.js",
                     "/_equantic/shell/culture.pt-BR.0123.js",
                     url!.Replace("pt-BR", "pt-br", StringComparison.Ordinal),
                 })
            (await client.GetAsync(missing)).StatusCode.Should().Be(System.Net.HttpStatusCode.NotFound, missing);
    }

    /// <summary>The format the file the page links hands the browser, for the culture it says it is for.</summary>
    private static async Task<JsonElement> LinkedFormat(HttpClient client, string html, string culture)
    {
        var url = ShellSheet.CultureDataUrl(html);
        url.Should().NotBeNull("a page in a named culture links that culture's data");
        const string marker = "window.__EQ_CULTURE_FORMAT__ = ";
        var text = await client.GetStringAsync(url);
        text.Should().StartWith(marker);
        using var document = JsonDocument.Parse(text[marker.Length..].TrimEnd().TrimEnd(';'));
        document.RootElement.GetProperty("name").GetString().Should().Be(culture);
        return document.RootElement.GetProperty("format").Clone();
    }

    private static JsonElement CultureData(string html)
    {
        const string marker = "window.__EQ_CULTURE__ = ";
        var start = html.IndexOf(marker, StringComparison.Ordinal);
        start.Should().BeGreaterThan(0, "every page carries the culture bridge");
        // One JSON value from there, whatever the script writes after it.
        var reader = new Utf8JsonReader(System.Text.Encoding.UTF8.GetBytes(html[(start + marker.Length)..]));
        using var document = JsonDocument.ParseValue(ref reader);
        return document.RootElement.Clone();
    }
}
