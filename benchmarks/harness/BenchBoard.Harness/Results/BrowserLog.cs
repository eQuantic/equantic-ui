namespace BenchBoard.Harness.Results;

/// <summary>What the browser said while the parity check drove one framework: the cause of a step that went wrong is often only here.</summary>
public sealed record BrowserLog(IReadOnlyList<ConsoleLine> Console, IReadOnlyList<FailedRequest> FailedRequests);
