using System.Text.Json;
using BenchBoard.Harness.Results;
using Microsoft.Playwright;

namespace BenchBoard.Harness.Measurement;

/// <summary>
/// Counts what crossed the wire for a page, from the browser's own network layer (the Chrome DevTools
/// Protocol): every response's encoded size with the encoding its server sent, and the frames of any
/// WebSocket, which is where a Blazor Server circuit lives. The bytes are the compressed ones: what a
/// network would have carried, never what the browser made of them.
/// </summary>
public sealed class WireRecorder
{
    private readonly object _gate = new();
    private readonly Dictionary<string, PendingRequest> _pending = [];
    private readonly List<RequestRecord> _finished = [];
    private long _webSocketBytes;

    private sealed class PendingRequest
    {
        public string Url = "";
        public string Type = "";
        public int Status;
        public string? Encoding;
        public string? Protocol;
        public bool Responded;
    }

    /// <summary>The Chrome DevTools Protocol events the recorder reads.</summary>
    public static IReadOnlyList<string> Events { get; } =
    [
        "Network.requestWillBeSent",
        "Network.responseReceived",
        "Network.loadingFinished",
        "Network.webSocketFrameReceived",
        "Network.webSocketFrameSent",
    ];

    /// <summary>Starts listening on a session of the page. Network events are enabled by the caller.</summary>
    public void Attach(ICDPSession session)
    {
        foreach (var name in Events) session.Event(name).OnEvent += (_, e) => Receive(name, e!.Value);
    }

    /// <summary>Takes one event of the protocol, by its method name and its parameters, as a session delivers it.</summary>
    public void Receive(string method, JsonElement parameters)
    {
        switch (method)
        {
            case "Network.requestWillBeSent": OnRequest(parameters); break;
            case "Network.responseReceived": OnResponse(parameters); break;
            case "Network.loadingFinished": OnFinished(parameters); break;
            case "Network.webSocketFrameReceived" or "Network.webSocketFrameSent": OnFrame(parameters); break;
            default: throw new ArgumentException($"The recorder reads no event named {method}.", nameof(method));
        }
    }

    /// <summary>The finished responses so far, and the WebSocket bytes so far.</summary>
    public (IReadOnlyList<RequestRecord> Requests, long WebSocketBytes) Snapshot()
    {
        lock (_gate) return (_finished.ToArray(), _webSocketBytes);
    }

    private void OnRequest(JsonElement e)
    {
        var id = e.GetProperty("requestId").GetString()!;
        var url = e.GetProperty("request").GetProperty("url").GetString()!;
        if (url.StartsWith("data:", StringComparison.Ordinal)) return;
        var type = e.TryGetProperty("type", out var t) ? t.GetString() ?? "" : "";
        lock (_gate)
        {
            // A redirect reuses the request id: the hop that answered with the redirect crossed the wire too, and is
            // recorded with its own status, encoding, protocol and size (the redirect response's encodedDataLength,
            // which is its headers: a redirect has no body worth counting) before the pending entry is replaced.
            if (e.TryGetProperty("redirectResponse", out var hop) && _pending.TryGetValue(id, out var previous))
            {
                var encoding = hop.GetProperty("headers").EnumerateObject()
                    .FirstOrDefault(header => string.Equals(header.Name, "content-encoding", StringComparison.OrdinalIgnoreCase)).Value;
                _finished.Add(new RequestRecord(previous.Url, hop.GetProperty("status").GetInt32(),
                    encoding.ValueKind == JsonValueKind.String ? encoding.GetString() : null,
                    hop.TryGetProperty("protocol", out var protocol) ? protocol.GetString() : null,
                    hop.TryGetProperty("encodedDataLength", out var size) ? (long)size.GetDouble() : 0, previous.Type));
            }

            _pending[id] = new PendingRequest { Url = url, Type = type };
        }
    }

    private void OnResponse(JsonElement e)
    {
        var id = e.GetProperty("requestId").GetString()!;
        var response = e.GetProperty("response");
        lock (_gate)
        {
            if (!_pending.TryGetValue(id, out var request)) return;
            request.Status = response.GetProperty("status").GetInt32();
            request.Protocol = response.TryGetProperty("protocol", out var protocol) ? protocol.GetString() : null;
            request.Encoding = null;
            foreach (var header in response.GetProperty("headers").EnumerateObject())
            {
                if (string.Equals(header.Name, "content-encoding", StringComparison.OrdinalIgnoreCase)) request.Encoding = header.Value.GetString();
            }

            request.Responded = true;
        }
    }

    private void OnFinished(JsonElement e)
    {
        var id = e.GetProperty("requestId").GetString()!;
        var bytes = (long)e.GetProperty("encodedDataLength").GetDouble();
        lock (_gate)
        {
            if (!_pending.Remove(id, out var request) || !request.Responded) return;
            _finished.Add(new RequestRecord(request.Url, request.Status, request.Encoding, request.Protocol, bytes, request.Type));
        }
    }

    private void OnFrame(JsonElement e)
    {
        var frame = e.GetProperty("response");
        var data = frame.GetProperty("payloadData").GetString() ?? "";
        var opcode = frame.GetProperty("opcode").GetInt32();
        // A binary frame is reported as base64, so its size is what the base64 decodes to.
        var length = opcode == 2
            ? (long)(data.Length * 3L / 4) - (data.EndsWith("==", StringComparison.Ordinal) ? 2 : data.EndsWith('=') ? 1 : 0)
            : System.Text.Encoding.UTF8.GetByteCount(data);
        lock (_gate) _webSocketBytes += length;
    }
}
