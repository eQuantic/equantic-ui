using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using eQuantic.UI.Gtm;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// What answers one visitor leaves compressed exactly when nothing in it is that visitor's (#2333). A page's document
/// and an action's JSON went out uncompressed for everyone, because a compressed answer that holds a secret beside text
/// another site chose gives the secret away through its length (BREACH). That needs the request to carry what makes the
/// answer the visitor's, which a browser attaches on its own: a cookie, HTTP authentication, a client certificate. An
/// answer to a request that carries none is what anyone would be sent, so it is compressed, and every other is not.
/// <para>
/// The page and the action here put the visitor's <c>account</c> cookie, the secret, beside text everyone reads and text
/// the request chose: the shape BREACH reads. This runs on Kestrel, the server an app ships on.
/// </para>
/// </summary>
public class AnonymousCompressionTests
{
    private const string Route = "/anonymous-compression";
    private const string Everyone = "what-every-visitor-reads";
    private const string ActionId = "eQuantic.UI.Server.Tests.AnonymousCompressionTests+AccountPage/Echo";
    private const string Secret = "account=4111-1111-1111-1111";

    /// <summary>A page that writes the visitor's account, when the request carries one, beside what everyone reads.</summary>
    [Page(Route)]
    public sealed class AccountPage(IHttpContextAccessor accessor) : StatelessComponent
    {
        private string Account => accessor.HttpContext?.Request.Cookies["account"] ?? "";

        public override VisualNode Build(ComponentContext context) =>
            new Text($"{string.Concat(Enumerable.Repeat(Everyone + " ", 40))}{Account}", TypeRole.BodyM);

        /// <summary>The visitor's account beside the text the request sent.</summary>
        [ServerAction]
        public Task<string> Echo(string text) =>
            Task.FromResult(string.Concat(Enumerable.Repeat(text + " ", 40)) + Account);
    }

    /// <summary>A sign-in read from a header no browser sends on its own: the identity the app's authentication found.</summary>
    private sealed class HeaderSignIn(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        public const string Name = "header";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
            Task.FromResult(Request.Headers.ContainsKey("X-Signed-In")
                ? AuthenticateResult.Success(new AuthenticationTicket(
                    new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "ada")], Name)), Name))
                : AuthenticateResult.NoResult());
    }

    private static async Task<WebApplication> StartAsync(
        Action<UIOptions>? configure = null,
        Action<IServiceCollection>? beforeAddUI = null,
        Action<IServiceCollection>? afterAddUI = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddAuthentication(HeaderSignIn.Name)
            .AddScheme<AuthenticationSchemeOptions, HeaderSignIn>(HeaderSignIn.Name, null);
        beforeAddUI?.Invoke(builder.Services);
        builder.Services.AddUI(options =>
        {
            options.ScanAssembly(typeof(AnonymousCompressionTests).Assembly);
            configure?.Invoke(options);
        });
        afterAddUI?.Invoke(builder.Services);
        var app = builder.Build();
        app.UseServerActions();
        app.MapUI();
        await app.StartAsync();
        return app;
    }

    private static async Task<HttpResponseMessage> Send(
        WebApplication app, HttpMethod method, string path, string? cookies = null,
        (string Name, string Value)? header = null, string encoding = "br", string? actionArgument = null)
    {
        // No cookie jar, so the request carries exactly the Cookie header written here; no decompression, so the
        // answer's encoding is read as it crossed.
        using var client = new HttpClient(new SocketsHttpHandler { UseCookies = false })
        {
            BaseAddress = new Uri(app.Urls.First()),
        };
        var request = new HttpRequestMessage(method, path);
        request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue(encoding));
        if (cookies is not null) request.Headers.TryAddWithoutValidation("Cookie", cookies);
        if (header is { } extra) request.Headers.TryAddWithoutValidation(extra.Name, extra.Value);
        if (actionArgument is not null)
        {
            request.Headers.Add("Origin", app.Urls.First());
            request.Content = new StringContent(
                $$"""{"actionId":"{{ActionId}}","arguments":["{{actionArgument}}"]}""", Encoding.UTF8, "application/json");
        }
        var response = await client.SendAsync(request);
        await response.Content.LoadIntoBufferAsync();
        return response;
    }

    private static Task<HttpResponseMessage> Page(WebApplication app, string? cookies = null,
        (string Name, string Value)? header = null, string encoding = "br") =>
        Send(app, HttpMethod.Get, Route, cookies, header, encoding);

    private static Task<HttpResponseMessage> Action(WebApplication app, string? cookies = null) =>
        Send(app, HttpMethod.Post, "/api/_equantic/actions", cookies, actionArgument: "guess");

    private static async Task<string> Text(HttpResponseMessage response)
    {
        var bytes = await response.Content.ReadAsByteArrayAsync();
        var encoding = response.Content.Headers.ContentEncoding.SingleOrDefault();
        if (encoding is null) return Encoding.UTF8.GetString(bytes);
        using Stream reader = encoding == "br"
            ? new BrotliStream(new MemoryStream(bytes), CompressionMode.Decompress)
            : new GZipStream(new MemoryStream(bytes), CompressionMode.Decompress);
        using var decoded = new MemoryStream();
        await reader.CopyToAsync(decoded);
        return Encoding.UTF8.GetString(decoded.ToArray());
    }

    [Theory]
    [InlineData("br")]
    [InlineData("gzip")]
    public async Task AnAnonymousRequest_GetsThePageCompressed(string encoding)
    {
        await using var app = await StartAsync();

        var response = await Page(app, encoding: encoding);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("text/html");
        response.Content.Headers.ContentEncoding.Should().Equal(encoding);
        (await Text(response)).Should().Contain(Everyone);
    }

    /// <summary>
    /// The guard #2333 asked for: a document that holds the visitor's secret never leaves compressed. Each of these is
    /// what a browser attaches on its own: a cookie, HTTP authentication, and an identity the app's authentication read.
    /// </summary>
    [Theory]
    [InlineData(Secret, null, null)]
    [InlineData(".AspNetCore.Cookies=CfDJ8signedin", null, null)]
    [InlineData("eq-theme=dark; " + Secret, null, null)]
    [InlineData(null, "Authorization", "Basic YWRhOmxvdmVsYWNl")]
    [InlineData(null, "Authorization", "Bearer eyJhbGciOi")]
    [InlineData(null, "X-Signed-In", "1")]
    public async Task ARequestThatCarriesACredential_GetsThePageAsItIs(string? cookies, string? header, string? value)
    {
        await using var app = await StartAsync();

        var response = await Page(app, cookies, header is null ? null : (header, value!));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentEncoding.Should().BeEmpty();
        var page = await Text(response);
        page.Should().Contain(Everyone);
        if (cookies?.Contains(Secret) == true) page.Should().Contain("4111-1111-1111-1111", "the page holds the secret");
    }

    [Fact]
    public async Task TheSdksOwnCookies_HoldNoSecret_AndKeepTheRequestAnonymous()
    {
        await using var app = await StartAsync();

        var response = await Page(app,
            "eq-theme=dark; eq-density=compact; eq-consent=granted; __Host-eq-consent=granted; eq-shell=0123abcd; "
            + ".AspNetCore.Culture=c%3Dpt-BR%7Cuic%3Dpt-BR; .AspNet.Consent=yes");

        response.Content.Headers.ContentEncoding.Should().Equal("br");
    }

    [Fact]
    public async Task ACookieTheAppDeclares_KeepsTheRequestAnonymous_AndNoOtherDoes()
    {
        await using var app = await StartAsync(options => options
            .ConfigureCompression(compression => compression.AllowCookies("ab-variant", "_hj*")));

        (await Page(app, "ab-variant=b; _hjSession_123=e30; _hjid=42")).Content.Headers.ContentEncoding
            .Should().Equal("br");
        (await Page(app, "ab-variant=b; " + Secret)).Content.Headers.ContentEncoding.Should().BeEmpty();
    }

    [Fact]
    public async Task GoogleAnalyticsCookies_KeepTheRequestAnonymous_WhenTheAppUsesGtm()
    {
        const string analytics = "_ga=GA1.1.123.456; _ga_ABC123XYZ=GS1.1.789; _gid=GA1.1.1; _gcl_au=1.1.2";
        await using var withGtm = await StartAsync(options => options.UseGtm("GTM-ABC1234"));
        await using var without = await StartAsync();

        (await Page(withGtm, analytics)).Content.Headers.ContentEncoding.Should().Equal("br");
        (await Page(without, analytics)).Content.Headers.ContentEncoding.Should()
            .BeEmpty("an app with no Google tag writes none of these, so nothing says what they hold");
    }

    [Fact]
    public async Task AnActionsJson_IsCompressedForAnAnonymousRequest_AndNeverForAVisitors()
    {
        await using var app = await StartAsync();

        var anonymous = await Action(app);
        var visitors = await Action(app, Secret);

        anonymous.StatusCode.Should().Be(HttpStatusCode.OK);
        anonymous.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        anonymous.Content.Headers.ContentEncoding.Should().Equal("br");
        (await Text(anonymous)).Should().Contain("guess");
        visitors.StatusCode.Should().Be(HttpStatusCode.OK);
        visitors.Content.Headers.ContentEncoding.Should().BeEmpty();
        (await Text(visitors)).Should().Contain("guess").And.Contain("4111-1111-1111-1111");
    }

    [Fact]
    public async Task TheRuntime_IsCompressedWhateverTheRequestCarries()
    {
        await using var app = await StartAsync();

        var response = await Send(app, HttpMethod.Get, new ServedRuntime().Url(), Secret, ("Authorization", "Bearer x"));

        response.Content.Headers.ContentEncoding.Should().ContainSingle().Which.Should().Be("br", "every visitor receives the runtime alike");
    }

    [Fact]
    public async Task AssetsOnly_LeavesEveryAnswerAsItIs_AndStillCompressesTheRuntime()
    {
        await using var app = await StartAsync(options => options.ConfigureCompression(c => c.AssetsOnly()));

        (await Page(app)).Content.Headers.ContentEncoding.Should().BeEmpty();
        (await Action(app)).Content.Headers.ContentEncoding.Should().BeEmpty();
        (await Send(app, HttpMethod.Get, new ServedRuntime().Url())).Content.Headers.ContentEncoding.Should().Equal("br");
    }

    /// <summary>
    /// The decision holds however the app touched ASP.NET's compression itself: registered before <c>AddUI</c>, or its
    /// media types widened after it, as a site did to have its pages compressed before this existed. ASP.NET's own
    /// provider, deciding by type alone, would compress the visitor's page in both.
    /// </summary>
    [Fact]
    public async Task AnAppThatConfiguresCompressionItself_StillLeavesAVisitorsAnswerAsItIs()
    {
        await using var registeredFirst = await StartAsync(beforeAddUI: services => services.AddResponseCompression());
        await using var widened = await StartAsync(afterAddUI: services => services.Configure<ResponseCompressionOptions>(
            o => o.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(["image/svg+xml"])));

        foreach (var app in new[] { registeredFirst, widened })
        {
            (await Page(app, Secret)).Content.Headers.ContentEncoding.Should().BeEmpty();
            (await Action(app, Secret)).Content.Headers.ContentEncoding.Should().BeEmpty();
            (await Page(app)).Content.Headers.ContentEncoding.Should().Equal("br");
        }
    }

    /// <summary>
    /// A provider <c>AddUI</c> cannot put its decision in place of, here ASP.NET's own made by a factory, decides by the
    /// media types the options list, and they list the assets alone: it compresses no answer, a visitor's least of all.
    /// </summary>
    [Fact]
    public async Task AProviderOfTheAppsOwn_NeverCompressesAVisitorsAnswer()
    {
        await using var app = await StartAsync(afterAddUI: services => services.AddSingleton<IResponseCompressionProvider>(
            provider => new ResponseCompressionProvider(
                provider, provider.GetRequiredService<IOptions<ResponseCompressionOptions>>())));

        (await Page(app, Secret)).Content.Headers.ContentEncoding.Should().BeEmpty();
        (await Action(app, Secret)).Content.Headers.ContentEncoding.Should().BeEmpty();
        (await Send(app, HttpMethod.Get, new ServedRuntime().Url())).Content.Headers.ContentEncoding.Should().Equal("br");
    }

    [Theory]
    [InlineData("*")]
    [InlineData("")]
    [InlineData("ab variant")]
    [InlineData("a*b")]
    [InlineData(".AspNetCore.Cookies")]
    [InlineData(".AspNetCore.CookiesC1")]
    [InlineData(".AspNetCore.Antiforgery.Ab12")]
    [InlineData(".AspNetCore.*")]
    [InlineData(".Asp*")]
    [InlineData("eq-uploads")]
    [InlineData("eq-*")]
    [InlineData("_*")]
    [InlineData("__*")]
    [InlineData("s*")]
    [InlineData("__Host-*")]
    [InlineData("__Secure-*")]
    [InlineData("__Sec*")]
    [InlineData("__Host-a*")]
    [InlineData("__Secure-n*")]
    [InlineData("__Secure-ne*")]
    public void ACookieThatMayHoldACredential_CannotBeDeclared(string name)
    {
        var declare = () => new CompressionBuilder().AllowCookies(name);

        declare.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("ab-variant")]
    [InlineData("_hj*")]
    [InlineData(".AspNetCore.Culture")]
    [InlineData(".AspNet.Consent")]
    [InlineData("_ga_*")]
    [InlineData("__Host-ab-*")]
    public void ACookieThatHoldsNoSecret_CanBeDeclared(string name)
    {
        new CompressionBuilder().AllowCookies(name).AllowedCookies.Should().Equal(new CookiePattern(name));
    }

    [Theory]
    [InlineData("_ga", "_ga", true)]
    [InlineData("_ga", "_ga_ABC", false)]
    [InlineData("_ga_*", "_ga_ABC", true)]
    [InlineData("_ga_*", "_ga", false)]
    [InlineData("_GA", "_ga", false)]
    public void APattern_CoversItsNameOrItsFamily(string pattern, string name, bool covered) =>
        new CookiePattern(pattern).Covers(name).Should().Be(covered);
}
