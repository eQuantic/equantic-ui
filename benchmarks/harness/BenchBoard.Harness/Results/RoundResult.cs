namespace BenchBoard.Harness.Results;

/// <summary>
/// Everything one framework produced in one round: the file written, raw, as the round ended. A round
/// that failed keeps what it had and says why, so a failure is data and never a missing file.
/// </summary>
/// <param name="Round">The round, from 1.</param>
/// <param name="Framework">The framework's id.</param>
/// <param name="Position">Where it ran in this round's shuffled order, from 1.</param>
/// <param name="WarmUp">True for the first round, which is kept and never counted.</param>
/// <param name="Error">What failed the round, or null.</param>
public sealed record RoundResult(
    int Round,
    string Framework,
    int Position,
    bool WarmUp,
    string? Error,
    IReadOnlyList<LoadResult> Loads,
    IReadOnlyList<InteractionResult> Interactions,
    IReadOnlyList<HeapResult> Heaps,
    IReadOnlyList<SessionResult> Sessions,
    OfflineResult? Offline);
