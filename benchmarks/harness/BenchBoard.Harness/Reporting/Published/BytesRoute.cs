namespace BenchBoard.Harness.Reporting.Published;

/// <summary>The bytes of one route, cold and warm, and how the cold load's responses were encoded (<c>br 9, gzip 2, none 14</c>).</summary>
public sealed record BytesRoute(string Route, Figure Cold, Figure Warm, Fact Encodings);
