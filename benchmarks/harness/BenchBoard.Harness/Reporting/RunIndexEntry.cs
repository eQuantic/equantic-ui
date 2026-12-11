namespace BenchBoard.Harness.Reporting;

/// <summary>A published run as the report's history lists it.</summary>
public sealed record RunIndexEntry(string RunId, DateTimeOffset StartedAt, string Commit, string? ReleaseTag, string Folder);
