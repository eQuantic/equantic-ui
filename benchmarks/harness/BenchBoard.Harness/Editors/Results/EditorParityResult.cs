namespace BenchBoard.Harness.Editors.Results;

/// <summary>What the check before a run read: every state each editor answered, and what is wrong with any of them.</summary>
/// <param name="States">Each editor's answers, by the document and the gesture.</param>
/// <param name="Differences">Each difference, naming the gesture, the page and the two states. One is enough to measure nothing.</param>
public sealed record EditorParityResult(IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> States, IReadOnlyList<string> Differences)
{
    public bool Passed => Differences.Count == 0;
}
