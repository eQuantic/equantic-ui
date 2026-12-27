namespace BenchBoard.Harness.Measurement;

/// <summary>Something a page asked its server for and has not been answered.</summary>
/// <param name="Call">What it is, with its address: <c>POST https://app.localhost/api/submit</c>.</param>
/// <param name="Since">When the page asked.</param>
public sealed record PendingCall(string Call, DateTimeOffset Since);
