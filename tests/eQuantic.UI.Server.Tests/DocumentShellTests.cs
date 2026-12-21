using System.Reflection;
using System.Text.RegularExpressions;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The document a served page draws, read from the page itself (#1038): the theme's stylesheet on
/// every page, before the app's own CSS, and the app's own CSS before its head tags. The theme's
/// stylesheet is the same text for every page (#2283): every page carries it in its head by default, and an app that
/// links it is sent the file's link on a later page (#2298), so it is read where the page has it.
/// <para>
/// Before, the theme's stylesheet was appended after the app's head tags, so the SDK's rule won a
/// tie with the app's, and a page whose app chose no theme carried none at all, so the variables its
/// markup names were defined by nothing.
/// </para>
/// </summary>
public class DocumentShellTests
{
    [Page("/document")]
    public sealed class DocumentPage : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => new Text("document", TypeRole.BodyM);
    }

    [Page("/document-client-only", DisableSsr = true)]
    public sealed class ClientOnlyDocumentPage : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => new Text("client", TypeRole.BodyM);
    }

    private const string ThemeSheet = "/* GENERATED from eQuantic.UI.Primitives design tokens";

    /// <summary>A page of an app configured by <paramref name="configure"/>, and the stylesheet it links.</summary>
    private static async Task<(string Page, string Sheet)> ServedOf(Action<UIOptions> configure)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddUI(options =>
        {
            options.ScanAssembly(Assembly.GetExecutingAssembly());
            configure(options);
        });
        await using var app = builder.Build();
        app.MapUI();
        await app.StartAsync();
        var client = app.GetTestClient();
        var page = await client.GetStringAsync("/document");
        return (page, await ShellSheet.Of(client, page));
    }

    private static async Task<string> PageOf(Action<UIOptions> configure)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddUI(options =>
        {
            options.ScanAssembly(Assembly.GetExecutingAssembly());
            configure(options);
        });
        await using var app = builder.Build();
        app.MapUI();
        await app.StartAsync();
        return await app.GetTestClient().GetStringAsync("/document");
    }

    /// <summary>The head, without the request's nonce: it changes with every request and is held by
    /// <c>ShellNonceTests</c>, and these read the order and the content of what it is stamped on.</summary>
    private static string HeadOf(string page) =>
        Regex.Replace(page[..page.IndexOf("</head>", StringComparison.Ordinal)], " nonce=\"[^\"]+\"", "");

    [Fact]
    public async Task APageWhoseAppChoseNoTheme_LinksPhotonsStylesheet()
    {
        var (page, sheet) = await ServedOf(_ => { });

        sheet.Should().Contain(ThemeSheet, "every page is drawn from a theme");
        sheet.Should().Contain($"--eq-color-background: {TokenCss.Value(PhotonTheme.Instance.Background)};",
            "the variables the lowered markup names are defined on every page");
        sheet.Should().Contain("body { margin: 0; background: var(--eq-color-background);",
            "the document is the theme's, not the browser's");
        HeadOf(page).Should().Contain(sheet, "every page carries it by default, so its first paint waits for nothing (#2298, FirstPaintTests)");
        page.Should().NotContain("window.__EQ_THEME__",
            "the runtime already carries Photon's theme, so no data crosses for it");
        ShellSheet.ThemeDataUrl(page).Should().BeNull("nor is any linked for it");
    }

    /// <summary>
    /// Photon's theme is the runtime's own, generated from the same tokens, so an app that CHOSE it sends no data for
    /// it either (#2283): the benchmark's app and the dashboard both choose it, and every page of theirs carried
    /// 11,764 bytes the browser already held.
    /// </summary>
    [Fact]
    public async Task AnAppThatChosePhoton_SendsNoThemeData()
    {
        var (page, _) = await ServedOf(options => options.UseTheme(PhotonTheme.Instance));

        page.Should().NotContain("__EQ_THEME__");
        ShellSheet.ThemeDataUrl(page).Should().BeNull();
    }

    /// <summary>
    /// A theme the runtime does not carry crosses as data, linked like the stylesheet: the same for every page, so a
    /// browser reads it once (#2283). A deferred script in the head, so it is fetched beside the modules and has run
    /// before the boot module reads it (#2292).
    /// </summary>
    [Fact]
    public async Task AnotherTheme_CrossesAsLinkedData_BeforeTheBoot()
    {
        var theme = Material.MaterialTheme.Instance;
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddUI(options => options.ScanAssembly(Assembly.GetExecutingAssembly()).UseTheme(theme));
        await using var app = builder.Build();
        app.MapUI();
        await app.StartAsync();
        var client = app.GetTestClient();
        var page = await client.GetStringAsync("/document");

        var url = ShellSheet.ThemeDataUrl(page);
        url.Should().NotBeNull("a theme the runtime does not carry has to cross");
        page.Should().NotContain("window.__EQ_THEME__ =", "it is linked, not written into every document");
        page.IndexOf(url!, StringComparison.Ordinal).Should().BeLessThan(page.IndexOf("</head>", StringComparison.Ordinal),
            "asked for from the head, beside the modules, rather than once the last byte of the content has arrived (#2292)");
        page.Should().Contain($"<script src=\"{url}\" defer",
            "deferred, so it blocks no first paint and has run before the boot module that reads it");
        using var response = await client.GetAsync(url);
        response.Content.Headers.ContentType!.MediaType.Should().Be("text/javascript");
        response.Headers.CacheControl!.ToString().Should().Be("public, max-age=31536000, immutable",
            "its address is the hash of its text");
        (await response.Content.ReadAsStringAsync()).Should().Be(
            $"window.__EQ_THEME__ = {ThemeBridge.SerializeJson(theme, record => System.Text.Json.JsonSerializer.Serialize(record, record.GetType(), Json.EqJson.Options))};\n");
    }

    [Fact]
    public async Task TheThemesStylesheet_ComesBeforeTheAppsOwnCss_AndTheHeadTagsComeLast()
    {
        var (page, sheet) = await ServedOf(options => options
            .UseTheme(PhotonTheme.Instance)
            .ConfigureHtmlShell(shell => shell
                .AddStyles("body { background: white; }")
                .AddStylesheet(new Uri("https://example.com/app.css"))));
        var head = HeadOf(page);

        sheet.IndexOf("#app { height", StringComparison.Ordinal).Should().BeGreaterThanOrEqualTo(0)
            .And.BeLessThan(sheet.IndexOf(ThemeSheet, StringComparison.Ordinal), "the frame's rules come before the theme's");
        var theme = head.IndexOf(ThemeSheet, StringComparison.Ordinal);
        var own = head.IndexOf("body { background: white; }", StringComparison.Ordinal);
        var tags = head.IndexOf("https://example.com/app.css", StringComparison.Ordinal);

        new[] { theme, own, tags }.Should().OnlyContain(at => at >= 0);
        theme.Should().BeLessThan(own, "the app's rule wins a tie with the SDK's by coming later");
        own.Should().BeLessThan(tags);
    }

    /// <summary>
    /// The template explains itself in comments that stay in it (#2283): a comment of the template's, written as HTML,
    /// reached every visitor on every page, and so did a development flag that is false.
    /// </summary>
    [Fact]
    public async Task AServedPage_CarriesNoCommentOfTheTemplates_NorAFlagThatIsFalse()
    {
        // The shell's stylesheet, which every page carries by default (#2298), opens with the generator's banner: what is
        // read here is everything else.
        var (served, sheet) = await ServedOf(_ => { });
        var page = served.Replace(sheet, "", StringComparison.Ordinal);

        page.Should().NotContain("<!--", "the template's comments are the template's");
        page.Should().NotContain("/*", "and so are the ones its styles carried");
        page.Should().NotContain("__EQ_DEV__", "a page outside Development is not told it is not in it");
        page.Should().NotContain("class=\"\"", "an empty attribute says nothing");
    }

    [Fact]
    public void ATemplatesComment_NeverReachesWhatItRenders() =>
        new HtmlTemplateEngine("<p>\n  {{!-- why the paragraph, {{A}} --}}\n  {{A}}{{!-- inline --}}</p>")
            .Render((TemplateContext ctx) => ctx.Set("A", "a"))
            .Should().Be("<p>\n  a</p>", "a comment, and the line it stands on alone, are the template's");

    /// <summary>An address under the shell's folder that no instance of the app writes is not found.</summary>
    [Fact]
    public async Task AShellAddressNothingWrote_IsNotFound()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddUI(options => options.ScanAssembly(Assembly.GetExecutingAssembly()));
        await using var app = builder.Build();
        app.MapUI();
        await app.StartAsync();

        using var response = await app.GetTestClient().GetAsync("/_equantic/shell/0123456789abcdef.css");

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AddStyles_Appends_InTheOrderItWasCalled()
    {
        var head = HeadOf(await PageOf(options => options.ConfigureHtmlShell(shell => shell
            .AddStyles(".first { color: red; }")
            .AddStyles(".second { color: blue; }"))));

        head.IndexOf(".first", StringComparison.Ordinal).Should().BeGreaterThan(head.IndexOf(ShellResources.FrameRules, StringComparison.Ordinal))
            .And.BeLessThan(head.IndexOf(".second", StringComparison.Ordinal));
        head.Should().Contain("<style>.first { color: red; }</style>").And.Contain("<style>.second { color: blue; }</style>",
            "each call is an element of its own, so a malformed chunk cannot swallow the next one");
    }

    [Fact]
    public async Task AnAppThatAddsNoCss_WritesNoBlockForIt()
    {
        var head = HeadOf(await PageOf(_ => { }));

        Regex.IsMatch(head, @"<style>\s*</style>").Should().BeFalse("an empty style element is a block for nothing");
    }

    /// <summary>A page the server does not render shows a placeholder until its module mounts, and the
    /// theme's stylesheet centres it: the rule lived in the base block AddStyles replaced. And it
    /// answers 200: the error page used to answer for it in production whenever the app declared one,
    /// because the server told a page that opted out from one that broke by the placeholder's text.</summary>
    [Fact]
    public async Task APageTheServerDoesNotRender_ShowsAStyledPlaceholder()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddUI(options => options.ScanAssembly(Assembly.GetExecutingAssembly()));
        await using var app = builder.Build();
        app.MapUI();
        await app.StartAsync();
        var response = await app.GetTestClient().GetAsync("/document-client-only");
        var page = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK,
            "a page that opted out of server rendering did not fail, though this assembly declares a /500 page");
        page.Should().Contain("<div class=\"eq-loading\">", "the class boot.ts writes too");
        (await ShellSheet.Of(app.GetTestClient(), page))
            .Should().Contain(".eq-loading { display: flex; justify-content: center; align-items: center;");
    }

    [Fact]
    public void AddStyles_RefusesNull() =>
        new Action(() => new HtmlShellOptions().AddStyles(null!)).Should().Throw<ArgumentNullException>();
}
