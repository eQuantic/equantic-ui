using System.Text.Json;
using System.Threading.Channels;
using eQuantic.UI.Primitives;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace eQuantic.UI.Server;

/// <summary>
/// The three endpoints of the pages' connections: the stream a page holds open, and the two requests
/// that bind and release a topic on it. Nothing here publishes: a client only listens.
/// </summary>
internal static class ServerEventsEndpoints
{
    /// <summary>Where the stream is served; the runtime's client reads the same path.</summary>
    public const string Path = "/_equantic/events";

    /// <summary>The longest topic name a request may carry.</summary>
    private const int MaxTopicLength = 512;

    /// <summary>
    /// The largest body a bind or release request may send: a topic of <see cref="MaxTopicLength"/>
    /// characters, each escaped as JSON may escape it, with room to spare. The endpoints are open to
    /// anyone, and without a cap a request made the server parse whatever Kestrel's own limit lets
    /// through to read one short string.
    /// </summary>
    private const int MaxBodyBytes = 8 * 1024;

    /// <summary>The refusal's body is the client's protocol, so the app's own JSON settings never rename it.</summary>
    private static readonly JsonSerializerOptions Protocol = new();

    /// <summary>
    /// Maps the three endpoints, each open to an anonymous request: what a page may hear is decided per
    /// topic, by the rules the app configured, and a stream carries nothing until a topic is bound to
    /// it. An app's fallback authorization policy would otherwise refuse the stream itself, and with it
    /// every topic the app allowed anyone to hear.
    /// </summary>
    public static IEndpointRouteBuilder MapServerEvents(this IEndpointRouteBuilder endpoints,
        IReadOnlyList<Action<IEndpointConventionBuilder>> conventions)
    {
        // One group, so what the app attaches (ServerEventsBuilder.ConfigureEndpoints) reaches all three.
        var group = endpoints.MapGroup(Path);
        group.AllowAnonymous();
        group.RunInTheServedCulture();
        group.MapGet("", StreamAsync);
        group.MapPost("/{connection}/subscribe", SubscribeAsync);
        group.MapPost("/{connection}/release", ReleaseAsync);
        foreach (var convention in conventions) convention(group);
        return endpoints;
    }

    private static async Task StreamAsync(HttpContext http)
    {
        if (!AcceptsOrigin(http)) return;
        var options = http.RequestServices.GetRequiredService<IOptions<ServerEventsOptions>>().Value;
        var connections = http.RequestServices.GetRequiredService<ServerEventConnections>();
        // Past the instance's cap the page is told to come back, before any handler of the app runs.
        // Its client tries again after a growing wait, as after any stream that failed (#1292).
        if (connections.Open(options.MaxQueuedEventsPerConnection, options.MaxConnections) is not { } connection)
        {
            http.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            http.Response.Headers.RetryAfter = "5";
            return;
        }
        // The stream ends with its request or with the app. A graceful shutdown waits for every
        // request in flight, and a stream left open held the instance until the host's timeout
        // instead of sending its page to connect again, to this instance once it is back or to
        // another one.
        var stopping = http.RequestServices.GetService<IHostApplicationLifetime>()?.ApplicationStopping
                       ?? CancellationToken.None;

        http.Response.Headers.ContentType = "text/event-stream";
        http.Response.Headers.CacheControl = "no-cache";
        // A reverse proxy that buffers the response would hold every event back until it closes.
        http.Response.Headers["X-Accel-Buffering"] = "no";
        http.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();

        // ...and with its own queue's overflow, which a page that stopped reading causes while the
        // stream is blocked writing to it, and with its lifetime: the page connects again and binds its
        // topics again, each authorized as it stands then (#1292).
        // Up to a tenth shorter, at random, so the streams a restart opened together do not all end, and
        // bind their topics again, in the same second.
        // The lifetime and the heartbeat go by the app's clock, so a test moves them (#2668).
        var time = http.RequestServices.GetRequiredService<TimeProvider>();
        using var lifetime = new CancellationTokenSource(options.MaxConnectionLifetime * (1 - Random.Shared.NextDouble() / 10), time);
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(http.RequestAborted, stopping, connection.Overflowed,
            lifetime.Token);
        var aborted = ending.Token;
        try
        {
            await Notify(http, handler => handler.OnConnectedAsync(new ServerEventConnectionContext(connection.Id, http)));
            await WriteAsync(http, ServerEventFrames.Connected(connection.Id), aborted);

            while (!aborted.IsCancellationRequested)
            {
                string frame;
                using (var quiet = new CancellationTokenSource(options.HeartbeatInterval, time))
                using (var waiting = CancellationTokenSource.CreateLinkedTokenSource(aborted, quiet.Token))
                {
                    try
                    {
                        frame = await connection.Frames.ReadAsync(waiting.Token);
                    }
                    catch (OperationCanceledException) when (!aborted.IsCancellationRequested)
                    {
                        frame = ServerEventFrames.Heartbeat;
                    }
                    catch (ChannelClosedException)
                    {
                        // Closed because the page stopped reading: ending the response makes it connect again.
                        break;
                    }
                }

                await WriteAsync(http, frame, aborted);
            }
        }
        catch (OperationCanceledException) when (aborted.IsCancellationRequested)
        {
            // The page went away, or the app is stopping.
        }
        finally
        {
            // After any bind or release still telling its handlers: they hear this one's leave last.
            await connection.Transitions.WaitAsync();
            try
            {
                foreach (var topic in connections.Close(connection, http))
                    await Notify(http, handler => handler.OnReleasedAsync(topic));
                await Notify(http, handler => handler.OnDisconnectedAsync(new ServerEventConnectionContext(connection.Id, http)));
            }
            finally
            {
                connection.Transitions.Release();
            }
        }
    }

    private static async Task SubscribeAsync(HttpContext http)
    {
        if (!AcceptsOrigin(http) || !AcceptsBody(http)) return;
        var connections = http.RequestServices.GetRequiredService<ServerEventConnections>();
        if (!connections.TryGet(http.Request.RouteValues["connection"] as string ?? "", out var connection))
        {
            http.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        if (await ReadTopicAsync(http) is not { } topic) return;

        if (connection!.Holds(topic))
        {
            http.Response.StatusCode = StatusCodes.Status204NoContent;
            return;
        }

        // Read again when the topic is bound: this one only spares the authorization a request that
        // is already over the limit.
        var limit = http.RequestServices.GetRequiredService<IOptions<ServerEventsOptions>>().Value.MaxTopicsPerConnection;
        if (connection.TopicCount >= limit)
        {
            await RefuseAsync(http, ServerTopicRefusalReason.LimitReached);
            return;
        }

        var authorizer = http.RequestServices.GetRequiredService<ServerTopicAuthorizer>();
        // Authorized or refused, and nothing else: the union says which, and the switch reads both.
        await (await authorizer.AuthorizeAsync(http, connection.Id, topic) switch
        {
            ServerTopicRefusalReason refusal => RefuseAsync(http, refusal),
            ServerTopicContext context => BindAsync(http, connections, connection, context, limit),
        });
    }

    /// <summary>Binds an authorized topic to its connection, the handlers told, and answers the page.</summary>
    private static async Task BindAsync(HttpContext http, ServerEventConnections connections, ServerEventConnection connection,
        ServerTopicContext context, int limit)
    {
        // The bind and its subscribed are one transition: a close that comes while the handlers hear it
        // waits for them, and they hear the leave after the join.
        ServerTopicBinding binding;
        await connection.Transitions.WaitAsync(http.RequestAborted);
        try
        {
            binding = connections.Bind(connection, context, limit);
            if (binding == ServerTopicBinding.Bound)
                await Notify(http, handler => handler.OnSubscribedAsync(context));
        }
        finally
        {
            connection.Transitions.Release();
        }

        switch (binding)
        {
            case ServerTopicBinding.LimitReached:
                await RefuseAsync(http, ServerTopicRefusalReason.LimitReached);
                return;
            case ServerTopicBinding.ConnectionClosed:
                // The stream ended while the topic was being authorized: the page's next connection
                // binds it again.
                http.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
        }

        http.Response.StatusCode = StatusCodes.Status204NoContent;
    }

    private static async Task ReleaseAsync(HttpContext http)
    {
        if (!AcceptsOrigin(http) || !AcceptsBody(http)) return;
        var connections = http.RequestServices.GetRequiredService<ServerEventConnections>();
        if (!connections.TryGet(http.Request.RouteValues["connection"] as string ?? "", out var connection))
        {
            http.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        if (await ReadTopicAsync(http) is not { } topic) return;

        await connection!.Transitions.WaitAsync(http.RequestAborted);
        try
        {
            if (connections.Release(connection, topic, http) is { } released)
                await Notify(http, handler => handler.OnReleasedAsync(released));
        }
        finally
        {
            connection.Transitions.Release();
        }
        http.Response.StatusCode = StatusCodes.Status204NoContent;
    }

    /// <summary>
    /// Whether the request comes from where the app's pages are, by the rule the Server Actions and the
    /// uploads apply (<see cref="AllowedRequestOrigins"/>): an origin the app's CORS policy admits with
    /// credentials could otherwise bind its visitor's topics to a stream it opened (#1292).
    /// </summary>
    private static bool AcceptsOrigin(HttpContext http)
    {
        if (http.RequestServices.GetRequiredService<AllowedRequestOrigins>().Allows(http.Request)) return true;
        http.Response.StatusCode = StatusCodes.Status403Forbidden;
        return false;
    }

    /// <summary>
    /// Whether a bind or release request may be read: a JSON body, within <see cref="MaxBodyBytes"/>.
    /// JSON is what makes the request the page's own. A topic is authorized as the request that binds
    /// it, cookies included, and bound to whichever connection its path names, so a hostile page that
    /// could send one would bind its visitor's topics to a stream it opened itself. A body of any
    /// other type is a request a form or a <c>no-cors</c> fetch can send from another site; a JSON one
    /// from another origin needs the browser's preflight, which an app without a CORS policy for that
    /// origin refuses before the request leaves.
    /// </summary>
    private static bool AcceptsBody(HttpContext http)
    {
        if (!http.Request.HasJsonContentType())
        {
            http.Response.StatusCode = StatusCodes.Status415UnsupportedMediaType;
            return false;
        }

        if (http.Request.ContentLength > MaxBodyBytes)
        {
            http.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
            return false;
        }

        // A chunked body states no length: Kestrel enforces the cap while it reads, and so does the stream it is read
        // through where the feature can no longer be written.
        if (http.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit)
            limit.MaxRequestBodySize = MaxBodyBytes;
        return true;
    }

    /// <summary>
    /// The topic a bind or release request names, or null once the request is refused: 400 when its body names none,
    /// and what the server says of a body it could not read, 413 for one past <see cref="MaxBodyBytes"/> (#2731).
    /// </summary>
    private static async Task<string?> ReadTopicAsync(HttpContext http)
    {
        try
        {
            using var body = await JsonDocument.ParseAsync(new BoundedReadStream(http.Request.Body, MaxBodyBytes),
                new JsonDocumentOptions { MaxDepth = 4 }, http.RequestAborted);
            if (body.RootElement.ValueKind == JsonValueKind.Object
                && body.RootElement.TryGetProperty("topic", out var topic)
                && topic.ValueKind == JsonValueKind.String
                && topic.GetString() is { Length: > 0 and <= MaxTopicLength } name)
                return name;
            http.Response.StatusCode = StatusCodes.Status400BadRequest;
        }
        catch (JsonException)
        {
            http.Response.StatusCode = StatusCodes.Status400BadRequest;
        }
        catch (BadHttpRequestException refused)
        {
            http.Response.StatusCode = refused.StatusCode;
        }
        return null;
    }

    private static async Task RefuseAsync(HttpContext http, ServerTopicRefusalReason reason)
    {
        http.Response.StatusCode = StatusCodes.Status403Forbidden;
        await http.Response.WriteAsJsonAsync(new { reason = JsonNamingPolicy.CamelCase.ConvertName(reason.ToString()) },
            Protocol);
    }

    private static async Task WriteAsync(HttpContext http, string frame, CancellationToken aborted)
    {
        await http.Response.WriteAsync(frame, aborted);
        await http.Response.Body.FlushAsync(aborted);
    }

    /// <summary>Tells every registered handler; one that throws is logged and the rest still hear it.</summary>
    private static async Task Notify(HttpContext http, Func<IServerEventHandler, ValueTask> notify)
    {
        foreach (var handler in http.RequestServices.GetServices<IServerEventHandler>())
        {
            try
            {
                await notify(handler);
            }
            catch (Exception exception)
            {
                http.RequestServices.GetService<ILoggerFactory>()?
                    .CreateLogger("eQuantic.UI.Server.ServerEvents")
                    .LogError(exception, "The server events handler {Handler} threw.", handler.GetType().FullName);
            }
        }
    }
}
