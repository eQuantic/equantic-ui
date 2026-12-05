using System.Reflection;
using System.Text.Json;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Xunit;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The server's half of the channel between a page and the page that frames it (#2078): the origins
/// allowed to frame the app's pages and talk to them are the app's, stated in <c>Program.cs</c> or in
/// <c>EQuantic:FrameHost</c>, checked at start, handed to the browser in the page's configuration and
/// added to the policy's <c>frame-ancestors</c>; and on the server <see cref="IFrameHost"/> is inert,
/// so a page that takes one renders there as an unframed page.
/// </summary>
public class FrameHostTests
{
    [Page("/frame-host")]
    public sealed class FramedPage : StatelessComponent
    {
        private readonly IFrameHost _host;

        public FramedPage(IFrameHost host)
        {
            _host = host;
        }

        public override VisualNode Build(ComponentContext context) =>
            new Text(_host.IsFramed ? "Framed" : "Not framed", TypeRole.BodyM);
    }

    private static async Task<WebApplication> StartAsync(
        Action<UIOptions> configure, IDictionary<string, string?>? configuration = null, string? environment = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment ?? Environments.Production });
        builder.WebHost.UseTestServer();
        if (configuration is not null) builder.Configuration.AddInMemoryCollection(configuration);
        builder.Services.AddUI(options =>
        {
            options.ScanAssembly(Assembly.GetExecutingAssembly());
            configure(options);
        });
        var app = builder.Build();
        app.MapUI();
        await app.StartAsync();
        return app;
    }

    private static async Task<JsonElement> ConfigOfAsync(WebApplication app) =>
        ShellConfig.In(await app.GetTestClient().GetStringAsync("/frame-host"));

    [Fact]
    public async Task AnAppThatAllowsNoFrameHost_HandsThePageNone()
    {
        await using var app = await StartAsync(_ => { });

        var config = await ConfigOfAsync(app);

        config.TryGetProperty("frameHosts", out _).Should().BeFalse(
            "a page of an app that allowed no frame host carries no member for it, and talks to nobody");
    }

    [Fact]
    public async Task TheOriginsFromCodeAndConfiguration_ReachThePage_AsTheBrowserWritesAnOrigin()
    {
        await using var app = await StartAsync(
            ui => ui.AllowFrameHostOrigins("https://Editor.Example.com:443/", "http://localhost:5001"),
            new Dictionary<string, string?>
            {
                [$"{FrameHostOptions.SectionName}:AllowedOrigins:0"] = "http://localhost:5001",
                [$"{FrameHostOptions.SectionName}:AllowedOrigins:1"] = "https://staging.example.com",
            });

        var hosts = (await ConfigOfAsync(app)).GetProperty("frameHosts").EnumerateArray()
            .Select(host => host.GetString()).ToList();

        // The browser compares a message's origin with each one exactly, so each is written as the
        // browser writes an origin: the scheme's default port and a URL's closing slash left out, the
        // host in lower case. Once each.
        hosts.Should().BeEquivalentTo("http://localhost:5001", "https://staging.example.com", "https://editor.example.com");
    }

    [Theory]
    [InlineData("https://editor.example.com/edit")]
    [InlineData("https://editor.example.com?ticket=1")]
    [InlineData("editor.example.com")]
    [InlineData("ftp://editor.example.com")]
    // Each of these would widen frame-ancestors past one origin, or write a directive of its own into
    // the header, if it reached it: a wildcard, the opaque origin, a scheme, a second directive.
    [InlineData("*")]
    [InlineData("null")]
    [InlineData("https://*.example.com")]
    [InlineData("file:///x")]
    [InlineData("https://editor.example.com; script-src *")]
    [InlineData("https://editor.example.com https://evil.example.com")]
    public async Task AnAllowedFrameHostThatIsNotAnOrigin_StopsTheApp_NamingIt(string written)
    {
        var start = () => StartAsync(_ => { }, new Dictionary<string, string?>
        {
            [$"{FrameHostOptions.SectionName}:AllowedOrigins:0"] = written,
        });

        var failure = await start.Should().ThrowAsync<OptionsValidationException>(
            "a value the browser's origin can never equal would leave the frame it was written for unheard");
        failure.Which.Message.Should().Contain($"'{written}'").And.Contain("EQuantic:FrameHost:AllowedOrigins");
    }

    [Fact]
    public async Task EachAllowedFrameHost_MayFrameThePages()
    {
        await using var app = await StartAsync(
            ui => ui.UseContentSecurityPolicy(csp => csp.AllowFramingBy("https://partner.example.com"))
                .AllowFrameHostOrigins("https://editor.example.com"),
            new Dictionary<string, string?>
            {
                [$"{FrameHostOptions.SectionName}:AllowedOrigins:0"] = "http://localhost:5001",
            });

        var response = await app.GetTestClient().GetAsync("/frame-host");

        response.Headers.GetValues("Content-Security-Policy").Single().Should().Contain(
            "frame-ancestors 'self' https://partner.example.com",
            "framing alone is the policy's").And.Contain("https://editor.example.com").And.Contain("http://localhost:5001",
            "a page that may talk to the app's pages has to be able to frame them, from code or configuration");
    }

    [Fact]
    public async Task WithThePolicyOff_TheFrameHostsAloneMayFrameThePages()
    {
        await using var app = await StartAsync(
            ui => ui.AllowFrameHostOrigins("https://Editor.Example.com"),
            new Dictionary<string, string?>
            {
                [$"{FrameHostOptions.SectionName}:AllowedOrigins:0"] = "http://localhost:5001",
            });

        var response = await app.GetTestClient().GetAsync("/frame-host");

        // A page that talks to its frame host when framed would otherwise be framed by any site, and
        // its editing controls pressed under a page that hides them (clickjacking).
        response.Headers.GetValues("Content-Security-Policy").Should().Equal(
            "frame-ancestors 'self' http://localhost:5001 https://editor.example.com");
        response.Headers.Contains("Content-Security-Policy-Report-Only").Should().BeFalse();
    }

    [Fact]
    public async Task WithThePolicyOffAndNoFrameHost_NothingIsWritten()
    {
        await using var app = await StartAsync(_ => { });

        var response = await app.GetTestClient().GetAsync("/frame-host");

        response.Headers.Contains("Content-Security-Policy").Should().BeFalse(
            "an app that allowed no frame host and turned no policy on is framed as it always was");
    }

    [Fact]
    public async Task WithThePolicyOn_OnePolicyCarriesTheFrameHosts()
    {
        await using var app = await StartAsync(
            ui => ui.UseContentSecurityPolicy().AllowFrameHostOrigins("https://editor.example.com"));

        var response = await app.GetTestClient().GetAsync("/frame-host");

        var policy = response.Headers.GetValues("Content-Security-Policy").Should().ContainSingle(
            "the policy's own frame-ancestors carries the frame hosts, and a second header would be noise").Subject;
        policy.Should().StartWith("script-src").And.Contain("frame-ancestors 'self' https://editor.example.com;");
    }

    [Fact]
    public async Task WithThePolicyReportingOnly_TheFramingIsStillEnforced()
    {
        await using var app = await StartAsync(
            ui => ui.UseContentSecurityPolicy(csp => csp.ReportOnly().AllowFramingBy("https://partner.example.com"))
                .AllowFrameHostOrigins("https://editor.example.com"));

        var response = await app.GetTestClient().GetAsync("/frame-host");

        // A browser enforces no frame-ancestors from a report-only policy, so the frame hosts' header
        // is written beside it, with every page the policy lets frame them, the partner's included.
        response.Headers.GetValues("Content-Security-Policy").Should().Equal(
            "frame-ancestors 'self' https://partner.example.com https://editor.example.com");
        response.Headers.GetValues("Content-Security-Policy-Report-Only").Single().Should().StartWith("script-src");
    }

    [Theory]
    [InlineData("http://editor.example.com")]
    [InlineData("http://192.168.1.20:5001")]
    public async Task APlainHttpFrameHost_OutsideDevelopment_StopsTheApp_NamingIt(string written)
    {
        var start = () => StartAsync(_ => { }, new Dictionary<string, string?>
        {
            [$"{FrameHostOptions.SectionName}:AllowedOrigins:0"] = written,
        });

        var failure = await start.Should().ThrowAsync<OptionsValidationException>(
            "anyone on the network path between the browser and an http editor can pose as it");
        failure.Which.Message.Should().Contain($"'{written}'").And.Contain("https");
    }

    [Fact]
    public async Task APlainHttpFrameHost_InDevelopment_IsAllowed()
    {
        await using var app = await StartAsync(
            ui => ui.AllowFrameHostOrigins("http://editor.example.com"), environment: Environments.Development);

        (await ConfigOfAsync(app)).GetProperty("frameHosts").EnumerateArray().Select(host => host.GetString())
            .Should().Equal("http://editor.example.com");
    }

    [Theory]
    [InlineData("http://localhost:5001")]
    [InlineData("http://127.0.0.1:5001")]
    [InlineData("http://[::1]:5001")]
    public async Task APlainHttpFrameHost_OnTheLoopback_IsAllowedOutsideDevelopment(string written)
    {
        await using var app = await StartAsync(ui => ui.AllowFrameHostOrigins(written));

        (await ConfigOfAsync(app)).GetProperty("frameHosts").EnumerateArray().Select(host => host.GetString())
            .Should().Equal(written);
    }

    [Fact]
    public async Task OnTheServer_AFrameHostIsInert_AndThePageRendersUnframed()
    {
        await using var app = await StartAsync(ui => ui.AllowFrameHostOrigins("https://editor.example.com"));
        var host = app.Services.GetRequiredService<IFrameHost>();
        var heard = 0;

        host.IsFramed.Should().BeFalse("a page the server renders is drawn before any page frames it");
        host.Post("select", "text:Home_Title");
        using (host.Subscribe(_ => heard++))
        {
        }

        heard.Should().Be(0);
        (await app.GetTestClient().GetStringAsync("/frame-host")).Should().Contain("Not framed",
            "a page that takes the frame host renders on the server, as a page nobody frames");
    }
}
