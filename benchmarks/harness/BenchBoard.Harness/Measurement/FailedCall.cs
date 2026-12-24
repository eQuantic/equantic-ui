namespace BenchBoard.Harness.Measurement;

/// <summary>Something a page asked its server for that failed, or was answered with an error.</summary>
/// <param name="Call">What it is, with its address.</param>
/// <param name="Status">The status it was answered with, or null where the browser says only what went wrong.</param>
/// <param name="Error">What the browser says went wrong, or null when it was answered.</param>
public sealed record FailedCall(string Call, int? Status, string? Error);
