namespace BenchBoard.Harness.Results;

/// <summary>
/// What one parity step showed in one framework: the DOM the gesture left, read by id, as a list of
/// <c>id=text</c> lines in document order. The lines are kept whole only for the steps of a short page; for
/// the grid's 1,000 rows the digest and the first lines are kept, and the line where two frameworks differ.
/// </summary>
/// <param name="Step">The step's name.</param>
/// <param name="Digest">SHA-256 of every line.</param>
/// <param name="Lines">How many lines the DOM held.</param>
/// <param name="Head">The first lines.</param>
public sealed record ParityStepResult(string Step, string Digest, int Lines, IReadOnlyList<string> Head);
