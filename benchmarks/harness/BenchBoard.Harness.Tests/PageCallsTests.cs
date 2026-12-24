using System.Text;
using System.Text.Json;
using BenchBoard.Harness.Measurement;

namespace BenchBoard.Harness.Tests;

/// <summary>What counts as a call a page waits for, from the browser's own events. A real circuit and a real page are in <see cref="Parity.AStepIsReadAfterItsAnswerTests"/>.</summary>
public sealed class PageCallsTests
{
    private const string Socket = "wss://app.localhost/_blazor";

    private readonly List<FailedCall> _failed = [];
    private readonly PageCalls _calls;

    public PageCallsTests()
    {
        _calls = new PageCalls(TimeProvider.System);
        _calls.Failed += _failed.Add;
    }

    private void Feed(string method, object parameters) =>
        _calls.Receive(method, JsonSerializer.SerializeToElement(parameters));

    private void Ask(string id, string url, string type = "Fetch", string method = "POST") =>
        Feed("Network.requestWillBeSent", new { requestId = id, type, request = new { url, method } });

    /// <summary>A message of the circuit's protocol: the method's name and the array of its arguments, each a short string.</summary>
    private static byte[] Message(string method, params string[] arguments) =>
    [
        0x95, 0x01, 0x80, 0xC0, (byte)(0xA0 | method.Length), .. Encoding.UTF8.GetBytes(method), (byte)(0x90 | arguments.Length),
        .. arguments.SelectMany(argument => Encoding.UTF8.GetBytes(argument).Prepend((byte)(0xA0 | argument.Length))),
    ];

    private void Frame(string direction, byte[] message) =>
        Feed($"Network.webSocketFrame{direction}", new { requestId = "ws", response = new { opcode = 2, payloadData = Convert.ToBase64String(message) } });

    [Fact]
    public void ACallIsWaitedForUntilItsEnd_AndNotOnlyItsHeaders()
    {
        Ask("1", "https://app.localhost/answer");
        Feed("Network.responseReceived", new { requestId = "1", response = new { status = 200 } });

        Assert.Equal("POST https://app.localhost/answer", Assert.Single(_calls.Waiting()).Call);

        Feed("Network.loadingFinished", new { requestId = "1" });

        Assert.Empty(_calls.Waiting());
        Assert.Empty(_failed);
    }

    [Fact]
    public void ARedirectedCall_WaitsSinceItWasFirstMade()
    {
        Ask("1", "https://app.localhost/old");
        var since = Assert.Single(_calls.Waiting()).Since;
        Thread.Sleep(20);

        Ask("1", "https://app.localhost/new", method: "GET");

        Assert.Equal(new PendingCall("GET https://app.localhost/new", since), Assert.Single(_calls.Waiting()));
    }

    /// <summary>Neither has an end anyone waits for, and what the page holds itself asks nobody.</summary>
    [Fact]
    public void AStreamOfEvents_ABeaconAndTheirLikes_AreNotWaitedFor()
    {
        Ask("1", "https://app.localhost/events", "EventSource", "GET");
        Ask("2", "https://app.localhost/bye", "Ping");
        Ask("3", "data:image/png;base64,AA", "Image", "GET");
        Ask("4", "blob:https://app.localhost/1", "Image", "GET");

        Assert.Empty(_calls.Waiting());
    }

    [Fact]
    public void ACallThatFailsOrIsRefused_IsSaid()
    {
        Ask("1", "https://app.localhost/lost");
        Feed("Network.loadingFailed", new { requestId = "1", errorText = "net::ERR_ABORTED" });
        Ask("2", "https://app.localhost/refused");
        Feed("Network.responseReceived", new { requestId = "2", response = new { status = 413 } });
        Feed("Network.loadingFinished", new { requestId = "2" });

        Assert.Equal(
            [
                new FailedCall("POST https://app.localhost/lost", null, "net::ERR_ABORTED"),
                new FailedCall("POST https://app.localhost/refused", 413, null),
            ],
            _failed);
        Assert.Empty(_calls.Waiting());
    }

    [Fact]
    public void ACircuitsCall_IsAnsweredByItsOwnId()
    {
        Feed("Network.webSocketCreated", new { requestId = "ws", url = Socket + "?id=secret" });
        Frame("Sent", [.. Message("BeginInvokeDotNetFromJS", "7", "Assembly"), .. Message("BeginInvokeDotNetFromJS", "12", "Assembly")]);

        Frame("Received", Message("JS.RenderBatch", "1"));
        Frame("Received", Message("JS.EndInvokeDotNet", "12", "true"));

        Assert.Equal($"a call over {Socket}", Assert.Single(_calls.Waiting()).Call);

        Frame("Received", Message("JS.EndInvokeDotNet", "7", "true"));

        Assert.Empty(_calls.Waiting());
        _calls.EnsureEveryCircuitIsRead();
    }

    [Fact]
    public void ASocketThatClosesUnderACall_IsSaid()
    {
        Feed("Network.webSocketCreated", new { requestId = "ws", url = Socket });
        Frame("Sent", Message("BeginInvokeDotNetFromJS", "1", "Assembly"));

        Feed("Network.webSocketClosed", new { requestId = "ws" });

        Assert.Equal([new FailedCall($"a call over {Socket}", null, "the WebSocket closed before it answered")], _failed);
        Assert.Empty(_calls.Waiting());
    }

    /// <summary>The browser gives no status of its own for a socket the server refuses, only a sentence with it.</summary>
    [Theory]
    [InlineData("Error during WebSocket handshake: Unexpected response code: 403", 403, null)]
    [InlineData("Error in connection establishment: net::ERR_CONNECTION_REFUSED", null, "Error in connection establishment: net::ERR_CONNECTION_REFUSED")]
    public void ASocketTheServerRefuses_IsSaidWithItsStatus(string sentence, int? status, string? error)
    {
        Feed("Network.webSocketCreated", new { requestId = "ws", url = Socket + "?id=secret" });
        Feed("Network.webSocketFrameError", new { requestId = "ws", errorMessage = sentence });
        Feed("Network.webSocketClosed", new { requestId = "ws" });

        Assert.Equal([new FailedCall($"GET {Socket}", status, error)], _failed);
        _calls.EnsureEveryCircuitIsRead();
    }

    /// <summary>A protocol whose words changed would be waited for never, and nothing else would say so.</summary>
    [Fact]
    public void ASocketThatCarriesNoCallTheHarnessCanRead_FailsTheCheck()
    {
        Feed("Network.webSocketCreated", new { requestId = "ws", url = Socket });
        Frame("Sent", Message("InvokeServer", "1", "Assembly"));

        var failure = Assert.Throws<UnreadableCircuitException>(_calls.EnsureEveryCircuitIsRead);

        Assert.Contains(Socket, failure.Message);
    }
}
