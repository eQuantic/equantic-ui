using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Text;
using System.Threading.Channels;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server.Tests.ServerEvents;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// A request whose body cannot be read whole, on a real Kestrel (#2731). It refuses a body past the limit and one that
/// ends early with the same exception, and says which in its status, so both were answered 413 and logged as over the
/// limit. Nothing but the server's own socket makes the second kind.
/// </summary>
public class ARequestBodyThatDoesNotArriveTests
{
    private const string Begun = """{"actionId":"Nowhere","arguments":[""";

    /// <summary>The length the request announces is more than it sends before it closes its side.</summary>
    [Fact]
    public async Task AnActionsBodyCutShort_IsNotAnsweredAsOneTooLarge()
    {
        await using var app = await Served.StartAsync();

        var status = await app.SendAsync(ServerActionsEndpoint.Path, $"Content-Length: 251\r\n\r\n{Begun}");

        status.Should().Be(StatusCodes.Status400BadRequest);
        app.Logged.Should().ContainSingle().Which.Should()
            .Contain("ended before the 251 bytes it announced").And.NotContain("limit");
    }

    /// <summary>A chunked body announces no length, so the log says what the server said of it.</summary>
    [Fact]
    public async Task AnActionsChunkedBodyCutShort_IsNotAnsweredAsOneTooLarge()
    {
        await using var app = await Served.StartAsync();

        var status = await app.SendAsync(ServerActionsEndpoint.Path, $"Transfer-Encoding: chunked\r\n\r\n{Chunk(Begun)}");

        status.Should().Be(StatusCodes.Status400BadRequest);
        app.Logged.Should().ContainSingle().Which.Should()
            .Contain("could not be read").And.Contain("nexpected end").And.NotContain("limit");
    }

    /// <summary>A body that stops arriving is refused by the server's own patience, which is neither of the other two.</summary>
    [Fact]
    public async Task AnActionsBodyThatComesTooSlowly_IsAnsweredAsThat()
    {
        await using var app = await Served.StartAsync(patience: new MinDataRate(1_000_000, TimeSpan.FromSeconds(1.5)));

        var status = await app.SendAsync(ServerActionsEndpoint.Path, $"Content-Length: 251\r\n\r\n{Begun}", close: false);

        status.Should().Be(StatusCodes.Status408RequestTimeout);
        app.Logged.Should().ContainSingle().Which.Should()
            .Contain("could not be read").And.Contain("too slowly").And.NotContain("limit");
    }

    /// <summary>Kestrel's own refusal of a body past the limit, which a request that announces no length reaches.</summary>
    [Fact]
    public async Task AnActionsBodyPastTheLimit_IsStillAnsweredAndLoggedAsThat()
    {
        await using var app = await Served.StartAsync(limit: 64);

        var status = await app.SendAsync(ServerActionsEndpoint.Path,
            $"Transfer-Encoding: chunked\r\n\r\n{Chunk(Begun + new string(' ', 200))}");

        status.Should().Be(StatusCodes.Status413PayloadTooLarge);
        app.Logged.Should().ContainSingle().Which.Should().Contain("exceeded the 64-byte limit");
    }

    /// <summary>The bind and the release of a topic answered 400 to every body the server refused, one past their 8 KB
    /// included, where it announced no length. The page stays connected: a request whose page is gone is cancelled, and
    /// nobody reads what it would have been answered.</summary>
    [Theory]
    [InlineData("subscribe")]
    [InlineData("release")]
    public async Task ATopicsBody_IsAnsweredWithWhatTheServerSaysOfIt(string action)
    {
        await using var app = await Served.StartAsync(patience: new MinDataRate(1_000_000, TimeSpan.FromSeconds(1.5)));
        using var client = new HttpClient { BaseAddress = app.Address };
        await using var stream = await ServerEventStream.OpenAsync(client);
        var path = $"/_equantic/events/{stream.ConnectionId}/{action}";

        var tooLarge = await app.SendAsync(path,
            $"Transfer-Encoding: chunked\r\n\r\n{Chunk("{\"padding\":\"" + new string('x', 16 * 1024))}", close: false);
        var tooSlow = await app.SendAsync(path, "Content-Length: 251\r\n\r\n{\"topic\":", close: false);

        tooLarge.Should().Be(StatusCodes.Status413PayloadTooLarge);
        tooSlow.Should().Be(StatusCodes.Status408RequestTimeout);
    }

    private static string Chunk(string text) => $"{text.Length:x}\r\n{text}\r\n";

    private sealed class Served(WebApplication app, SemaphoreSlim arrived, Channel<int> answers, Endpoint log) : IAsyncDisposable
    {
        public Uri Address { get; } = new(app.Urls.First());

        /// <summary>What the Server Action endpoint logged, a line each.</summary>
        public ConcurrentQueue<string> Logged => log.Lines;

        /// <summary>The app, with no least rate for a body unless a case states one: Kestrel's own refuses a body five seconds
        /// after it stops, so a runner slower than that answered 408 to one the case had cut short (#3188).</summary>
        public static async Task<Served> StartAsync(long? limit = null, MinDataRate? patience = null)
        {
            var arrived = new SemaphoreSlim(0);
            var answers = Channel.CreateUnbounded<int>();
            var log = new Endpoint();
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.WebHost.ConfigureKestrel(kestrel => kestrel.Limits.MinRequestBodyDataRate = patience);
            builder.Logging.AddProvider(log);
            if (limit is not null)
                builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    [$"{ServerActionsOptions.SectionName}:{nameof(ServerActionsOptions.MaxRequestBodySize)}"] = $"{limit}",
                });
            builder.Services.AddUI(options =>
            {
                options.ScanAssembly(typeof(ARequestBodyThatDoesNotArriveTests).Assembly);
                options.UseServerEvents(_ => { });
            });
            var app = builder.Build();
            // The server closes the connection of a body that ended early without answering it, so the status is read
            // here, where the app's own log reads it.
            app.Use(async (http, next) =>
            {
                if (http.Request.Method == HttpMethods.Post) arrived.Release();
                try
                {
                    await next();
                }
                catch (Exception unanswered) when (http.Request.Method == HttpMethods.Post)
                {
                    answers.Writer.TryComplete(unanswered);
                    throw;
                }
                if (http.Request.Method == HttpMethods.Post) answers.Writer.TryWrite(http.Response.StatusCode);
            });
            app.MapUI();
            await app.StartAsync();
            return new Served(app, arrived, answers, log);
        }

        /// <summary>Posts the head and the body it is given over a socket of its own, closes the sending side unless told
        /// not to, and says the status the app answered with. It closes once the app has the request: closed at once, the
        /// connection could end before the server turned to it, as it did on Windows, and the app never saw the request.</summary>
        public async Task<int> SendAsync(string path, string rest, bool close = true)
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(1));
            using var client = new TcpClient();
            await client.ConnectAsync(Address.Host, Address.Port, timeout.Token);
            await client.GetStream().WriteAsync(Encoding.ASCII.GetBytes(
                $"POST {path} HTTP/1.1\r\nHost: {Address.Authority}\r\nContent-Type: application/json\r\n{rest}"), timeout.Token);
            await arrived.WaitAsync(timeout.Token);
            if (close) client.Client.Shutdown(SocketShutdown.Send);
            return await answers.Reader.ReadAsync(timeout.Token);
        }

        public async ValueTask DisposeAsync()
        {
            await app.StopAsync();
            await app.DisposeAsync();
        }
    }

    private sealed class Endpoint : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<string> Lines { get; } = new();

        public ILogger CreateLogger(string categoryName) =>
            categoryName == typeof(ServerActionsEndpoint).FullName
                ? this
                : Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel)) Lines.Enqueue(formatter(state, exception));
        }

        public void Dispose()
        {
        }
    }
}
