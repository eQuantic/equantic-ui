using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using eQuantic.UI.Primitives;
using eQuantic.UI.Server.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace eQuantic.UI.Server.Tests.ServerEvents;

/// <summary>
/// The server's half of server events (#291), over HTTP against a test server: the stream a page holds,
/// the requests that bind and release a topic, authorization by template, the publisher, the backplane
/// seam, the lifecycle handlers and the limits. One test per scenario of the <c>server-events</c> spec
/// that the server decides; the browser's half is the runtime's suite.
/// </summary>
public class ServerEventsTests
{
    private static readonly ServerTopic<Quote> Prices = new("prices");
    private static readonly TimeSpan Quiet = TimeSpan.FromMilliseconds(200);

    private static ServerTopic<string> Room(string id) => new($"room:{id}");

    /// <summary>Waits for what the server does after a response has already gone out.</summary>
    private static async Task Until(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (!condition())
        {
            if (DateTime.UtcNow > deadline) throw new TimeoutException("The server never got there.");
            await Task.Delay(20);
        }
    }

    /// <summary>
    /// What was published before this reached no page: a topic the page hears is published to, and its event is the
    /// first to come. A heartbeat shows nothing, since on a busy machine one is in the stream already (#2668).
    /// </summary>
    private static async Task NothingReached(ServerEventsApp app, ServerEventStream stream)
    {
        (await app.SubscribeAsync(stream.ConnectionId, "room:heard")).Should().BeNull();
        await app.PublishAsync(Room("heard"), "heard");
        JsonDocument.Parse((await stream.NextEventAsync()).Data!).RootElement.GetProperty("payload").GetString().Should().Be("heard");
    }

    private static Task<ServerEventsApp> AnonymousApp(Action<ServerEventsBuilder>? more = null, TimeProvider? clock = null) =>
        ServerEventsApp.StartAsync(events =>
        {
            events.Topic("prices", rule => rule.AllowAnonymous())
                .Topic("room:{roomId}", rule => rule.AllowAnonymous())
                .Configure(options => options.HeartbeatInterval = Quiet);
            more?.Invoke(events);
        }, services => services.AddSingleton(clock ?? TimeProvider.System));

    [Fact]
    public async Task AStream_IsAnEventStream_ThatHandsItsConnectionIdFirst()
    {
        await using var app = await AnonymousApp();
        await using var stream = await app.OpenStreamAsync();

        stream.ContentType.Should().Be("text/event-stream");
        stream.ConnectionId.Should().MatchRegex("^[A-Za-z0-9_-]{22}$", "a random token of 16 bytes, base64url");
    }

    [Fact]
    public async Task APublishedPayload_ReachesTheSubscribedPage_AsTheWireWritesIt()
    {
        await using var app = await AnonymousApp();
        await using var stream = await app.OpenStreamAsync();
        (await app.SubscribeAsync(stream.ConnectionId, "prices")).Should().BeNull();

        var quote = new Quote("EQ", 10.50m, 9_007_199_254_740_993);
        await app.PublishAsync(Prices, quote);

        var frame = await stream.NextEventAsync();
        frame.Event.Should().Be("message");
        var data = JsonDocument.Parse(frame.Data!).RootElement;
        data.GetProperty("topic").GetString().Should().Be("prices");
        data.GetProperty("payload").GetRawText().Should().Be(JsonSerializer.Serialize(quote, EqJson.Options),
            "the payload is written as a Server Action's result is, a long and a decimal as text");
    }

    [Fact]
    public async Task OneConnection_CarriesEveryTopicItHolds()
    {
        await using var app = await AnonymousApp();
        await using var stream = await app.OpenStreamAsync();
        foreach (var topic in new[] { "prices", "room:a", "room:b" })
            (await app.SubscribeAsync(stream.ConnectionId, topic)).Should().BeNull();

        await app.PublishAsync(Room("b"), "to b");
        await app.PublishAsync(Prices, new Quote("EQ", 1m, 1));
        await app.PublishAsync(Room("a"), "to a");

        var topics = new List<string?>();
        for (var i = 0; i < 3; i++)
            topics.Add(JsonDocument.Parse((await stream.NextEventAsync()).Data!).RootElement.GetProperty("topic").GetString());
        topics.Should().Equal("room:b", "prices", "room:a");
    }

    [Fact]
    public async Task ATopicNoTemplateMatches_IsRefused_AndReceivesNothing()
    {
        await using var app = await AnonymousApp();
        await using var stream = await app.OpenStreamAsync();

        (await app.SubscribeAsync(stream.ConnectionId, "orders:7")).Should().Be("unknown");
        await app.PublishAsync(new ServerTopic<string>("orders:7"), "secret");

        await NothingReached(app, stream);
    }

    [Fact]
    public async Task APolicyTheRequestMeets_Binds_AndOneItDoesNot_IsRefused()
    {
        await using var app = await ServerEventsApp.StartAsync(
            events => events.Topic("room:{roomId}", rule => rule.RequireAuthorization("RoomMember"))
                .Configure(options => options.HeartbeatInterval = Quiet),
            services => services
                .AddAuthorization(options => options.AddPolicy("RoomMember", policy => policy.AddRequirements(new RoomMemberRequirement())))
                .AddSingleton<IAuthorizationHandler, RoomMemberHandler>());
        await using var stream = await app.OpenStreamAsync();

        (await app.SubscribeAsync(stream.ConnectionId, "room:a", request => request.Headers.Add("X-Room", "a"))).Should().BeNull();
        (await app.SubscribeAsync(stream.ConnectionId, "room:b", request => request.Headers.Add("X-Room", "a"))).Should().Be("forbidden");

        await app.PublishAsync(Room("b"), "not for this page");
        await app.PublishAsync(Room("a"), "for this page");
        JsonDocument.Parse((await stream.NextEventAsync()).Data!).RootElement.GetProperty("payload").GetString()
            .Should().Be("for this page");
    }

    [Fact]
    public async Task ADelegate_ReadsTheTemplatesValues_AndTheRequest()
    {
        ServerTopicContext? seen = null;
        string? path = null;
        await using var app = await ServerEventsApp.StartAsync(events => events.Topic(
            "room:{roomId}:participant:{participantId}",
            rule => rule.Authorize(topic =>
            {
                // Read while the request lasts: the server reuses an HttpContext once its request ends.
                seen = topic;
                path = topic.HttpContext.Request.Path.Value;
                return topic.Values["participantId"] == "7";
            })));
        await using var stream = await app.OpenStreamAsync();

        (await app.SubscribeAsync(stream.ConnectionId, "room:a:participant:7")).Should().BeNull();
        seen!.Values.Should().Contain("roomId", "a").And.Contain("participantId", "7");
        seen.ConnectionId.Should().Be(stream.ConnectionId);
        path.Should().EndWith("/subscribe");
        (await app.SubscribeAsync(stream.ConnectionId, "room:a:participant:8")).Should().Be("forbidden");
    }

    [Fact]
    public async Task TheTemplateWhoseLiteralsFixMore_Rules()
    {
        await using var app = await ServerEventsApp.StartAsync(events => events
            .Topic("room:{roomId}", rule => rule.AllowAnonymous())
            .Topic("room:{roomId}:participant:{participantId}", rule => rule.Authorize(_ => false)));
        await using var stream = await app.OpenStreamAsync();

        (await app.SubscribeAsync(stream.ConnectionId, "room:a:participant:7")).Should().Be("forbidden",
            "room:{roomId} also matches it, its parameter taking the rest, and the participant's template is the one the app meant");
        (await app.SubscribeAsync(stream.ConnectionId, "room:a")).Should().BeNull();
    }

    /// <summary>
    /// Two rules for one template, a library's and the app's, both rule, and each must allow the
    /// subscription: the first one registered decided alone, so the library's anonymous <c>prices</c>
    /// hid the app's, which requires a signed-in user (Copilot on #647).
    /// </summary>
    [Fact]
    public async Task TwoRulesForOneTemplate_BothRule_AcrossTwoUseServerEventsCalls()
    {
        await using var app = await ServerEventsApp.StartAsync(
            events => events.Topic("prices", rule => rule.RequireAuthorization()),
            services =>
            {
                services.AddAuthentication(BearerHeader.Name).AddScheme<AuthenticationSchemeOptions, BearerHeader>(BearerHeader.Name, null);
                services.AddAuthorization();
            },
            ui: library => library.UseServerEvents(events => events.Topic("prices", rule => rule.AllowAnonymous())));
        await using var stream = await app.OpenStreamAsync();

        (await app.SubscribeAsync(stream.ConnectionId, "prices")).Should().Be("forbidden",
            "the app requires a signed-in user for prices, whatever the library registered first");
        (await app.SubscribeAsync(stream.ConnectionId, "prices", request => request.Headers.Add("X-Bearer", "token")))
            .Should().BeNull();
    }

    /// <summary>
    /// Templates of different shapes that fix as much of a topic both rule on it, and the topic carries
    /// the values of each: <c>{kind}:hall</c> and <c>room:{roomId}</c> each fix five characters of
    /// <c>room:hall</c>.
    /// </summary>
    [Fact]
    public async Task TemplatesThatFixAsMuch_EachMustAllow_AndTheTopicCarriesTheValuesOfEach()
    {
        RecordingHandler.Heard.Clear();
        await using var app = await ServerEventsApp.StartAsync(events => events
            .Topic("{kind}:hall", rule => rule.Authorize(topic => topic.Values["kind"] != "attic"))
            .Topic("room:{roomId}", rule => rule.AllowAnonymous())
            .AddHandler<RecordingHandler>());
        await using var stream = await app.OpenStreamAsync();

        (await app.SubscribeAsync(stream.ConnectionId, "room:hall")).Should().BeNull();
        RecordingHandler.Heard.Should().Contain(heard => heard.StartsWith("subscribed room:hall roomId=hall "),
            "the handler reads roomId, which only the template registered second gives");
        (await app.SubscribeAsync(stream.ConnectionId, "attic:hall")).Should().Be("forbidden");

        await using var tighter = await ServerEventsApp.StartAsync(events => events
            .Topic("room:{roomId}", rule => rule.AllowAnonymous())
            .Topic("{kind}:hall", rule => rule.Authorize(topic => topic.Values["kind"] != "room")));
        await using var second = await tighter.OpenStreamAsync();

        (await tighter.SubscribeAsync(second.ConnectionId, "room:hall")).Should().Be("forbidden",
            "the anonymous room rule was registered first, and the hall rule that refuses it rules too");
        (await tighter.SubscribeAsync(second.ConnectionId, "room:attic")).Should().BeNull("only room:{roomId} matches it");
    }

    /// <summary>A parameter's default, which the route syntax gives, matches a topic that leaves it out.</summary>
    [Fact]
    public async Task ATemplatesDefault_FillsAParameterTheTopicLeavesOut()
    {
        string? room = null;
        await using var app = await ServerEventsApp.StartAsync(events => events
            .Topic("room/{roomId=lobby}", rule => rule.Authorize(topic =>
            {
                room = topic.Values["roomId"];
                return true;
            })));
        await using var stream = await app.OpenStreamAsync();

        (await app.SubscribeAsync(stream.ConnectionId, "room")).Should().BeNull();
        room.Should().Be("lobby");
    }

    /// <summary>
    /// A policy restricted to a scheme is met only by that scheme's user, as the authorization
    /// middleware evaluates it: the default scheme's signed-in user met a bearer-only policy, because
    /// the requirements ran against the request's principal without the policy's schemes (#647).
    /// </summary>
    [Fact]
    public async Task APolicyRestrictedToAScheme_IsMetOnlyByThatSchemesUser()
    {
        string? heard = null;
        await using var app = await ServerEventsApp.StartAsync(
            events => events.Topic("inbox:{user}", rule => rule
                .RequireAuthorization("BearerOnly")
                .Authorize(topic =>
                {
                    heard = topic.HttpContext.User.Identity?.Name;
                    return true;
                })),
            services =>
            {
                services.AddAuthentication(EveryoneIsAlice.Name)
                    .AddScheme<AuthenticationSchemeOptions, EveryoneIsAlice>(EveryoneIsAlice.Name, null)
                    .AddScheme<AuthenticationSchemeOptions, BearerHeader>(BearerHeader.Name, null);
                services.AddAuthorization(options => options.AddPolicy("BearerOnly", policy => policy
                    .AddAuthenticationSchemes(BearerHeader.Name)
                    .RequireAuthenticatedUser()));
            });
        await using var stream = await app.OpenStreamAsync();

        (await app.SubscribeAsync(stream.ConnectionId, "inbox:bob")).Should().Be("forbidden",
            "the default scheme's alice is signed in, but not by the scheme the policy names");
        (await app.SubscribeAsync(stream.ConnectionId, "inbox:bob", request => request.Headers.Add("X-Bearer", "token")))
            .Should().BeNull();
        heard.Should().Be("bob", "the topic's rule reads the principal the policy's scheme answered");
    }

    [Fact]
    public async Task RequiringAnAuthenticatedUser_RefusesAnAnonymousRequest()
    {
        await using var app = await ServerEventsApp.StartAsync(events => events.Topic("me", rule => rule.RequireAuthorization()));
        await using var stream = await app.OpenStreamAsync();

        (await app.SubscribeAsync(stream.ConnectionId, "me")).Should().Be("forbidden");
    }

    [Fact]
    public async Task AClientOnlyListens()
    {
        await using var app = await AnonymousApp();

        (await app.SubscribeAsync("not-a-connection", "prices")).Should().Be("HTTP 404");
        (await app.ReleaseAsync("not-a-connection", "prices")).Should().Be(HttpStatusCode.NotFound);
        using var publish = await app.Client.PostAsync("/_equantic/events", new StringContent("{}"));
        publish.IsSuccessStatusCode.Should().BeFalse("nothing a client sends publishes");
    }

    [Fact]
    public async Task AReleasedTopic_StopsReceiving()
    {
        await using var app = await AnonymousApp();
        await using var stream = await app.OpenStreamAsync();
        (await app.SubscribeAsync(stream.ConnectionId, "room:a")).Should().BeNull();

        (await app.ReleaseAsync(stream.ConnectionId, "room:a")).Should().Be(HttpStatusCode.NoContent);
        await app.PublishAsync(Room("a"), "after the release");

        await NothingReached(app, stream);
    }

    [Fact]
    public async Task TheTopicLimit_IsReadFromConfiguration_AndRefusesTheNextSubscription()
    {
        await using var app = await ServerEventsApp.StartAsync(
            events => events.Topic("room:{roomId}", rule => rule.AllowAnonymous()),
            configuration: new Dictionary<string, string?> { ["Eq:ServerEvents:MaxTopicsPerConnection"] = "2" });
        await using var stream = await app.OpenStreamAsync();

        (await app.SubscribeAsync(stream.ConnectionId, "room:a")).Should().BeNull();
        (await app.SubscribeAsync(stream.ConnectionId, "room:b")).Should().BeNull();
        (await app.SubscribeAsync(stream.ConnectionId, "room:c")).Should().Be("limitReached");
    }

    [Fact]
    public async Task APayloadPastTheLimit_ThrowsWhenPublished()
    {
        await using var app = await AnonymousApp(events => events.Configure(options => options.MaxPayloadBytes = 16));

        var publish = async () => await app.PublishAsync(Room("a"), new string('x', 64));

        (await publish.Should().ThrowAsync<InvalidOperationException>())
            .WithMessage("*'room:a'*16 bytes*Eq:ServerEvents:MaxPayloadBytes*");
    }

    [Fact]
    public async Task AnEventsId_TravelsAsTheStreamsId_AndOneWithALineBreak_Throws()
    {
        await using var app = await AnonymousApp();
        await using var stream = await app.OpenStreamAsync();
        (await app.SubscribeAsync(stream.ConnectionId, "room:a")).Should().BeNull();

        await app.PublishAsync(Room("a"), "seventh", new ServerEventPublishOptions { Id = "7" });
        (await stream.NextEventAsync()).Id.Should().Be("7");

        var broken = async () => await app.PublishAsync(Room("a"), "x", new ServerEventPublishOptions { Id = "7\n8" });
        await broken.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task ALineSeparatorInsideAJsonString_StaysInTheString()
    {
        await using var app = await AnonymousApp();
        await using var stream = await app.OpenStreamAsync();
        (await app.SubscribeAsync(stream.ConnectionId, "room:a")).Should().BeNull();

        // As a backplane may carry it: indented with CRLF, by a serializer that leaves U+2028 and NEL
        // unescaped, as JSON allows.
        const string payload = "{\r\n  \"text\": \"a\u2028b\u0085c\"\r\n}";
        await app.Services.GetRequiredService<IServerEventBackplane>()
            .PublishAsync(new ServerEventEnvelope("room:a", payload, null));

        var data = JsonDocument.Parse((await stream.NextEventAsync()).Data!).RootElement;
        data.GetProperty("payload").GetProperty("text").GetString().Should().Be("a\u2028b\u0085c");
    }

    [Fact]
    public async Task AFallbackPolicy_LeavesEachTopicToItsOwnRule()
    {
        await using var app = await ServerEventsApp.StartAsync(
            events => events.Topic("prices", rule => rule.AllowAnonymous()).Topic("me", rule => rule.RequireAuthorization()),
            services =>
            {
                services.AddAuthentication(NobodyAuthenticates.Name)
                    .AddScheme<AuthenticationSchemeOptions, NobodyAuthenticates>(NobodyAuthenticates.Name, null);
                services.AddAuthorization(options => options.FallbackPolicy =
                    new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
            });
        await using var stream = await app.OpenStreamAsync();

        (await app.SubscribeAsync(stream.ConnectionId, "prices")).Should().BeNull("the app let anyone hear it");
        (await app.SubscribeAsync(stream.ConnectionId, "me")).Should().Be("forbidden");
    }

    /// <summary>
    /// Under a clock that stands still, so no heartbeat comes. The test counted them, and a busy machine put more in the
    /// stream before the app was told to stop than it allowed after (#2668).
    /// </summary>
    [Fact]
    public async Task AStoppingApp_EndsItsStreams_SoTheirPagesConnectAgain()
    {
        await using var app = await AnonymousApp(clock: new FakeTimeProvider());
        await using var stream = await app.OpenStreamAsync();
        (await app.SubscribeAsync(stream.ConnectionId, "room:a")).Should().BeNull();

        var stopping = app.StopAsync();

        await stream.Awaiting(open => open.ReadToEndAsync()).Should().NotThrowAsync("the stream ends with its app");
        await stopping.WaitAsync(TimeSpan.FromSeconds(5));
    }

    /// <summary>
    /// The instrument fails when the event it waits for never comes: with a heartbeat every 200 ms, a
    /// deadline per frame started again at each one and the wait never ended. The test counts turns, not seconds: a
    /// machine that stops for longer than any limit takes one turn, and the deadline is due with it (#2668).
    /// </summary>
    [Fact]
    public async Task WaitingForAnEventThatNeverComes_FailsAtTheDeadline_HeartbeatsOrNot()
    {
        await using var app = await AnonymousApp();
        await using var stream = await app.OpenStreamAsync();

        var waiting = stream.NextEventAsync(TimeSpan.FromMilliseconds(700));
        for (var turn = 0; turn < 100 && !waiting.IsCompleted; turn++) await Task.Delay(TimeSpan.FromMilliseconds(100));

        waiting.IsCompleted.Should().BeTrue("the wait gives up at its deadline, heartbeats arriving all along");
        await waiting.Awaiting(wait => wait).Should().ThrowAsync<Exception>();
    }

    /// <summary>
    /// By the app's clock, which moves until the heartbeat comes: the stream may start to wait for one after the page
    /// has read its first frame.
    /// </summary>
    [Fact]
    public async Task AnIdleConnection_SendsAHeartbeat()
    {
        var clock = new FakeTimeProvider();
        var interval = TimeSpan.FromMinutes(1);
        await using var app = await AnonymousApp(events => events.Configure(options =>
        {
            options.HeartbeatInterval = interval;
            options.MaxConnectionLifetime = TimeSpan.FromDays(40);
        }), clock);
        await using var stream = await app.OpenStreamAsync();

        var next = stream.NextAsync();
        while (!next.IsCompleted)
        {
            clock.Advance(interval);
            await Task.Delay(1);
        }

        (await next).Comment.Should().Be("ping");
    }

    [Fact]
    public async Task TwoInstancesSharingABackplane_DeliverEachOthersEvents()
    {
        static Task<ServerEventsApp> Instance() => ServerEventsApp.StartAsync(events => events
            .Topic("room:{roomId}", rule => rule.AllowAnonymous())
            .UseBackplane<SharedBackplane>());
        await using var first = await Instance();
        await using var second = await Instance();
        await using var stream = await second.OpenStreamAsync();
        (await second.SubscribeAsync(stream.ConnectionId, "room:a")).Should().BeNull();

        await first.PublishAsync(Room("a"), "published on the first instance");

        JsonDocument.Parse((await stream.NextEventAsync()).Data!).RootElement.GetProperty("payload").GetString()
            .Should().Be("published on the first instance");
    }

    [Fact]
    public async Task TheHandlers_HearTheLifecycle_WithTheRequestAtHand()
    {
        RecordingHandler.Heard.Clear();
        await using var app = await AnonymousApp(events => events.AddHandler<RecordingHandler>());
        var stream = await app.OpenStreamAsync();
        (await app.SubscribeAsync(stream.ConnectionId, "room:a")).Should().BeNull();

        await stream.DisposeAsync();
        await Until(() => RecordingHandler.Heard.Contains("disconnected"));

        RecordingHandler.Heard.Should().Equal(
            "connected",
            $"subscribed room:a roomId=a path=/_equantic/events/{stream.ConnectionId}/subscribe",
            "released room:a",
            "disconnected");
    }

    [Fact]
    public async Task ATopicAuthorizedAfterItsStreamEnded_IsBoundToNothing()
    {
        RecordingHandler.Heard.Clear();
        var authorizing = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var decided = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var app = await ServerEventsApp.StartAsync(events => events
            .Topic("room:{roomId}", rule => rule.Authorize(async _ =>
            {
                authorizing.TrySetResult();
                return await decided.Task;
            }))
            .AddHandler<RecordingHandler>());
        var stream = await app.OpenStreamAsync();
        var subscribing = app.SubscribeAsync(stream.ConnectionId, "room:a");
        await authorizing.Task.WaitAsync(TimeSpan.FromSeconds(5));

        await stream.DisposeAsync();
        await Until(() => RecordingHandler.Heard.Contains("disconnected"));
        decided.SetResult(true);

        (await subscribing).Should().Be("HTTP 404", "the stream it would have been bound to is gone");
        RecordingHandler.Heard.Should().Equal(new[] { "connected", "disconnected" },
            "a topic bound after the stream released everything would never be released, and a presence count would keep it");
    }

    [Fact]
    public async Task RequestsAtOnce_CannotPassTheTopicLimit()
    {
        const int requests = 6;
        var authorizing = 0;
        var allIn = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var decided = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var app = await ServerEventsApp.StartAsync(
            events => events.Topic("room:{roomId}", rule => rule.Authorize(async _ =>
            {
                if (Interlocked.Increment(ref authorizing) == requests) allIn.TrySetResult();
                return await decided.Task;
            })),
            configuration: new Dictionary<string, string?> { ["Eq:ServerEvents:MaxTopicsPerConnection"] = "2" });
        await using var stream = await app.OpenStreamAsync();

        var subscribing = Enumerable.Range(0, requests).Select(i => app.SubscribeAsync(stream.ConnectionId, $"room:{i}")).ToList();
        await allIn.Task.WaitAsync(TimeSpan.FromSeconds(5));
        decided.SetResult(true);
        var answers = await Task.WhenAll(subscribing);

        answers.Count(answer => answer is null).Should().Be(2, "every request was under the limit when it began, and only two fit");
        answers.Where(answer => answer is not null).Should().AllBe("limitReached");
    }

    [Fact]
    public void ARuleThatSaysNothing_AndAConstrainedParameter_FailAtStartup()
    {
        var silent = () => new UIOptions().UseServerEvents(events => events.Topic("room:{roomId}", _ => { }));
        silent.Should().Throw<ArgumentException>().WithMessage("*AllowAnonymous()*");

        var constrained = () => new UIOptions().UseServerEvents(events =>
            events.Topic("room:{roomId:int}", rule => rule.AllowAnonymous()));
        constrained.Should().Throw<ArgumentException>().WithMessage("*constrains 'roomId'*");
    }

    [Fact]
    public void AFullQueue_ClosesTheConnection_InsteadOfGrowing()
    {
        var connection = new ServerEventConnection("id", capacity: 1);

        connection.Send("first");
        connection.Send("second");

        connection.Frames.TryRead(out var frame).Should().BeTrue();
        frame.Should().Be("first");
        connection.Frames.Completion.IsCompleted.Should().BeTrue("the second frame found the queue full and closed it");
        connection.Overflowed.IsCancellationRequested.Should().BeTrue(
            "the stream is blocked writing to the page that filled the queue, and only a cancellation reaches that write");
    }

    [Fact]
    public void AConnectionItsStreamClosed_IsNotOverflowedByALateDelivery()
    {
        var connection = new ServerEventConnection("id", capacity: 1);

        connection.Close();
        connection.Send("late");

        connection.Overflowed.IsCancellationRequested.Should().BeFalse();
    }

    /// <summary>
    /// A handler's join that is still being heard when its stream closes is heard before the leave: a
    /// presence store that joins slowly recorded a participant who had already left (#647).
    /// </summary>
    [Fact]
    public async Task AJoinStillBeingHeard_IsHeardBeforeTheLeaveOfItsStream()
    {
        SlowJoinHandler.Reset();
        await using var app = await AnonymousApp(events => events.AddHandler<SlowJoinHandler>());
        var stream = await app.OpenStreamAsync();
        var subscribing = app.SubscribeAsync(stream.ConnectionId, "room:a");
        await SlowJoinHandler.Joining.Task.WaitAsync(TimeSpan.FromSeconds(5));

        await stream.DisposeAsync();
        await Task.Delay(Quiet);
        SlowJoinHandler.Heard.Should().Equal(new[] { "connected" }, "the close waits for the join it would overtake");

        SlowJoinHandler.Joined.SetResult();
        (await subscribing).Should().BeNull();
        await Until(() => SlowJoinHandler.Heard.Contains("disconnected"));

        SlowJoinHandler.Heard.Should().Equal("connected", "subscribed room:a", "released room:a", "disconnected");
    }

    /// <summary>
    /// The shell fetched SignalR's client from a CDN for every app that declared a server action, and
    /// nothing read it. Server events ship inside the runtime, so a page loads no script but the app's.
    /// </summary>
    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task APageOfAnAppWithServerActions_LoadsEveryScriptFromItsOwnOrigin(string environment)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.WebHost.UseTestServer();
        builder.Services.AddUI(options =>
        {
            // This assembly declares server actions (ServerActionAuthorizationServiceTests), which is
            // when the shell wrote the CDN's script.
            options.ScanAssembly(typeof(ServerEventsTests).Assembly);
            options.UseServerEvents(events => events.Topic("prices", rule => rule.AllowAnonymous()));
        });
        await using var app = builder.Build();
        app.MapUI();
        await app.StartAsync();

        var html = await app.GetTestClient().GetStringAsync("/untitled");

        var sources = Regex.Matches(html, @"<script\b[^>]*?\bsrc\s*=\s*[""']?([^""'\s>]+)", RegexOptions.IgnoreCase)
            .Select(match => match.Groups[1].Value);
        var importMap = Regex.Match(html, @"<script type=""importmap""[^>]*>(.*?)</script>", RegexOptions.Singleline).Groups[1].Value;
        var imports = JsonDocument.Parse(importMap).RootElement.GetProperty("imports").EnumerateObject()
            .Select(entry => entry.Value.GetString()!).ToList();

        imports.Should().NotBeEmpty("the runtime is imported through the import map");
        sources.Concat(imports).Should().OnlyContain(url => url.StartsWith('/') && !url.StartsWith("//"),
            "a script from another origin is a dependency the app never chose, fetched at run time");
    }

    /// <summary>
    /// A bind is authorized as the request that makes it, cookies included, and bound to whichever
    /// connection its path names. A body that is not JSON is one a form or a no-cors fetch can send
    /// from another site, which would bind its visitor's topics to a stream the other site opened.
    /// </summary>
    [Fact]
    public async Task ABindOrReleaseWhoseBodyIsNotJson_IsRefused_AndBindsNothing()
    {
        await using var app = await AnonymousApp();
        await using var stream = await app.OpenStreamAsync();

        foreach (var action in new[] { "subscribe", "release" })
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/_equantic/events/{stream.ConnectionId}/{action}")
            {
                Content = new StringContent("""{"topic":"room:a"}""", System.Text.Encoding.UTF8, "text/plain"),
            };
            using var response = await app.Client.SendAsync(request);
            response.StatusCode.Should().Be(HttpStatusCode.UnsupportedMediaType, action);
        }

        await app.PublishAsync(Room("a"), "not for this page");
        await NothingReached(app, stream);
    }

    [Fact]
    public async Task ABindWhoseBodyIsPastTheCap_IsRefusedUnread()
    {
        await using var app = await AnonymousApp();
        await using var stream = await app.OpenStreamAsync();

        using var response = await app.Client.PostAsync($"/_equantic/events/{stream.ConnectionId}/subscribe",
            new StringContent($$"""{"topic":"room:a","padding":"{{new string('x', 16 * 1024)}}"}""",
                System.Text.Encoding.UTF8, "application/json"));

        response.StatusCode.Should().Be(HttpStatusCode.RequestEntityTooLarge);
    }

    /// <summary>A body that announces no length was held to the cap by Kestrel's own limit alone, and this server has none
    /// to write (#2731).</summary>
    [Theory]
    [InlineData("subscribe")]
    [InlineData("release")]
    public async Task ABodyPastTheCapThatAnnouncesNoLength_IsRefused_WhateverTheServersOwnLimit(string action)
    {
        await using var app = await AnonymousApp();
        await using var stream = await app.OpenStreamAsync();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/_equantic/events/{stream.ConnectionId}/{action}")
        {
            Content = new StringContent($$"""{"topic":"room:a","padding":"{{new string('x', 16 * 1024)}}"}""",
                System.Text.Encoding.UTF8, "application/json"),
        };
        request.Headers.TransferEncodingChunked = true;

        using var response = await app.Client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.RequestEntityTooLarge);
    }

    /// <summary>The refusal's body is the client's protocol: an app's own JSON naming never renames it.</summary>
    [Fact]
    public async Task ARefusal_NamesItsReasonAsTheClientReadsIt_WhateverTheAppsJsonSettings()
    {
        await using var app = await ServerEventsApp.StartAsync(
            events => events.Topic("room:{roomId}", rule => rule.AllowAnonymous()),
            services => services.ConfigureHttpJsonOptions(json =>
                json.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseUpper));
        await using var stream = await app.OpenStreamAsync();

        (await app.SubscribeAsync(stream.ConnectionId, "orders:7")).Should().Be("unknown");
    }

    [Theory]
    [InlineData("HeartbeatInterval", "00:00:00")]
    [InlineData("HeartbeatInterval", "-00:00:05")]
    [InlineData("MaxTopicsPerConnection", "0")]
    [InlineData("MaxPayloadBytes", "0")]
    [InlineData("MaxQueuedEventsPerConnection", "-1")]
    [InlineData("MaxConnections", "0")]
    [InlineData("MaxConnectionLifetime", "00:00:00")]
    public async Task ALimitTheConnectionsCannotRunWith_StopsTheAppFromStarting(string setting, string value)
    {
        var starting = () => ServerEventsApp.StartAsync(
            events => events.Topic("prices", rule => rule.AllowAnonymous()),
            configuration: new Dictionary<string, string?> { [$"Eq:ServerEvents:{setting}"] = value });

        (await starting.Should().ThrowAsync<OptionsValidationException>())
            .WithMessage($"*Eq:ServerEvents:{setting} is*");
    }

    /// <summary>A library and the app may each declare their topics: one set of endpoints, every topic kept.</summary>
    [Fact]
    public async Task UsingServerEventsTwice_KeepsEveryTopic_OnOneSetOfEndpoints()
    {
        await using var app = await ServerEventsApp.StartAsync(
            events => events.Topic("prices", rule => rule.AllowAnonymous()),
            ui: options => options.UseServerEvents(events => events.Topic("room:{roomId}", rule => rule.AllowAnonymous())));
        await using var stream = await app.OpenStreamAsync();

        (await app.SubscribeAsync(stream.ConnectionId, "room:a")).Should().BeNull("the first call's topic");
        (await app.SubscribeAsync(stream.ConnectionId, "prices")).Should().BeNull("the second call's topic");
    }

    /// <summary>
    /// The page is told whether its server serves events. A page whose app never called
    /// UseServerEvents opened a stream the app's fallback answered, and retried it forever while no
    /// subscription heard why.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task APage_IsToldWhetherItsServerServesEvents(bool serves)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
        builder.WebHost.UseTestServer();
        builder.Services.AddUI(options =>
        {
            if (serves) options.UseServerEvents(events => events.Topic("prices", rule => rule.AllowAnonymous()));
        });
        await using var app = builder.Build();
        app.MapUI();
        await app.StartAsync();

        // An unknown route answers 404 with the same shell, its configuration included.
        using var response = await app.GetTestClient().GetAsync("/untitled");
        var html = await response.Content.ReadAsStringAsync();

        var config = Regex.Match(html, @"window\.__EQ_CONFIG = (\{.*?\});\s*$", RegexOptions.Multiline).Groups[1].Value;
        JsonDocument.Parse(config).RootElement.GetProperty("serverEvents").GetBoolean().Should().Be(serves);
    }

    [Fact]
    public async Task ServerRendering_HasAServerEventsCapability_ThatConnectsNothing()
    {
        await using var app = await AnonymousApp();

        var events = app.Services.GetRequiredService<IServerEvents>();
        events.Connection.Should().Be(ServerConnection.Disconnected);
        events.Subscribe(Prices, _ => throw new InvalidOperationException("nothing arrives here")).Dispose();
    }
}
