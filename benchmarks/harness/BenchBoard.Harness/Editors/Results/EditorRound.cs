using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Editors.Results;

/// <summary>One editor's part of one round, as it was measured. What could not be measured is in it as an error.</summary>
public sealed record EditorRound(
    int Round,
    string Editor,
    int Position,
    bool WarmUp,
    IReadOnlyList<OpeningResult> Openings,
    IReadOnlyList<TypingResult> Typings,
    IReadOnlyList<ScrollResult> Scrolls,
    IReadOnlyList<BulkResult> Bulk,
    IReadOnlyList<HeapResult> Heaps);
