using System.Collections.Concurrent;
using System.Reflection;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Logging;
using Xunit;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The mode a request's page is served in has one answer (#2613): the stylesheet's <c>color-scheme</c>, which every
/// color resolves from, and what a component reads as <see cref="ComponentContext.AppMode"/>. They came from two, so an
/// app that renamed its theme cookie served a dark page whose switch said light. Each case asks a running app for the
/// page, over HTTP, and reads both.
/// </summary>
public class TheModeAPageIsServedInTests
{
    /// <summary>Shows the mode in its own build and in a component's below it.</summary>
    [Page("/the-mode", Title = "The mode")]
    public sealed class ModePage : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => new Column
        {
            new Text($"page {context.AppMode}", TypeRole.BodyM),
            new ModeReader(),
        };
    }

    public sealed class ModeReader : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => new Text($"reader {context.AppMode}", TypeRole.BodyM);
    }

    /// <summary>Applies a mode while it is drawn, which a server must not remember.</summary>
    [Page("/applies-dark", Title = "Applies dark")]
    public sealed class AppliesDarkPage(IThemeController theme) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            theme.Apply(ThemeMode.Dark);
            return new Text($"applied {context.AppMode}", TypeRole.BodyM);
        }
    }

    /// <summary>What an app's log was told as an error.</summary>
    private sealed class Errors : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<(string Message, Exception? Error)> Told { get; } = new();

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Error;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel)) Told.Enqueue((formatter(state, exception), exception));
        }

        public void Dispose()
        {
        }
    }

    private static async Task<WebApplication> StartAsync(Action<UIOptions>? configure = null, ILoggerProvider? log = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        if (log is not null) builder.Logging.AddProvider(log);
        builder.Services.AddUI(options =>
        {
            options.ScanAssembly(Assembly.GetExecutingAssembly());
            configure?.Invoke(options);
        });
        var app = builder.Build();
        app.MapUI();
        await app.StartAsync();
        return app;
    }

    private static async Task<string> GetAsync(WebApplication app, string path, string? cookie = null, string? header = null)
    {
        using var client = app.GetTestClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (cookie is not null) request.Headers.Add("Cookie", cookie);
        if (header is not null) request.Headers.Add("X-Mode", header);
        using var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }

    /// <summary>The page says one mode everywhere: its colors, its own build and a component's.</summary>
    private static void SaysEverywhere(string html, ThemeMode mode, string colorScheme)
    {
        html.Should().Contain($"color-scheme: {colorScheme};").And.Contain($"page {mode}").And.Contain($"reader {mode}");
    }

    [Fact]
    public async Task APageNobodyChoseAModeFor_FollowsTheSystem_AndIsBuiltLight()
    {
        await using var app = await StartAsync();

        SaysEverywhere(await GetAsync(app, "/the-mode"), ThemeMode.Light, "light dark");
    }

    [Fact]
    public async Task ADeclaredMode_IsWhatThePageSays()
    {
        await using var app = await StartAsync(options => options.UseInitialThemeMode(ThemeMode.Dark));

        SaysEverywhere(await GetAsync(app, "/the-mode"), ThemeMode.Dark, "dark");
    }

    /// <summary>The visitor's remembered choice beats the app's default, on the first byte: no flash.</summary>
    [Theory]
    [InlineData("dark", ThemeMode.Light, ThemeMode.Dark, "dark")]
    [InlineData("light", ThemeMode.Dark, ThemeMode.Light, "light")]
    [InlineData("system", ThemeMode.Dark, ThemeMode.Light, "light dark")]
    [InlineData("chartreuse", ThemeMode.Dark, ThemeMode.Dark, "dark")]
    [InlineData("", ThemeMode.Dark, ThemeMode.Dark, "dark")]
    public async Task ARememberedChoice_BeatsTheDeclaredMode_AndTextThatIsNoChoiceIsIgnored(
        string remembered, ThemeMode declared, ThemeMode built, string colorScheme)
    {
        await using var app = await StartAsync(options => options.UseInitialThemeMode(declared));

        SaysEverywhere(await GetAsync(app, "/the-mode", $"eq-theme={remembered}"), built, colorScheme);
    }

    [Fact]
    public async Task ARenamedCookie_IsReadByWhatShowsTheMode_AndTheDefaultNameIsNot()
    {
        await using var app = await StartAsync(options => options.ConfigureThemeCookie(cookie => cookie.Name = "acme-theme"));

        SaysEverywhere(await GetAsync(app, "/the-mode", "acme-theme=dark"), ThemeMode.Dark, "dark");
        SaysEverywhere(await GetAsync(app, "/the-mode", "eq-theme=dark"), ThemeMode.Light, "light dark");
    }

    [Fact]
    public async Task ACookieTheAppTurnedOff_IsReadByNothing()
    {
        await using var app = await StartAsync(options => options.ConfigureThemeCookie(cookie => cookie.Enabled = false));

        SaysEverywhere(await GetAsync(app, "/the-mode", "eq-theme=dark"), ThemeMode.Light, "light dark");
    }

    /// <summary>An app that keeps the mode itself, a person's profile say, states it for each request.</summary>
    [Fact]
    public async Task AModeTheAppAnswersPerRequest_IsEachRequestsOwn()
    {
        await using var app = await StartAsync(options => options.UseInitialThemeMode(context =>
            context.Request.Headers["X-Mode"].ToString() switch
            {
                "dark" => ThemeMode.Dark,
                "light" => ThemeMode.Light,
                _ => null,
            }));

        SaysEverywhere(await GetAsync(app, "/the-mode", header: "dark"), ThemeMode.Dark, "dark");
        SaysEverywhere(await GetAsync(app, "/the-mode", header: "light"), ThemeMode.Light, "light");
        SaysEverywhere(await GetAsync(app, "/the-mode"), ThemeMode.Light, "light dark");
    }

    /// <summary>
    /// An app's function that throws, a store that is down say, costs the page the mode it would have declared and
    /// nothing else: the page is served, following the system or the visitor's own choice, and the app's log is told once.
    /// The shell asks for the mode before anything that contains a failed page, so the throw was a bare 500 on every
    /// route, the app's own error page included.
    /// </summary>
    [Fact]
    public async Task AFunctionThatThrows_IsReported_AndThePageIsServedAsIfItDeclaredNone()
    {
        var log = new Errors();
        var down = new InvalidOperationException("the profile store is down");
        await using var app = await StartAsync(options => options.UseInitialThemeMode(_ => throw down), log);

        SaysEverywhere(await GetAsync(app, "/the-mode"), ThemeMode.Light, "light dark");
        log.Told.Should().ContainSingle("a page asks more than once, and the answer is kept with its request")
            .Which.Should().Match<(string Message, Exception? Error)>(told =>
                told.Message.Contains("UseInitialThemeMode") && ReferenceEquals(told.Error, down));

        SaysEverywhere(await GetAsync(app, "/the-mode", "eq-theme=dark"), ThemeMode.Dark, "dark");
        (await GetAsync(app, "/500")).Should().Contain("something broke", "the app's error page is a page like another");
    }

    /// <summary>The controller is a singleton: a mode applied while one page is drawn would be the next visitor's.</summary>
    [Fact]
    public async Task AModeAppliedWhileAPageIsDrawn_ReachesNobody()
    {
        await using var app = await StartAsync();

        (await GetAsync(app, "/applies-dark")).Should().Contain("applied Light").And.Contain("color-scheme: light dark;");
        SaysEverywhere(await GetAsync(app, "/the-mode"), ThemeMode.Light, "light dark");
    }
}
