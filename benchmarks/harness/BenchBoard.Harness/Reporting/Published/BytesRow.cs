namespace BenchBoard.Harness.Reporting.Published;

/// <summary>A framework's bytes on the wire until the first working click, per route, and the protocols its responses came over.</summary>
public sealed record BytesRow(string Framework, IReadOnlyList<BytesRoute> Routes, Fact Protocols);
