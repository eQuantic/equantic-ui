namespace BenchBoard.Harness.Measurement;

/// <summary>Something a page asked its server for that failed, or was answered with an error.</summary>
/// <param name="Call">What it is, with its address.</param>
/// <param name="Status">The status it was answered with, or null where the browser says only what went wrong.</param>
/// <param name="Error">What the browser says went wrong, or null where it gives a status.</param>
/// <param name="IsRefused">Whether the page was kept from what it asked for: by an answer that is an error, by a connection that was dropped, or by a WebSocket that never opened. False for a call the page gave up itself, and for one a WebSocket closed under.</param>
public sealed record FailedCall(string Call, int? Status, string? Error, bool IsRefused);
