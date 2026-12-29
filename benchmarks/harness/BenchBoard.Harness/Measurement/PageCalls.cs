using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace BenchBoard.Harness.Measurement;

/// <summary>
/// What a page has asked its server for and is still waiting for, whichever way its framework asks: an HTTP request, the
/// opening of a WebSocket, or a call of a Blazor Server circuit, which crosses one. A DOM that is still says nothing while one of
/// these is open: the parity check read a form before its answer, and reported the missing confirmation as a difference
/// between the frameworks (#2732).
/// </summary>
public sealed partial class PageCalls(TimeProvider clock)
{
    private readonly object _gate = new();
    private readonly Dictionary<string, Request> _requests = [];
    private readonly Dictionary<string, CircuitCalls> _circuits = [];

    private sealed record Request(string Call, DateTimeOffset Since, bool IsAwaited);

    /// <summary>The Chrome DevTools Protocol events this reads.</summary>
    public static IReadOnlyList<string> Events { get; } =
    [
        "Network.requestWillBeSent",
        "Network.responseReceived",
        "Network.loadingFinished",
        "Network.loadingFailed",
        "Network.webSocketCreated",
        "Network.webSocketHandshakeResponseReceived",
        "Network.webSocketFrameSent",
        "Network.webSocketFrameReceived",
        "Network.webSocketFrameError",
        "Network.webSocketClosed",
    ];

    /// <summary>Raised for each call that failed or was answered with an error.</summary>
    public event Action<FailedCall>? Failed;

    /// <summary>Starts listening on a session of the page. Network events are enabled by the caller.</summary>
    public void Attach(ICDPSession session)
    {
        foreach (var name in Events) session.Event(name).OnEvent += (_, e) => Receive(name, e!.Value);
    }

    /// <summary>What the page is waiting for now.</summary>
    public IReadOnlyList<PendingCall> Waiting()
    {
        lock (_gate)
        {
            return
            [
                .. _requests.Values.Where(request => request.IsAwaited).Select(request => new PendingCall(request.Call, request.Since)),
                .. _circuits.Values.Where(circuit => !circuit.IsOpen).Select(circuit => new PendingCall($"GET {circuit.Address}", circuit.Since)),
                .. _circuits.Values.SelectMany(circuit => circuit.Waiting.Select(since => new PendingCall(Over(circuit), since))),
            ];
        }
    }

    /// <summary>
    /// Fails when a WebSocket of the page carried no call this can read. Nothing would ever be waited for on it, and the
    /// check would pass or fail by the speed of the machine, without a word.
    /// </summary>
    /// <exception cref="UnreadableCircuitException">One carried none.</exception>
    public void EnsureEveryCircuitIsRead()
    {
        lock (_gate)
        {
            foreach (var circuit in _circuits.Values.Where(circuit => !circuit.IsRead))
                throw new UnreadableCircuitException(circuit.Address);
        }
    }

    /// <summary>Takes one event of the protocol, by its method name and its parameters, as a session delivers it.</summary>
    public void Receive(string method, JsonElement parameters)
    {
        FailedCall? failed;
        lock (_gate) failed = Take(method, parameters, parameters.GetProperty("requestId").GetString()!);
        if (failed is not null) Failed?.Invoke(failed);
    }

    private FailedCall? Take(string method, JsonElement e, string id)
    {
        switch (method)
        {
            case "Network.requestWillBeSent":
                // A redirect reuses the id: it is the same call, waiting since it was first made.
                var since = _requests.TryGetValue(id, out var before) ? before.Since : clock.GetUtcNow();
                if (Asked(e) is { } call) _requests[id] = new Request(call, since, IsAwaited(e));
                return null;
            case "Network.responseReceived":
                var status = e.GetProperty("response").GetProperty("status").GetInt32();
                return status >= 400 && _requests.TryGetValue(id, out var answered) ? new FailedCall(answered.Call, status, null, IsRefused: true) : null;
            case "Network.loadingFinished":
                _requests.Remove(id);
                return null;
            case "Network.loadingFailed":
                if (!_requests.Remove(id, out var lost)) return null;
                var reason = e.GetProperty("errorText").GetString();
                // Aborted is the page leaving, or its script giving up. Anything else kept the answer from it.
                return new FailedCall(lost.Call, null, reason, IsRefused: reason != "net::ERR_ABORTED");
            case "Network.webSocketCreated":
                _circuits[id] = new CircuitCalls(e.GetProperty("url").GetString()!.Split('?')[0], clock.GetUtcNow());
                return null;
            case "Network.webSocketHandshakeResponseReceived":
                if (_circuits.TryGetValue(id, out var opened)) opened.Opened();
                return null;
            case "Network.webSocketFrameSent":
                if (_circuits.TryGetValue(id, out var asked)) asked.Sent(Message(e), clock.GetUtcNow());
                return null;
            case "Network.webSocketFrameReceived":
                if (_circuits.TryGetValue(id, out var answering)) answering.Received(Message(e));
                return null;
            case "Network.webSocketFrameError":
                if (!_circuits.TryGetValue(id, out var broken)) return null;
                var error = e.GetProperty("errorMessage").GetString()!;
                if (broken.IsOpen) return new FailedCall($"GET {broken.Address}", null, error, IsRefused: false);
                // It never opened, so there is no circuit to read, and this is all the browser says of the handshake.
                _circuits.Remove(id);
                return Unopened($"GET {broken.Address}", error);
            case "Network.webSocketClosed":
                return _circuits.Remove(id, out var closed) && closed.Waiting.Any()
                    ? new FailedCall(Over(closed), null, "the WebSocket closed before it answered", IsRefused: false)
                    : null;
            default:
                throw new ArgumentException($"This reads no event named {method}.", nameof(method));
        }
    }

    /// <summary>
    /// A WebSocket that never opened. The browser's sentence has the status in it, but for the statuses it answers itself:
    /// of a 401 it says there are no credentials, or nothing at all over HTTP/2. One the page closed before the server
    /// answered is the page's own doing.
    /// </summary>
    private static FailedCall Unopened(string call, string error) => RefusedHandshake().Match(error) is { Success: true } refused
        ? new FailedCall(call, int.Parse(refused.Groups[1].Value, CultureInfo.InvariantCulture), null, IsRefused: true)
        : new FailedCall(call, null, error.Length > 0 ? error : "the browser does not say why", !error.StartsWith("WebSocket is closed before", StringComparison.Ordinal));

    [GeneratedRegex(@"Unexpected response code: (\d{3})")]
    private static partial Regex RefusedHandshake();

    private static string Over(CircuitCalls circuit) => $"a call over {circuit.Address}";

    /// <summary>The request in words, or null for one that leaves nothing to answer: the page holds what a <c>data:</c> or a <c>blob:</c> address names.</summary>
    private static string? Asked(JsonElement e)
    {
        var request = e.GetProperty("request");
        var url = request.GetProperty("url").GetString()!;
        if (url.StartsWith("data:", StringComparison.Ordinal) || url.StartsWith("blob:", StringComparison.Ordinal)) return null;
        return $"{(request.TryGetProperty("method", out var method) ? method.GetString() : "GET")} {url}";
    }

    /// <summary>Whether a page waits for the end of the request: a stream of events has none, and nobody reads a beacon's.</summary>
    private static bool IsAwaited(JsonElement e) =>
        !e.TryGetProperty("type", out var type) || type.GetString() is not ("EventSource" or "Ping");

    /// <summary>A frame's payload. A binary one comes in base64, and one of text as it is.</summary>
    private static byte[] Message(JsonElement e)
    {
        var frame = e.GetProperty("response");
        var payload = frame.GetProperty("payloadData").GetString() ?? "";
        return frame.GetProperty("opcode").GetInt32() == 2 ? Convert.FromBase64String(payload) : Encoding.UTF8.GetBytes(payload);
    }
}
