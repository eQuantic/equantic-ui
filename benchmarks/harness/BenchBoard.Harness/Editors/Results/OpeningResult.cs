using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Editors.Results;

/// <summary>One opening of a file: the first line drawn, the first key that wrote, and what crossed the wire until that key.</summary>
/// <param name="Cache"><c>cold</c> with nothing cached, <c>warm</c> for the same page again in the same browser.</param>
public sealed record OpeningResult(
    string Document,
    string Profile,
    string Cache,
    long Bytes,
    double? FirstLineMs,
    double? FirstKeyMs,
    IReadOnlyList<RequestRecord> Requests,
    string? Error);
