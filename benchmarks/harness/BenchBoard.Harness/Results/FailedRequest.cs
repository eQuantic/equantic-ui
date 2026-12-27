namespace BenchBoard.Harness.Results;

/// <summary>A request that failed or was answered with an error, with the step of the parity check it happened in.</summary>
/// <param name="Step">The step, or the segment's opening.</param>
/// <param name="Request">The request, with its address.</param>
/// <param name="Status">The status it was answered with, or null where the browser says only what went wrong.</param>
/// <param name="Error">What the browser says went wrong, or null where it gives a status.</param>
/// <param name="IsRefused">Whether the page did not get what it asked for, rather than the page or the browser giving it up.</param>
public sealed record FailedRequest(string Step, string Request, int? Status, string? Error, bool IsRefused);
