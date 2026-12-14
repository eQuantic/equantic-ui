namespace BenchBoard.Harness.Results;

/// <summary>The server process's resident memory with a number of sessions connected, and what it was with none.</summary>
public sealed record SessionResult(int Sessions, long BaselineBytes, long Bytes, string? Error);
