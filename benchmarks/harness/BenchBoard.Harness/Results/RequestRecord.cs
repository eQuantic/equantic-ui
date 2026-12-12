namespace BenchBoard.Harness.Results;

/// <summary>One response a page load received, as the browser's network layer saw it on the wire.</summary>
/// <param name="Url">The address requested.</param>
/// <param name="Status">The HTTP status.</param>
/// <param name="ContentEncoding">What the server's <c>Content-Encoding</c> said, or null when it sent none.</param>
/// <param name="Protocol">The protocol the response came over, <c>h2</c> for HTTP/2.</param>
/// <param name="Bytes">The bytes that crossed the wire for it, headers included; zero when the cache answered.</param>
/// <param name="Type">The resource type the browser gave it.</param>
public sealed record RequestRecord(string Url, int Status, string? ContentEncoding, string? Protocol, long Bytes, string Type);
