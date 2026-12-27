using System.Text;

namespace BenchBoard.Harness.Measurement;

/// <summary>
/// The calls of one Blazor Server circuit, read from the messages of its WebSocket. An event of the page is a message that
/// invokes a method of the server under an id of its own, and the server answers that id once the handler has completed,
/// with everything it awaits. A change of route carries no id, and what answers it is the next render.
/// </summary>
/// <param name="address">The address of the WebSocket.</param>
/// <param name="since">When the page asked for it.</param>
internal sealed class CircuitCalls(string address, DateTimeOffset since)
{
    private readonly Dictionary<string, DateTimeOffset> _invocations = [];
    private DateTimeOffset? _route;

    public string Address { get; } = address;

    /// <summary>When the page asked for the WebSocket.</summary>
    public DateTimeOffset Since { get; } = since;

    /// <summary>Whether the server has taken the handshake. Until then the page waits for the WebSocket itself.</summary>
    public bool IsOpen { get; private set; }

    /// <summary>Whether any message was one this reads. A circuit that carries none speaks another protocol.</summary>
    public bool IsRead { get; private set; }

    public IEnumerable<DateTimeOffset> Waiting => _route is { } route ? _invocations.Values.Append(route) : _invocations.Values;

    /// <summary>Takes the server's answer to the handshake.</summary>
    public void Opened() => IsOpen = true;

    /// <summary>Takes a message the page sent.</summary>
    public void Sent(ReadOnlySpan<byte> message, DateTimeOffset now)
    {
        foreach (var id in Ids(message, "BeginInvokeDotNetFromJS"u8))
        {
            IsRead = true;
            _invocations[id] = now;
        }

        if (message.IndexOf("OnLocationChanged"u8) < 0) return;
        IsRead = true;
        _route ??= now;
    }

    /// <summary>Takes a message the server sent.</summary>
    public void Received(ReadOnlySpan<byte> message)
    {
        foreach (var id in Ids(message, "JS.EndInvokeDotNet"u8)) _invocations.Remove(id);
        if (message.IndexOf("JS.RenderBatch"u8) >= 0) _route = null;
    }

    /// <summary>
    /// The first argument of every invocation of a method the message holds, where it is a string. The protocol is
    /// MessagePack: the method's name, the header of the array of arguments (a byte), then the arguments. A string of up
    /// to 31 bytes, which an id always is, is one byte with its length and the text. An invocation whose caller waits for
    /// nothing carries no id.
    /// </summary>
    private static List<string> Ids(ReadOnlySpan<byte> message, ReadOnlySpan<byte> method)
    {
        var ids = new List<string>();
        while (message.IndexOf(method) is var at and >= 0)
        {
            message = message[(at + method.Length)..];
            if (message.Length < 2 || (message[1] & 0xE0) != 0xA0) continue;
            var length = message[1] & 0x1F;
            if (length > 0 && message.Length >= 2 + length) ids.Add(Encoding.UTF8.GetString(message.Slice(2, length)));
        }

        return ids;
    }
}
