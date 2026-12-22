namespace BenchBoard.Harness.Results;

/// <summary>
/// One page load of one route: everything the browser downloaded until the first working click, and when
/// that click came. A load that failed keeps its error and no numbers.
/// </summary>
/// <param name="Route">The route loaded.</param>
/// <param name="Cache"><c>cold</c> (a browser with nothing cached) or <c>warm</c> (the same browser, loading it again).</param>
/// <param name="Profile">The name of the network profile it ran under.</param>
/// <param name="Bytes">The total page: every response's bytes plus the circuit's frames, until the first working click.</param>
/// <param name="WebSocketBytes">The part of <paramref name="Bytes"/> that crossed a WebSocket (Blazor Server's circuit).</param>
/// <param name="FcpMs">First contentful paint, from the start of the navigation.</param>
/// <param name="LcpMs">Largest contentful paint, from the start of the navigation.</param>
/// <param name="FirstClickMs">The first click that produced the expected change in the DOM, from the start of the navigation.</param>
/// <param name="Requests">Every response, with its encoding.</param>
/// <param name="Error">What went wrong, or null.</param>
public sealed record LoadResult(
    string Route,
    string Cache,
    string Profile,
    long Bytes,
    long WebSocketBytes,
    double? FcpMs,
    double? LcpMs,
    double? FirstClickMs,
    IReadOnlyList<RequestRecord> Requests,
    string? Error);
