using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server.Authorization;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// An action that takes a <see cref="CancellationToken"/> is handed the request's, as ASP.NET Core hands one to a
/// controller or a minimal API, and never one the request describes (#3013). An action that stops because its caller
/// left is no failure: nothing is logged as one, and nobody is answered.
/// </summary>
public class ServerActionCancellationTests
{
    /// <summary>The actions, and what they met: a test names its call, so two that run at once never read each other's.</summary>
    public sealed class SearchActions : StatelessComponent
    {
        internal static readonly ConcurrentDictionary<string, TaskCompletionSource> Started = new();
        internal static readonly ConcurrentDictionary<string, TaskCompletionSource> Stopped = new();

        internal static Task Signal(ConcurrentDictionary<string, TaskCompletionSource> signals, string call) =>
            signals.GetOrAdd(call, _ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously)).Task;

        internal static void Raise(ConcurrentDictionary<string, TaskCompletionSource> signals, string call) =>
            signals.GetOrAdd(call, _ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously)).TrySetResult();

        [ServerAction]
        public Task<string> Last(string word, CancellationToken cancellationToken) => Said(word, cancellationToken);

        [ServerAction]
        public Task<string> First(CancellationToken cancellationToken, string word) => Said(word, cancellationToken);

        [ServerAction]
        public Task<string> Between(string word, CancellationToken cancellationToken, int page) => Said($"{word}{page}", cancellationToken);

        [ServerAction]
        public Task<string> Alone(CancellationToken cancellationToken) => Said("alone", cancellationToken);

        [ServerAction]
        public Task<string> Optional(string word, CancellationToken? cancellationToken = null) => Said(word, cancellationToken ?? default);

        [ServerAction]
        public Task<string> In(string word, in CancellationToken cancellationToken) => Said(word, cancellationToken);

        [ServerAction]
        public Task<string> Read(ref readonly string word, ref readonly CancellationToken cancellationToken) => Said(word, cancellationToken);

        /// <summary>Works until its caller leaves.</summary>
        [ServerAction]
        public async Task<string> Wait(string call, CancellationToken cancellationToken)
        {
            Raise(Started, call);
            try
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
                return "never";
            }
            finally
            {
                Raise(Stopped, call);
            }
        }

        /// <summary>The same, in a method that holds its thread and throws through the call itself.</summary>
        [ServerAction]
        public string Hold(string call, CancellationToken cancellationToken)
        {
            Raise(Started, call);
            try
            {
                cancellationToken.WaitHandle.WaitOne(TimeSpan.FromSeconds(30));
                cancellationToken.ThrowIfCancellationRequested();
                return "never";
            }
            finally
            {
                Raise(Stopped, call);
            }
        }

        /// <summary>Gives up on its own, with its caller still waiting.</summary>
        [ServerAction]
        public Task<string> GivesUp(CancellationToken cancellationToken) =>
            throw new OperationCanceledException("The other service took too long.");

        /// <summary>Finds its caller gone as it writes to it, with a token of its own never asked.</summary>
        [ServerAction]
        public async Task<string> Reads(string call, CancellationToken cancellationToken)
        {
            Raise(Started, call);
            await Task.Delay(Timeout.Infinite, cancellationToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            Raise(Stopped, call);
            throw new IOException("The client reset the request stream.");
        }

        /// <summary>The request's token as the test's app left it, which reaches an action that asks for none (<see cref="Slow"/>).</summary>
        internal static readonly AsyncLocal<CancellationToken> TimeOfTheRequest = new();

        /// <summary>
        /// Answers late, and never asks how long the app gives a request. The answer comes once that time is up, which the test
        /// tells it: a delay longer than the request's is a second timer, and a machine that stops for both ran this one first (#3164).
        /// </summary>
        [ServerAction]
        public async Task<string> Slow()
        {
            await Task.Delay(Timeout.Infinite, TimeOfTheRequest.Value).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            return "late";
        }

        internal static readonly ConcurrentQueue<string> Ran = new();

        /// <summary>What a call without its arguments must never reach.</summary>
        [ServerAction]
        public string Delete(int id)
        {
            Ran.Enqueue($"delete {id}");
            return "deleted";
        }

        public enum Sort { Name, Price }

        [ServerAction]
        public string Page(string word, int page = 2, Sort? sort = Sort.Price, decimal least = 1.5m, DateTime since = default, CancellationToken cancellationToken = default) =>
            string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{word} {page} {sort} {least} {since.Year} {cancellationToken.CanBeCanceled}");

        [ServerAction]
        public string Tagged(string word, params string[] tags) => $"{word} {tags.Length}";

        [ServerAction]
        public string Found(string word, out string label) => label = Seen(word);

        [ServerAction]
        public string Counted(string word, ref int count) => Seen($"{word}{count++}");

        private static string Seen(string word)
        {
            Ran.Enqueue(word);
            return word;
        }

        private static Task<string> Said(string word, CancellationToken cancellationToken) =>
            Task.FromResult($"{word} {cancellationToken.CanBeCanceled} {cancellationToken.IsCancellationRequested}");

        public override VisualNode Build(ComponentContext context) => new Text("search", TypeRole.BodyM);
    }

    /// <summary>What the SDK logs, and what ASP.NET Core logs as a failure.</summary>
    private sealed class Entries : ILoggerProvider
    {
        public ConcurrentQueue<(LogLevel Level, string Text)> Written { get; } = new();

        /// <summary>What left each request once it ended, or null for one that was answered.</summary>
        public ConcurrentQueue<Exception?> Ended { get; } = new();

        public ILogger CreateLogger(string categoryName) =>
            new Entry(Written, categoryName.StartsWith("eQuantic") ? LogLevel.Trace : LogLevel.Error);

        public void Dispose() { }

        private sealed class Entry(ConcurrentQueue<(LogLevel Level, string Text)> written, LogLevel least) : ILogger
        {
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                if (IsEnabled(logLevel)) written.Enqueue((logLevel, formatter(state, exception)));
            }

            public bool IsEnabled(LogLevel logLevel) => logLevel >= least;

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        }
    }

    /// <summary>An app's own authorization, which asks another service for as long as the request lives.</summary>
    private sealed class AsksElsewhere : IServerActionAuthorizationService
    {
        internal const string Call = "authorizes";

        public async Task<ServerActionAuthorizationResult> AuthorizeAsync(HttpContext context, ServerActionDescriptor descriptor)
        {
            var call = context.Request.Headers[Call].ToString();
            SearchActions.Raise(SearchActions.Started, call);
            try
            {
                await Task.Delay(Timeout.Infinite, context.RequestAborted);
                return ServerActionAuthorizationResult.Success();
            }
            finally
            {
                SearchActions.Raise(SearchActions.Stopped, call);
            }
        }
    }

    /// <param name="requestTime">How long the app gives each request, or null for one that gives none.</param>
    /// <param name="timedBy">A middleware of the app's own, between the server and the action.</param>
    /// <param name="authorizes">Whether the app decides an action with <see cref="AsksElsewhere"/>.</param>
    /// <param name="overKestrel">Whether the app listens on a port of its own, where a caller that leaves closes a
    /// connection, or is called in memory.</param>
    private static async Task<(WebApplication App, Entries Log)> StartAsync(TimeSpan? requestTime = null, bool authorizes = false,
        bool overKestrel = false, Func<HttpContext, RequestDelegate, Task>? timedBy = null)
    {
        var log = new Entries();
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            WebRootPath = Directory.CreateTempSubdirectory("eq-action-token-").FullName,
        });
        if (overKestrel) builder.WebHost.UseUrls("http://127.0.0.1:0");
        else builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders().SetMinimumLevel(LogLevel.Debug).AddProvider(log);
        builder.Services.AddUI(options => options.ScanAssembly(typeof(ServerActionCancellationTests).Assembly));
        if (requestTime is { } time) builder.Services.AddRequestTimeouts(options => options.DefaultPolicy = new RequestTimeoutPolicy { Timeout = time });
        if (authorizes) builder.Services.AddScoped<IServerActionAuthorizationService, AsksElsewhere>();
        var app = builder.Build();
        app.Use(async (context, next) =>
        {
            try
            {
                await next(context);
                log.Ended.Enqueue(null);
            }
            catch (Exception ex)
            {
                log.Ended.Enqueue(ex);
                throw;
            }
        });
        if (timedBy is not null) app.Use(timedBy);
        if (requestTime is not null) app.UseRequestTimeouts();
        app.Use((context, next) =>
        {
            SearchActions.TimeOfTheRequest.Value = context.RequestAborted;
            return next(context);
        });
        app.MapUI();
        await app.StartAsync();
        return (app, log);
    }

    private static HttpClient ClientOf(WebApplication app, bool overKestrel) =>
        overKestrel ? new HttpClient { BaseAddress = new Uri(app.Urls.Single()) } : app.GetTestClient();

    /// <summary>Waits for a request to end on the server, which outlives its caller, with the cancellation ASP.NET Core's
    /// servers and exception handler take for no failure.</summary>
    private static async Task EndedAsCancelledAsync(WebApplication app, Entries log)
    {
        for (var tries = 0; tries < 600 && log.Ended.IsEmpty; tries++) await Task.Delay(50);
        log.Ended.Should().ContainSingle("the request ends").Which.Should().BeAssignableTo<OperationCanceledException>();
        // The server's own log is written after the request left the app, and a stopped one has written it.
        await app.StopAsync();
    }

    private static HttpRequestMessage Call(string action, string arguments) => new(HttpMethod.Post, "/api/_equantic/actions")
    {
        Content = new StringContent(
            $$"""{"actionId":"{{typeof(SearchActions).FullName}}/{{action}}","arguments":{{arguments}}}""", Encoding.UTF8, "application/json"),
    };

    [Theory]
    [InlineData("Last", """["tea"]""", "tea True False")]
    [InlineData("First", """["tea"]""", "tea True False")]
    [InlineData("Between", """["tea",2]""", "tea2 True False")]
    [InlineData("Alone", "[]", "alone True False")]
    [InlineData("Optional", """["tea"]""", "tea True False")]
    [InlineData("In", """["tea"]""", "tea True False")]
    [InlineData("Read", """["tea"]""", "tea True False")]
    [InlineData("Last", """["tea",{"isCancellationRequested":true}]""", "tea True False")]
    [InlineData("Last", """["tea",null]""", "tea True False")]
    public async Task AnActionsToken_IsTheRequests_WhateverTheRequestSends(string action, string arguments, string answer)
    {
        var (app, _) = await StartAsync();
        await using var _app = app;

        using var response = await app.GetTestClient().SendAsync(Call(action, arguments));
        var body = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.OK, body);
        JsonDocument.Parse(body).RootElement.GetProperty("result").GetString().Should().Be(answer);
    }

    /// <summary>In memory, and over a connection of Kestrel's, whose own log a failure would reach.</summary>
    [Theory]
    [InlineData("Wait", false)]
    [InlineData("Hold", false)]
    [InlineData("Reads", false)]
    [InlineData("Wait", true)]
    public async Task ACallerThatLeaves_StopsTheAction_AndNothingFailed(string action, bool overKestrel)
    {
        var (app, log) = await StartAsync(overKestrel: overKestrel);
        await using var _app = app;
        var call = $"{action} {Guid.NewGuid()}";
        using var caller = new CancellationTokenSource();

        var asked = ClientOf(app, overKestrel).SendAsync(Call(action, $"""["{call}"]"""), caller.Token);
        await SearchActions.Signal(SearchActions.Started, call).WaitAsync(TimeSpan.FromSeconds(30));
        await caller.CancelAsync();

        await FluentActions.Awaiting(() => asked).Should().ThrowAsync<OperationCanceledException>();
        await SearchActions.Signal(SearchActions.Stopped, call).WaitAsync(TimeSpan.FromSeconds(30));
        await EndedAsCancelledAsync(app, log);
        log.Written.Should().ContainSingle(entry => entry.Text.Contains("ended with the request")).Which.Level.Should().Be(LogLevel.Debug);
        log.Written.Should().NotContain(entry => entry.Level >= LogLevel.Warning);
    }

    /// <summary>The time the app gives its requests is not up: the middleware that tells the two apart is handed the
    /// cancellation, and Kestrel, whose connection closed, takes it for no failure either.</summary>
    [Theory]
    [InlineData("Wait")]
    [InlineData("Reads")]
    public async Task ACallerThatLeavesAnAppWithRequestTimeouts_FailsNothing(string action)
    {
        var (app, log) = await StartAsync(TimeSpan.FromMinutes(5), overKestrel: true);
        await using var _app = app;
        var call = $"{action} {Guid.NewGuid()}";
        using var caller = new CancellationTokenSource();

        var asked = ClientOf(app, overKestrel: true).SendAsync(Call(action, $"""["{call}"]"""), caller.Token);
        await SearchActions.Signal(SearchActions.Started, call).WaitAsync(TimeSpan.FromSeconds(30));
        await caller.CancelAsync();

        await FluentActions.Awaiting(() => asked).Should().ThrowAsync<OperationCanceledException>();
        await SearchActions.Signal(SearchActions.Stopped, call).WaitAsync(TimeSpan.FromSeconds(30));
        await EndedAsCancelledAsync(app, log);
        log.Written.Should().NotContain(entry => entry.Level >= LogLevel.Warning);
    }

    /// <summary>A call is cancelled wherever it is, and an app's authorization that asks a database with the request's token
    /// stops there: no failure of the app's, and never an answer that says it is.</summary>
    [Fact]
    public async Task ACallerThatLeavesWhileItIsAuthorized_FailsNothing()
    {
        var (app, log) = await StartAsync(authorizes: true);
        await using var _app = app;
        var call = $"authorized {Guid.NewGuid()}";
        using var caller = new CancellationTokenSource();
        var request = Call("Alone", "[]");
        request.Headers.Add(AsksElsewhere.Call, call);

        var asked = app.GetTestClient().SendAsync(request, caller.Token);
        await SearchActions.Signal(SearchActions.Started, call).WaitAsync(TimeSpan.FromSeconds(30));
        await caller.CancelAsync();

        await FluentActions.Awaiting(() => asked).Should().ThrowAsync<OperationCanceledException>();
        await EndedAsCancelledAsync(app, log);
        log.Written.Should().NotContain(entry => entry.Level >= LogLevel.Warning);
    }

    [Fact]
    public async Task AnActionThatGivesUpWithItsCallerWaiting_Failed_AndSaysSo()
    {
        var (app, log) = await StartAsync();
        await using var _app = app;

        using var response = await app.GetTestClient().SendAsync(Call("GivesUp", "[]"));

        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        log.Written.Should().ContainSingle(entry => entry.Level == LogLevel.Error);
    }

    /// <summary>
    /// The token an app's own request timeouts cancel is the request's, so the action stops as it does when its caller
    /// left, and here the caller waits for an answer: ASP.NET Core's, which its middleware writes from the exception. An
    /// action that takes no token meets it as its answer is written, and one that failed to read or write a connection the
    /// end of its time closed ended with it too.
    /// </summary>
    [Theory]
    [InlineData("Wait")]
    [InlineData("Hold")]
    [InlineData("Reads")]
    [InlineData("Slow")]
    [InlineData("Alone", true)]
    public async Task ARequestThatRunsOutOfTheAppsTime_IsAnsweredAsAspNetCoreAnswersIt(string action, bool authorizes = false)
    {
        var (app, log) = await StartAsync(TimeSpan.FromMilliseconds(200), authorizes);
        await using var _app = app;
        var arguments = action is "Slow" or "Alone" ? "[]" : $"""["{action} {Guid.NewGuid()}"]""";

        using var response = await app.GetTestClient().SendAsync(Call(action, arguments)).WaitAsync(TimeSpan.FromSeconds(30));

        response.StatusCode.Should().Be(HttpStatusCode.GatewayTimeout);
        log.Written.Should().NotContain(entry => entry.Level >= LogLevel.Error);
    }

    [Theory]
    [InlineData("Delete", "[]", null)]
    [InlineData("Page", "[]", null)]
    [InlineData("Last", "[]", null)]
    [InlineData("Tagged", "[]", null)]
    [InlineData("Tagged", """["tea"]""", "tea 0")]
    [InlineData("Tagged", """["tea",["a","b"]]""", "tea 2")]
    [InlineData("Page", """["tea"]""", "tea 2 Price 1.5 1 True")]
    [InlineData("Page", """["tea",5,null]""", "tea 5  1.5 1 True")]
    public async Task AnArgumentTheRequestLeavesOut_IsTheParametersDefault_OrTheRequestIsRefused(string action, string arguments, string? answer)
    {
        var (app, _) = await StartAsync();
        await using var _app = app;

        using var response = await app.GetTestClient().SendAsync(Call(action, arguments));
        var body = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(answer is null ? HttpStatusCode.BadRequest : HttpStatusCode.OK, body);
        if (answer is not null) JsonDocument.Parse(body).RootElement.GetProperty("result").GetString().Should().Be(answer);
        SearchActions.Ran.Should().BeEmpty();
    }

    /// <summary>What an <c>out</c> or a <c>ref</c> parameter gives back, no answer carries, so the action does not run.</summary>
    [Theory]
    [InlineData("Found", """["tea","label"]""")]
    [InlineData("Counted", """["tea",1]""")]
    public async Task AParameterThatGivesAValueBack_IsRefused(string action, string arguments)
    {
        var (app, _) = await StartAsync();
        await using var _app = app;

        using var response = await app.GetTestClient().SendAsync(Call(action, arguments));

        response.IsSuccessStatusCode.Should().BeFalse();
        SearchActions.Ran.Should().BeEmpty();
    }

    /// <summary>An app that gives its requests a time with a middleware of its own is answered by it, as one that uses
    /// ASP.NET Core's is: the cancellation reaches whoever cancelled the request.</summary>
    [Theory]
    [InlineData("Wait")]
    [InlineData("Reads")]
    public async Task ARequestThatRunsOutOfATimeTheAppsOwnMiddlewareGives_IsAnsweredByIt(string action)
    {
        var (app, log) = await StartAsync(timedBy: async (context, next) =>
        {
            using var time = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
            time.CancelAfter(TimeSpan.FromMilliseconds(200));
            context.RequestAborted = time.Token;
            try
            {
                await next(context);
            }
            catch (OperationCanceledException)
            {
                context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            }
        });
        await using var _app = app;

        using var response = await app.GetTestClient().SendAsync(Call(action, $"""["{action} {Guid.NewGuid()}"]"""));

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        log.Written.Should().NotContain(entry => entry.Level >= LogLevel.Warning);
    }
}
