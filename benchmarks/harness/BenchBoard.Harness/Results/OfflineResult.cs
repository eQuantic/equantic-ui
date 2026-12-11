namespace BenchBoard.Harness.Results;

/// <summary>Whether a gesture still works when the network is gone after the page loaded.</summary>
public sealed record OfflineResult(bool GestureWorks, string? Error);
